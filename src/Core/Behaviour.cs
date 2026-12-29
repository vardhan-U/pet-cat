using static Pippin.Pose;
namespace Pippin;

public enum Activity { Rest, Explore, Observe, Climb, Groom, Goofy }

public sealed class Schedule(Random rng)
{
    // Each ticket gets the same time budget, even when a sequence has multiple beats.
    readonly Activity[] tickets = Enum.GetValues<Activity>()
        .SelectMany((a, i) => Enumerable.Repeat(a, new[] { 2, 5, 3, 2, 2, 6 }[i])).ToArray();
    int next;
    public Activity Take()
    {
        if (next == 0) rng.Shuffle(tickets);
        var result = tickets[next];
        next = (next + 1) % tickets.Length;
        return result;
    }
}

public sealed class Preferences
{
    public int Size { get; set; } = 80;
    public bool Goofy { get; set; } = true;
    public bool Climbing { get; set; } = true;
    public bool Messages { get; set; } = true;
    public bool FullscreenHide { get; set; } = true;
    public bool Alerts { get; set; }
    public bool Sound { get; set; }
    public string Apps { get; set; } = "Antigravity";
    public double X { get; set; } = 100;
    public double Y { get; set; } = 100;
    public DateTimeOffset? Until { get; set; }
    public int IntervalMinutes { get; set; } = 15;
    static readonly string[] LegacyLines = [
        "Hello, Vardhan!", "Vardhan, it's {time}.", "Vardhan, snack break?",
        "Vardhan, do fish think?", "It's {time}, Vardhan. Time for a stretch?",
        "Vardhan, I caught a pixel.", "Vardhan, am I a .exe?"
    ];

    public string[] Lines { get; set; } = [
        "Win the next minute.", "Do the hard part first.", "Finish what you start.",
        "One clean rep.", "Keep your word.", "Hold steady, {name}.",
        "It's {time}. Reset.", "Back to work.", "Steady beats rushed.",
        "Make today count.", "One more step.", "Dig deep, {name}."
    ];

    // Older installs persisted the full message list, even if the user never edited it.
    public void UpgradeMessages()
    {
        if (Lines == null || Lines.SequenceEqual(LegacyLines)) Lines = new Preferences().Lines;
    }

    public bool Matches(string name) => Alerts && Apps.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Any(x => x == "*" || name.Contains(x, StringComparison.OrdinalIgnoreCase));
}

public record struct Area(double Left, double Top, double Right, double Bottom, long Id = 0)
{
    public double Width => Right - Left;
    public double Height => Bottom - Top;
}

public sealed class Cat
{
    readonly Random random;
    readonly Schedule schedule;
    public Preferences P { get; }
    public Pose Frame { get; private set; } = Idle;
    public bool Right { get; private set; }
    public string Text { get; private set; } = "";
    public bool Sleeping => P.Until.HasValue;
    public bool Held { get; private set; }
    public double X => P.X;
    public double Y => P.Y;
    double Size => P.Size;
    Area ground, support, target;
    double remaining, speech, nextMessage, speedY, alertTime, reactionTime;
    int lastLine = -1;
    int[] messageOrder = [];
    int nextLine;
    bool falling = true, climbing, onRight, pending;
    Pose reaction;
    Activity activity;
    Pose[] routine = [Idle];
    public const int Slot = 12;
    public Cat(Preferences p, Random rng)
    {
        P = p;
        P.UpgradeMessages();
        schedule = new(rng);
        random = rng;
        if (Sleeping) Frame = Snooze;
        else Say("Let's get to work.");
        ResetClock();
    }
    void ResetClock() => nextMessage = Math.Max(1, P.IntervalMinutes) * 60 * (1 + random.NextDouble() * 4 / 3);
    public void ResetMessages()
    {
        messageOrder = [];
        nextLine = 0;
        lastLine = -1;
        Text = "";
        ResetClock();
    }
    void SayNext(DateTimeOffset now)
    {
        // Shuffle without replacement. Keep the two personalized defaults six turns apart.
        if (nextLine == messageOrder.Length || messageOrder.Length != P.Lines.Length)
        {
            messageOrder = Enumerable.Range(0, P.Lines.Length).ToArray();
            var named = messageOrder.Where(i => P.Lines[i]?.Contains("{name}") == true).ToArray();
            if (named.Length > 0 && named.Length < messageOrder.Length)
            {
                var plain = messageOrder.Except(named).ToArray();
                random.Shuffle(plain);
                random.Shuffle(named);
                int n = 0, p = 0;
                for (int i = 0; i < messageOrder.Length; i++)
                    messageOrder[i] = (i + 1) * named.Length / messageOrder.Length > n
                        ? named[n++] : plain[p++];
            }
            else random.Shuffle(messageOrder);
            if (messageOrder.Length > 1 && messageOrder[0] == lastLine)
                (messageOrder[0], messageOrder[1]) = (messageOrder[1], messageOrder[0]);
            nextLine = 0;
        }
        lastLine = messageOrder[nextLine++];
        Say((P.Lines[lastLine] ?? "").Replace("{time}", now.ToString("h:mm tt")).Replace("{name}", "Vardhan"));
    }

