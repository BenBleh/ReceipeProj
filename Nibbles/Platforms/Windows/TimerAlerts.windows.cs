using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Microsoft.Toolkit.Uwp.Notifications;
using Nibbles.Models;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    private static ToastNotifierCompat Notifier => ToastNotificationManagerCompat.CreateToastNotifier();
    private static bool registered;

    private static void Register()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot find the Nibbles executable.");
        using var protocol = Registry.CurrentUser.CreateSubKey(@"Software\Classes\nibbles");
        protocol.SetValue("", "URL:Nibbles timers");
        protocol.SetValue("URL Protocol", "");
        using var command = protocol.CreateSubKey(@"shell\open\command");
        command.SetValue("", $"\"{executable}\" \"%1\"");
        if (!registered)
        {
            // Unpackaged apps must send once before Windows accepts scheduled toasts.
            var xml = new XmlDocument();
            xml.LoadXml("<toast><visual><binding template=\"ToastGeneric\"><text>Nibbles timers ready</text></binding></visual></toast>");
            Notifier.Show(new ToastNotification(xml)
            {
                SuppressPopup = true, Tag = "registration", Group = "timers",
                ExpirationTime = DateTimeOffset.Now.AddSeconds(15)
            });
            ToastNotificationManagerCompat.History.Remove("registration", "timers");
            registered = true;
        }
    }

    public partial Task<string?> PrepareAsync()
    {
        try
        {
            Register();
            return Task.FromResult<string?>(Notifier.Setting == NotificationSetting.Enabled ? null
                : "Enable Nibbles notifications in Windows settings for background timer alerts.");
        }
        catch (COMException exception) when (exception.HResult == unchecked((int)0x80070490))
        {
            return Task.FromResult<string?>("Windows could not register timer notifications. Reinstall Nibbles or start without background alerts.");
        }
    }

    public partial Task ScheduleAsync(RecipeTimer timer)
    {
        Register();
        if (Notifier.Setting != NotificationSetting.Enabled)
            throw new InvalidOperationException("Windows notifications are disabled. Enable them or start without alerts.");
        Cancel(timer);
        var xml = new XmlDocument();
        var title = SecurityElement.Escape(timer.RecipeTitle.Length > 0
            ? timer.RecipeTitle + (timer.Step >= 0 ? $" · Step {timer.Step + 1}" : "") : "Nibbles timer");
        var action = SecurityElement.Escape(timer.Action);
        xml.LoadXml($"<toast activationType=\"protocol\" launch=\"nibbles://timer/{timer.Id}\"><visual><binding template=\"ToastGeneric\"><text>Timer finished</text><text>{title}</text><text>{action}</text></binding></visual><audio src=\"ms-winsoundevent:Notification.Default\"/></toast>");
        var scheduled = new ScheduledToastNotification(xml, timer.DueUtc)
        {
            Id = "T" + timer.Id.ToString("N")[..14], Tag = timer.Id.ToString("N")[..16], Group = "timers"
        };
        Notifier.AddToSchedule(scheduled);
        return Task.CompletedTask;
    }

    public partial void Cancel(RecipeTimer timer)
    {
        Register();
        var id = timer.Id.ToString("N")[..16];
        foreach (var scheduled in Notifier.GetScheduledToastNotifications().Where(item => item.Tag == id && item.Group == "timers"))
            Notifier.RemoveFromSchedule(scheduled);
        ToastNotificationManagerCompat.History.Remove(id, "timers");
    }

    [DllImport("user32.dll")]
    private static extern bool MessageBeep(uint type);
    public partial void PlayForegroundSound() => MessageBeep(0x40);
    public partial async Task OpenSettingsAsync()
    {
        if (!await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:notifications")))
            throw new InvalidOperationException("Windows could not open notification settings.");
    }
}
