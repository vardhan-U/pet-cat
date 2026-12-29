using System;
using System.Windows;
using System.Windows.Threading;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Pippin;

internal sealed class Alerts(Cat cat)
{
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    DateTimeOffset after = DateTimeOffset.UtcNow;
    bool busy;
    int generation;
    public string Status { get; private set; } = "Disabled";
    public void Start()
    {
        timer.Tick += async (_, _) =>
        {
            if (busy) return;
            var since = after;
            after = DateTimeOffset.UtcNow;
            if (!cat.P.Alerts || cat.Sleeping || cat.Held || !Desktop.CanAlert) return;
            busy = true;
            var token = generation;
            try
            {
                var items = await UserNotificationListener.Current.GetNotificationsAsync(NotificationKinds.Toast);
                if (token != generation || !cat.P.Alerts || cat.Sleeping) return;
                foreach (var item in items)
                {
                    if (item.CreationTime <= since || item.CreationTime > after) continue;
                    if (!cat.P.Matches(item.AppInfo.DisplayInfo.DisplayName)) continue;
                    cat.Notify();
                    break;
                }
            }
            catch (Exception) { Disable("Access unavailable"); }
            finally { busy = false; }
        };
        if (cat.P.Alerts) Enable(false);
    }
    public void Discard()
    {
        generation++;
        after = DateTimeOffset.UtcNow;
        cat.CancelAlerts();
    }
    public void Disable(string reason = "Disabled")
    {
        timer.Stop();
        cat.P.Alerts = false;
        Status = reason;
        Discard();
    }
    public async void Enable(bool ask)
    {
        try
        {
            var listener = UserNotificationListener.Current;
            var access = ask ? await listener.RequestAccessAsync() : listener.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed) throw new UnauthorizedAccessException();
            after = DateTimeOffset.UtcNow;
            cat.P.Alerts = true;
            Status = "Listening";
            timer.Start();
        }
        catch (Exception)
        {
            Disable("Permission or package required");
            if (ask) MessageBox.Show("Windows notification access is unavailable. Use the packaged installation and allow notification access in Windows Settings. Pippin can still roam.", "Pippin");
        }
    }
}
