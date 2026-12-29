using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Screen = System.Windows.Forms.Screen;

namespace Pippin;

internal static class Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int L, T, R, B; }
    delegate bool Visitor(nint window, nint data);
    [DllImport("user32")] static extern bool EnumWindows(Visitor visitor, nint data);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern bool IsIconic(nint h);
    [DllImport("user32")] static extern bool IsZoomed(nint h);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern nint GetShellWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h, out uint id);
    [DllImport("user32", EntryPoint = "GetWindowLongW")] static extern int Style(nint h, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongW")] static extern int SetStyle(nint h, int index, int value);
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int height, uint flags);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int attr, out Rect rect, int size);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int attr, out int value, int size);
    [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int state);
    public static bool CanAlert => SHQueryUserNotificationState(out int state) != 0 || state == 5;
    public static bool Fullscreen()
    {
        var h = GetForegroundWindow();
        if (h == 0 || h == GetShellWindow() || IsIconic(h) || (Style(h, -16) & 0xc00000) != 0) return false;
        var b = Screen.FromHandle(h).Bounds;
        return DwmGetWindowAttribute(h, 9, out Rect r, 16) == 0 && r.L <= b.Left && r.R >= b.Right && r.T <= b.Top && r.B >= b.Bottom;
    }
    public static Area Work(Screen s)
    {
        var r = s.WorkingArea;
        return new(r.Left, r.Top, r.Right, r.Bottom);
    }
    public static Area At(double x, double y) => Work(Screen.FromPoint(new((int)x, (int)y)));
    public static void Prepare(Window w, bool passive)
    {
        var h = new WindowInteropHelper(w).EnsureHandle();
        // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE. Only the speech window is fully click-through.
        SetStyle(h, -20, Style(h, -20) | 0x08000080 | (passive ? 0x20 : 0));
    }
    public static void Place(Window w, double x, double y, int width, int height)
    {
        SetWindowPos(new WindowInteropHelper(w).Handle, -1, (int)Math.Round(x), (int)Math.Round(y), width, height, 0x10);
    }
    public static List<Area> Ledges(Area work, int size)
    {
        var result = new List<Area>();
        var above = new List<Rect>();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || IsIconic(h) || h == GetShellWindow()) return true;
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == Environment.ProcessId || (Style(h, -20) & 0x80) != 0 ||
               DwmGetWindowAttribute(h, 14, out int cloaked, 4) == 0 && cloaked != 0 ||
               DwmGetWindowAttribute(h, 9, out Rect r, 16) != 0 ||
               r.R <= work.Left || r.L >= work.Right || r.B <= work.Top || r.T >= work.Bottom) return true;
            if (!IsZoomed(h) && r.T >= work.Top + size && r.T < work.Bottom && r.B - r.T >= size && (Style(h, -16) & 0xc00000) != 0)
            {
                // EnumWindows visits the front first. Retain the longest exposed segment.
                var spans = new List<(double l, double r)> { (Math.Max(work.Left, r.L), Math.Min(work.Right, r.R)) };
                foreach (var cover in above)
                {
                    if (cover.B < r.T - size || cover.T > r.T) continue;
                    for (int i = spans.Count - 1; i >= 0; i--)
                    {
                        var (l, end) = spans[i];
                        if (cover.R <= l || cover.L >= end) continue;
                        spans.RemoveAt(i);
                        if (cover.L - l >= size) spans.Add((l, cover.L));
                        if (end - cover.R >= size) spans.Add((cover.R, end));
                    }
                }
                Area best = default;
                foreach (var (l, end) in spans)
                    if (end - l >= size && end - l > best.Width) best = new(l, r.T, end, r.B, h.ToInt64());
                if (best.Width > 0) result.Add(best);
            }
            above.Add(r);
            return true;
        }, 0);
        return result;
    }
}