    public void Say(string msg)
    {
        if (!Sleeping && P.Messages) { Text = msg; speech = 4; }
    }
    public void Quiet(DateTimeOffset until)
    {
        P.Until = until;
        Text = "";
        Frame = Snooze;
        pending = climbing = falling = Held = Right = false;
        remaining = alertTime = reactionTime = speedY = 0;
        support = default;
    }
    public void WakeUp()
    {
        P.Until = null;
        Drop();
        ResetClock();
    }
    public void Grab()
    {
        Held = true;
        if (!Sleeping) Frame = Drag;
        climbing = false;
        remaining = alertTime = reactionTime = 0;
        Text = "";
    }
    public void Release()
    {
        Held = false;
        if (!Sleeping) Drop();
    }
    public void Move(double x, double y, Area screen)
    {
        P.X = Math.Clamp(x, screen.Left, Math.Max(screen.Left, screen.Right - Size));
        P.Y = Math.Clamp(y, screen.Top, Math.Max(screen.Top, screen.Bottom - Size));
    }
    public void Notify()
    {
        if (!Sleeping && !Held && alertTime <= 0) pending = true;
    }
    public void CancelAlerts() { pending = false; alertTime = 0; Text = ""; }
    public void Interact(Pose action)
    {
        if (Sleeping || Held) return;
        CancelAlerts();
        if (climbing) Drop();
        reaction = action;
        reactionTime = action == Box ? 10 : 4;
        Say(action switch
        {
            Bonk => "Still standing.",
            Eat => "Fueled up.",
            Box => "Base camp.",
            Pet => "Solid.",
            _ => "Game on."
        });
    }
    void Drop()
    {
        support = default;
        falling = true;
        speedY = 0;
        climbing = false;
        remaining = 0;
        Frame = Fall;
    }
    void FallStep(double dt, IReadOnlyList<Area> windows)
    {
        speedY += 1300 * dt;
        var foot = Y + Size;
        var next = foot + speedY * dt;
        var surface = ground;
        foreach (var w in windows)
            if (w.Top >= foot && w.Top < surface.Top && X >= w.Left && X + Size <= w.Right) surface = w;
        if (next < surface.Top)
        {
            Frame = Fall;
            P.Y = next - Size;
            return;
        }
        P.Y = surface.Top - Size;
        support = surface;
        falling = false;
        Frame = speedY > 720 ? Splat : Land;
        if (reactionTime <= 0)
        {
            reaction = Frame;
            reactionTime = Frame == Splat ? .85 : .22;
            if (Frame == Splat && Text.Length == 0 && random.Next(4) == 0) Say("Get back up.");
        }
    }
    void Begin(IReadOnlyList<Area> windows)
    {
        remaining = Slot;
        activity = schedule.Take();
        if ((activity == Activity.Goofy && !P.Goofy) || (activity == Activity.Climb && !P.Climbing)) activity = Activity.Explore;
        routine = activity switch
        {
            Activity.Rest => [Nap],
            Activity.Observe => [Sit, Idle],
            Activity.Groom => [Groom, Stretch],
            Activity.Goofy => random.GetItems<Pose[]>([
                [Wiggle, Pounce], [Zoom, Sit], [Chase, Box]], 1)[0],
            _ => [Walk]
        };
        if (activity != Activity.Climb) return;
        var higher = windows.Where(w => w.Top < Y + Size - 5 && w.Width >= Size).ToArray();
        if (higher.Length > 0 && random.Next(4) != 0)
        {
            target = higher[random.Next(higher.Length)];
            onRight = Math.Abs(X - target.Right) < Math.Abs(X + Size - target.Left);
        }
        else
        {
            target = default;
            onRight = Right;
        }
        climbing = true;
        support = default;
    }
    bool Approach(double goal, double distance)
    {
        Right = goal > X;
        P.X += Math.Clamp(goal - X, -distance, distance);
        return Math.Abs(X - goal) < .01;
    }
    void ClimbStep(double dt, Area screen, IReadOnlyList<Area> windows)
    {
        if (target.Id != 0)
        {
            target = windows.FirstOrDefault(w => w.Id == target.Id);
            if (target.Id == 0 || target.Width < Size || target.Top < screen.Top + Size) { Drop(); return; }
        }
        bool wall = target.Id == 0;
        double edge = wall ? (onRight ? screen.Right - Size : screen.Left)
            : Math.Clamp(onRight ? target.Right - Size * .1 : target.Left - Size * .9, screen.Left, screen.Right - Size);
        if (!Approach(edge, dt * Math.Max(270, screen.Width / 4))) { Frame = Run; return; }
        Right = wall ? onRight : !onRight;
        if (wall)
        {
            Frame = remaining > 3 ? Scratch : Climb;
            P.Y = Math.Clamp(Y + (Frame == Climb ? -85 : 0) * dt, screen.Top, screen.Bottom - Size);
            return;
        }
        Frame = Climb;
        P.Y = Math.Max(target.Top - Size, Y - dt * Math.Max(180, screen.Height / 5));
        if (Y <= target.Top - Size)
        {
            support = target;
            P.X = onRight ? target.Right - Size : target.Left;
            climbing = false;
            routine = [Perch, Sit];
            remaining = Math.Max(remaining, 1);
            perchStart = remaining;
        }
    }
    double perchStart;
    public void Tick(double dt, DateTimeOffset now, Area screen, IReadOnlyList<Area> windows, Area notificationScreen)
    {
        ground = new(screen.Left, screen.Bottom, screen.Right, screen.Bottom);
        if (Sleeping && now >= P.Until) WakeUp();
        if (Sleeping || Held) return;
        if ((speech -= dt) <= 0 || !P.Messages) Text = "";
        if ((nextMessage -= dt) <= 0)
        {
            if (P.Messages && P.Lines is { Length: > 0 } && alertTime <= 0 && reactionTime <= 0)
            {
                SayNext(now);
            }
            ResetClock();
        }
        if (alertTime > 0)
        {
            alertTime -= dt;
            double progress = Math.Clamp((6.5 - alertTime) / 1.15, 0, 1);
            double endX = Math.Max(notificationScreen.Left, notificationScreen.Right - 380 - Size);
            double endY = Math.Max(notificationScreen.Top, notificationScreen.Bottom - Size - 36);
            P.X = alertX + (endX - alertX) * progress;
            P.Y = alertY + (endY - alertY) * progress;
            Right = progress >= 1 || endX > alertX;
            Frame = alertTime > 6.5 ? Alert : progress < 1 ? Run : Point;
            if (Frame == Point && !pointed) { pointed = true; Say("Heads up."); }
            if (alertTime <= 0) Drop();
            return;
        }
        if (!falling && !climbing)
        {
            var current = support.Id == 0 ? ground : windows.FirstOrDefault(w => w.Id == support.Id);
            if (current.Width < Size || (support.Id != 0 && current.Id == 0)) Drop();
            else
            {
                if (support.Id != 0) P.X += current.Left - support.Left;
                support = current;
                P.X = Math.Clamp(X, current.Left, current.Right - Size);
                P.Y = current.Top - Size;
            }
        }
        if (falling) { FallStep(dt, windows); return; }
        if (reactionTime > 0)
        {
            reactionTime -= dt;
            Frame = reaction switch
            {
                Bonk when reactionTime < 2.8 => Sulk,
                Eat when reactionTime < 1.6 => Pet,
                _ => reaction
            };
            return;
        }
        if (pending)
        {
            alertX = X; alertY = Y;
            pending = pointed = climbing = false;
            remaining = 0;
            alertTime = 7;
            Frame = Alert;
            return;
        }
        if (remaining <= 0)
        {
            if (climbing) { Drop(); return; }
            Begin(windows);
        }
        if (climbing) ClimbStep(dt, screen, windows);
        else
        {
            var duration = activity == Activity.Climb ? perchStart : Slot;
            Frame = routine[Math.Clamp((int)((1 - remaining / duration) * routine.Length), 0, routine.Length - 1)];
            double speed = Frame switch { Walk or Perch => 66, Run => 170, Zoom => 410, Pounce => 125, _ => 0 };
            if (speed > 0)
            {
                P.X = Math.Clamp(X + dt * speed * (Right ? 1 : -1), support.Left, support.Right - Size);
                if (X == support.Left) Right = true;
                if (X == support.Right - Size) Right = false;
            }
        }
        remaining -= dt;
    }
    double alertX, alertY;
    bool pointed;
}
