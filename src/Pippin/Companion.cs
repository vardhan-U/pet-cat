using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using static Pippin.Pose;

namespace Pippin;

internal sealed class Companion : Application
{
    [STAThread]
    public static void Main()
    {
        using var mutex = new Mutex(true, @"Local\Vardhan.Pippin", out bool first);
        if (first) new Companion().Run();
    }

    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pippin");
    static readonly string file = Path.Combine(folder, "settings.json");
    static readonly JsonSerializerOptions json = new() { WriteIndented = true };
    static Preferences Load()
    {
        try
        {
            var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(file)) ?? new();
            p.Size = Math.Clamp(p.Size, 48, 128);
            p.Apps ??= "Antigravity";
            return p;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }
    readonly Preferences p = Load();
    Cat cat = null!;
    Alerts alerts = null!;
    readonly Image sprite = new() { Stretch = System.Windows.Media.Stretch.Fill };
    readonly TextBlock words = new()
    {
        FontFamily = new("Segoe UI"),
        FontSize = 12,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brushes.WhiteSmoke,
        MaxWidth = 144,
        MaxHeight = 34,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center
    };
    static Window Overlay() => new()
    {
        WindowStyle = WindowStyle.None,
        ResizeMode = ResizeMode.NoResize,
        ShowInTaskbar = false,
        ShowActivated = false,
        AllowsTransparency = true,
        Background = Brushes.Transparent,
        Topmost = true,
        WindowStartupLocation = WindowStartupLocation.Manual,
        Left = -2000,
        Top = -2000,
        Width = 80,
        Height = 80
    };
    readonly Window pet = Overlay(), bubble = Overlay();
    readonly Forms.ContextMenuStrip menu = new();
    readonly Forms.NotifyIcon tray = new();
    readonly DispatcherTimer clock = new(DispatcherPriority.Background);
    readonly Stopwatch time = new();
    readonly BitmapSource[,] atlas = new BitmapSource[Enum.GetValues<Pose>().Length, 12];
    List<Area> windows = [];
    double last, scan, saveAt, dx, dy;
    bool hidden;
    string saved = "";
    Pose previous;
    double poseStart;

