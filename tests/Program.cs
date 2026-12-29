using Pippin;
using System.Text.Json;

int tests = 0;
void Check(bool ok, string what)
{
    if (!ok) throw new Exception(what);
    Console.WriteLine("PASS " + what);
    tests++;
}

var schedule = new Schedule(new Random(17));
for (int n = 0; n < 500; n++)
{
    var cycle = Enumerable.Range(0, 20).Select(_ => schedule.Take()).ToList();
    if (!Enum.GetValues<Activity>().Select(a => cycle.Count(x => x == a)).SequenceEqual([2, 5, 3, 2, 2, 6]))
        throw new Exception("Broken activity budget");
}
Check(true, "500 shuffled cycles with 10% rest, 30% goofy");
var screen = new Area(0, 0, 1280, 960);
var ledge = new Area(40, 400, 630, 650, 1);
var now = DateTimeOffset.Parse("2026-08-05T11:25:00+00:00");
var p = new Preferences();
var cat = new Cat(p, new Random(4));
void Run(double seconds, params Area[] windows)
{
    for (int i = 0; i < Math.Round(seconds * 40); i++)
    {
        now = now.AddMilliseconds(25);
        cat.Tick(.025, now, screen, windows, screen);
    }
}
Check(cat.Text == "Let's get to work.", "short greeting without a name");
var old = new Preferences { Size = 96, Lines = [
    "Hello, Vardhan!", "Vardhan, it's {time}.", "Vardhan, snack break?",
    "Vardhan, do fish think?", "It's {time}, Vardhan. Time for a stretch?",
    "Vardhan, I caught a pixel.", "Vardhan, am I a .exe?"
] };
old.UpgradeMessages();
Check(old.Lines.SequenceEqual(p.Lines) && old.Size == 96, "upgrade only old stock messages");
old.Lines = ["My own reminder"];
old.UpgradeMessages();
Check(old.Lines.SequenceEqual(["My own reminder"]), "keep custom lines");
var coach = new Cat(new Preferences { IntervalMinutes = 1, Climbing = false, Y = 880 }, new Random(7));
var messages = new List<string>();
for (int i = 0; i < 36000 && messages.Count < 24; i++)
{
    string previous = coach.Text;
    coach.Tick(.1, now, screen, [], screen);
    if (previous == "" && coach.Text != "") messages.Add(coach.Text);
}
Check(messages.Count == 24 && messages.Chunk(12).All(c => c.Distinct().Count() == 12),
    "two full cycles of unique lines");
Check(messages.Select((s,i) => s.Contains("Vardhan") == ((i+1)%6 == 0)).All(v => v),
    "only every sixth scheduled default uses Vardhan");
Check(messages.All(s => s.Length <= 24 && !s.Contains('{')), "compact lines with expanded placeholders");
Run(.8, ledge);
Check(cat.Y == 320, "lands on window");
var x = cat.X;
Run(.025, ledge with { Left = 110, Top = 415 });
Check(cat.Y == 335 && Math.Abs(cat.X - x - 70) < 5, "rides moving window");
Run(.025);
Check(cat.Frame == Pose.Fall && cat.Y > 335, "maximized window loses ledge");
Run(1);
Check(cat.Y == 880 && cat.Frame == Pose.Splat, "long drop ends with splat");
cat.Quiet(DateTimeOffset.MaxValue);
cat.Grab();
cat.Move(111, 222, screen);
cat.Release();
cat.Notify();
cat.Interact(Pose.Eat);
Run(120, ledge);
Check(cat.Sleeping && cat.Frame == Pose.Snooze && cat.Text == "" && cat.X == 111 && cat.Y == 222, "absolute snooze and drag");
var copy = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(p))!;
var restart = new Cat(copy, new Random(0));
Check(restart.Sleeping && restart.X == 111 && restart.Y == 222 && restart.Text == "", "snooze survives restart");
cat.Quiet(now.AddSeconds(1));
Run(4);
Check(!cat.Sleeping && cat.Frame != Pose.Point && cat.Text == "", "timed wake with no notification backlog");
cat.Notify();
Run(3);
Check(cat.Frame == Pose.Point && cat.Text == "Heads up." && cat.Right, "points near notification area");
cat.Quiet(DateTimeOffset.MaxValue);
Check(cat.Text == "" && cat.Frame == Pose.Snooze, "snooze preempts active alert");
cat.WakeUp();
Run(3);
cat.Interact(Pose.Bonk);
Run(.6);
Check(cat.Frame == Pose.Bonk && cat.Text == "Still standing.", "bonk reaction");
Run(1);
Check(cat.Frame == Pose.Sulk, "sulks after bonk");
cat.Interact(Pose.Eat);
Run(1);
Check(cat.Frame == Pose.Eat && cat.Text == "Fueled up.", "feed");
Run(2);
Check(cat.Frame == Pose.Pet, "content after feeding");
p.Alerts = true;
Check(p.Matches("Google Antigravity") && !p.Matches("Other"), "app selection");
p.Lines = ["Hey {name}, it's {time}"];
p.IntervalMinutes = 1;
cat.ResetMessages();
bool said = false;
var frames = new HashSet<Pose>();
for (int i = 0; i < 40 * 2000; i++)
{
    Run(.025, ledge);
    frames.Add(cat.Frame);
    if (cat.Text.StartsWith("Hey Vardhan, it's ") && !cat.Text.Contains('{')) said = true;
    if (cat.X < 0 || cat.X > 1200 || cat.Y < 0 || cat.Y > 880) throw new Exception("Escaped screen");
}
Check(said, "custom time messages");
Check(frames.Contains(Pose.Climb) && frames.Contains(Pose.Perch) && frames.Contains(Pose.Scratch), "climbs walls and windows, perches, scratches");
Check(true, "2,000 simulated seconds inside work area");
Console.WriteLine($"{tests} checks passed.");
