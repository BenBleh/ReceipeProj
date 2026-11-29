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
    private static EventWaitHandle? foregroundEvent;
    private static System.Diagnostics.Process? alarmHost;
    private static string HostKey => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(FileSystem.AppDataDirectory)))[..20];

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
                SuppressPopup = true,
                Tag = "registration",
                Group = "timers",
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
            if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "AlarmHost", "Nibbles.AlarmHost.exe")))
                throw new FileNotFoundException("The repeating alarm helper is missing. Reinstall Nibbles.");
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
        xml.LoadXml($"<toast activationType=\"protocol\" launch=\"nibbles://timer/{timer.Id}\" scenario=\"alarm\"><visual><binding template=\"ToastGeneric\"><text>Alarm ringing</text><text>{title}</text><text>{action} · Sound repeats until Stop</text></binding></visual><audio silent=\"true\"/><actions><action content=\"Stop alarm\" activationType=\"protocol\" arguments=\"nibbles://timer/{timer.Id}/stop\"/></actions></toast>");
        var scheduled = new ScheduledToastNotification(xml, timer.DueUtc)
        {
            Id = "T" + timer.Id.ToString("N")[..14],
            Tag = timer.Id.ToString("N")[..16],
            Group = "timers"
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

    public partial Task SynchronizeAsync(IReadOnlyList<RecipeTimer> timers, bool foreground)
    {
        foregroundEvent ??= new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\Nibbles.TimerForeground." + HostKey);
        var path = Path.Combine(FileSystem.AppDataDirectory, "recipe-timers.json");
        if (foreground)
        {
            File.WriteAllText(path + ".foreground", "");
            foregroundEvent.Set();
        }
        else foregroundEvent.Reset();
        var hostRunning = Mutex.TryOpenExisting(@"Local\Nibbles.AlarmHost." + HostKey, out var existing);
        existing?.Dispose();
        if (timers.Any(timer => timer.AlertsEnabled || foreground) && !hostRunning)
        {
            alarmHost?.Dispose();
            var start = new System.Diagnostics.ProcessStartInfo(
                Path.Combine(AppContext.BaseDirectory, "AlarmHost", "Nibbles.AlarmHost.exe"))
            { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add(path);
            start.ArgumentList.Add(HostKey);
            alarmHost = System.Diagnostics.Process.Start(start)
                ?? throw new InvalidOperationException("Windows could not start the repeating alarm helper.");
        }
        if (File.Exists(path + ".alarm-error"))
            throw new IOException(File.ReadAllText(path + ".alarm-error"));
        return Task.CompletedTask;
    }
    public partial async Task OpenSettingsAsync()
    {
        if (!await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:notifications")))
            throw new InvalidOperationException("Windows could not open notification settings.");
    }
}