    void Save()
    {
        var data = JsonSerializer.Serialize(p, json);
        if (data == saved) return;
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(file + ".tmp", data);
            File.Move(file + ".tmp", file, true);
            saved = data;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { tray.Text = "Pippin - settings could not be saved"; }
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        cat = new(p, new Random());
        alerts = new(cat);
        var sheet = new BitmapImage(new Uri("pack://application:,,,/sprites.png"));
        for (int r = 0; r < atlas.GetLength(0); r++)
            for (int i = 0; i < 12; i++)
            {
                var tile = new CroppedBitmap(sheet, new Int32Rect(i * 64, r * 64, 64, 64));
                tile.Freeze();
                atlas[r, i] = tile;
            }
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.NearestNeighbor);
        pet.Content = sprite;
        bubble.Content = new Border
        {
            Child = words,
            Background = new SolidColorBrush(Color.FromRgb(32, 41, 49)),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(7, 3, 7, 3)
        };
        Desktop.Prepare(pet, false);
        Desktop.Prepare(bubble, true);
        pet.MouseRightButtonUp += (_, _) => menu.Show(Forms.Cursor.Position);
        pet.MouseLeftButtonDown += (_, _) =>
        {
            var mouse = Forms.Cursor.Position;
            dx = mouse.X - cat.X; dy = mouse.Y - cat.Y;
            if (pet.CaptureMouse()) cat.Grab();
        };
        pet.MouseMove += (_, _) =>
        {
            if (!cat.Held) return;
            var mouse = Forms.Cursor.Position;
            cat.Move(mouse.X - dx, mouse.Y - dy, Desktop.At(mouse.X, mouse.Y));
            Desktop.Place(pet, cat.X, cat.Y, p.Size, p.Size);
        };
        pet.MouseLeftButtonUp += (_, _) => pet.ReleaseMouseCapture();
        pet.LostMouseCapture += (_, _) => { if (cat.Held) { cat.Release(); Save(); } };
        tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application;
        tray.Text = "Pippin";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += (_, _) => { if (cat.Sleeping) WakeCat(); else cat.Interact(Pet); };
        menu.Opening += (_, args) => { BuildMenu(); args.Cancel = false; };
        menu.Items.Add("Pippin");
        menu.Closed += (_, _) => Save();
        alerts.Start();
        SessionEnding += (_, _) => Save();
        time.Start();
        clock.Tick += (_, _) => Update();
        Update();
        clock.Start();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        Save();
        tray.Dispose();
        menu.Dispose();
        base.OnExit(e);
    }
    void Update()
    {
        var now = time.Elapsed.TotalSeconds;
        var dt = Math.Min(.08, now - last);
        last = now;
        clock.Interval = TimeSpan.FromMilliseconds(cat.Sleeping || hidden ? 500 : 25);
        if (menu.Visible) return;
        var area = Desktop.At(cat.X + p.Size / 2, cat.Y + p.Size / 2);
        if (now >= scan)
        {
            scan = now + .15;
            hidden = p.FullscreenHide && Desktop.Fullscreen();
            if (hidden)
            {
                pet.Hide(); bubble.Hide();
                alerts.Discard();
                return;
            }
            if (!cat.Held && cat.Frame is not Alert and not Pose.Point) cat.Move(cat.X, cat.Y, area);
            if (!cat.Sleeping) windows = Desktop.Ledges(area, p.Size);
        }
        if (hidden) return;
        if (cat.Sleeping && DateTimeOffset.Now >= p.Until) WakeCat();
        cat.Tick(dt, DateTimeOffset.Now, area, windows, Desktop.Work(Forms.Screen.PrimaryScreen!));
        if (previous != cat.Frame)
        {
            if (cat.Frame == Alert && p.Sound) System.Media.SystemSounds.Asterisk.Play();
            previous = cat.Frame;
            poseStart = now;
        }
        int frame = cat.Sleeping ? 0 : (int)((now - poseStart) * (cat.Frame is Nap or Idle ? 4 : 12)) % 12;
        sprite.Source = atlas[(int)cat.Frame, frame];
        if (sprite.RenderTransform is not ScaleTransform scale || scale.ScaleX != (cat.Right ? -1 : 1))
        {
            sprite.RenderTransformOrigin = new Point(.5, .5);
            sprite.RenderTransform = new ScaleTransform(cat.Right ? -1 : 1, 1);
        }
        if (!pet.IsVisible) pet.Show();
        Desktop.Place(pet, cat.X, cat.Y, p.Size, p.Size);
        if (cat.Text.Length > 0 && !cat.Sleeping && !cat.Held)
        {
            words.Text = cat.Text;
            var dpi = VisualTreeHelper.GetDpi(pet).DpiScaleX;
            words.Measure(new Size(144, 34));
            int w = (int)Math.Ceiling((Math.Ceiling(words.DesiredSize.Width) + 14) * dpi);
            int h = (int)Math.Ceiling((Math.Ceiling(words.DesiredSize.Height) + 6) * dpi);
            var x = Math.Clamp(cat.X + (p.Size - w) / 2, area.Left, Math.Max(area.Left, area.Right - w));
            var y = cat.Y - h >= area.Top ? cat.Y - h : cat.Y + p.Size;
            if (!bubble.IsVisible) bubble.Show();
            Desktop.Place(bubble, x, y, w, h);
        }
        else if (bubble.IsVisible) bubble.Hide();
        if (now > saveAt) { Save(); saveAt = now + 30; }
    }
    void WakeCat()
    {
        alerts.Discard();
        cat.WakeUp();
        scan = 0;
        Save();
    }
    void Sleep(DateTimeOffset until)
    {
        alerts.Discard();
        cat.Quiet(until);
        bubble.Hide();
        Save();
        Update();
    }
    void BuildMenu()
    {
        while (menu.Items.Count > 0) menu.Items[0].Dispose();
        menu.BackColor = System.Drawing.Color.FloralWhite;
        menu.ForeColor = System.Drawing.Color.FromArgb(59, 39, 52);
        var items = menu.Items;
        Forms.ToolStripMenuItem Add(string label, Action? run = null, Forms.ToolStripItemCollection? group = null, bool check = false)
        {
            var item = new Forms.ToolStripMenuItem(label) { Checked = check };
            if (run != null) item.Click += (_, _) => { run(); Save(); };
            (group ?? items).Add(item);
            return item;
        }
        Add("Pippin   /   " + cat.Frame).Enabled = false;
        items.Add(new Forms.ToolStripSeparator());
        if (cat.Sleeping) Add("Wake Pippin", WakeCat);
        else
        {
            foreach (var (title, pose) in new[] { ("Feed", Eat), ("Pet", Pet), ("Bonk", Bonk), ("Play", Play), ("Give a box", Box) })
                Add(title, () => cat.Interact(pose));
            var sleep = Add("Snooze").DropDownItems;
            foreach (var mins in new[] { 15, 30, 60, 120 }) Add(mins + " minutes", () => Sleep(DateTimeOffset.Now.AddMinutes(mins)), sleep);
            Add("Until tomorrow", () => Sleep(new DateTimeOffset(DateTime.Today.AddDays(1).AddHours(8))), sleep);
            Add("Until I wake Pippin", () => Sleep(DateTimeOffset.MaxValue), sleep);
            Add("Stay here", () => Sleep(DateTimeOffset.MaxValue));
        }
        items.Add(new Forms.ToolStripSeparator());
        var options = Add("Settings").DropDownItems;
        var sizes = Add("Size", null, options).DropDownItems;
        foreach (var n in new[] { 48, 64, 80, 96, 128 }) Add(n + " px", () => { p.Size = n; scan = 0; }, sizes, p.Size == n);
        Add("Window climbing", () => p.Climbing = !p.Climbing, options, p.Climbing);
        Add("Goofy activities", () => p.Goofy = !p.Goofy, options, p.Goofy);
        Add("Hide in fullscreen", () => p.FullscreenHide = !p.FullscreenHide, options, p.FullscreenHide);
        Add("Speech bubbles", () => { p.Messages = !p.Messages; cat.ResetMessages(); }, options, p.Messages);
        var timings = Add("Message interval", null, options).DropDownItems;
        foreach (int m in new[] { 5, 15, 30, 60 }) Add($"{m}–{Math.Round(m * 7.0 / 3)} minutes", () => { p.IntervalMinutes = m; cat.ResetMessages(); }, timings, p.IntervalMinutes == m);
        Add("Edit messages…", () => Edit(true), options);
        Add("Windows startup apps", () => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true }), options);
        var notices = Add("Notifications").DropDownItems;
        Add(alerts.Status, null, notices).Enabled = false;
        Add(p.Alerts ? "Turn off" : "Request access", () => { if (p.Alerts) alerts.Disable(); else alerts.Enable(true); }, notices);
        Add("Play a sound", () => p.Sound = !p.Sound, notices, p.Sound);
        Add("Choose apps…", () => Edit(false), notices);
        if (!cat.Sleeping) Add("Test pointing", cat.Notify, notices);
        Add("Exit Pippin", () => Shutdown());
    }
    void Edit(bool messages)
    {
        using var form = new Forms.Form
        {
            Text = messages ? "One per line • {name} and {time}" : "App names separated by commas • * for all",
            Width = 480,
            Height = 340,
            StartPosition = Forms.FormStartPosition.CenterScreen
        };
        var box = new Forms.TextBox
        {
            Multiline = true,
            Dock = Forms.DockStyle.Fill,
            ScrollBars = Forms.ScrollBars.Vertical,
            Text = messages ? string.Join(Environment.NewLine, p.Lines ?? []) : p.Apps
        };
        var ok = new Forms.Button { Text = "Save", Dock = Forms.DockStyle.Bottom, DialogResult = Forms.DialogResult.OK };
        form.Controls.Add(box); form.Controls.Add(ok);
        if (form.ShowDialog() != Forms.DialogResult.OK) return;
        if (messages) { p.Lines = box.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); cat.ResetMessages(); }
        else p.Apps = box.Text.Trim();
    }
}
