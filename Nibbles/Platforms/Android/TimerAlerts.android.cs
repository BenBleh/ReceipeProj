using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Nibbles.Models;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    internal const string Channel = "recipe-timers";
    private static Context Context => Android.App.Application.Context;

    private sealed class TimerNotificationPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(33) ? [("android.permission.POST_NOTIFICATIONS", true)] : [];
    }

    internal static NotificationManager Manager =>
        (NotificationManager)Context.GetSystemService(Context.NotificationService)!;
    private static bool NotificationsEnabled =>
        (NotificationManagerCompat.From(Context) ?? throw new InvalidOperationException("Cannot access Android notification settings."))
            .AreNotificationsEnabled();
    internal static PendingIntentFlags IntentFlags => PendingIntentFlags.UpdateCurrent |
        (OperatingSystem.IsAndroidVersionAtLeast(23) ? PendingIntentFlags.Immutable : 0);

    internal static void EnsureChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var channel = new NotificationChannel(Channel, "Recipe timers", NotificationImportance.High)
        {
            Description = "Completion alerts for your cooking timers"
        };
        channel.EnableVibration(true);
        channel.SetSound(Android.Media.RingtoneManager.GetDefaultUri(Android.Media.RingtoneType.Notification),
            new Android.Media.AudioAttributes.Builder()!.SetUsage(Android.Media.AudioUsageKind.Notification)!
                .SetContentType(Android.Media.AudioContentType.Sonification)!.Build());
        Manager.CreateNotificationChannel(channel);
    }

    public partial async Task<string?> PrepareAsync()
    {
        EnsureChannel();
        if (await Permissions.RequestAsync<TimerNotificationPermission>() != PermissionStatus.Granted ||
            !NotificationsEnabled)
            return "Enable notifications to hear timer alerts when Nibbles is in the background.";
        if (OperatingSystem.IsAndroidVersionAtLeast(26) &&
            Manager.GetNotificationChannel(Channel)?.Importance == NotificationImportance.None)
            return "Recipe timer notifications are disabled. Enable the Recipe timers channel in settings.";
        var alarm = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarm.CanScheduleExactAlarms())
            return "Allow alarms and reminders for Nibbles so timers can alert at the correct time in the background.";
        return null;
    }

    internal static int Number(Guid id) => BitConverter.ToInt32(id.ToByteArray()) & int.MaxValue;
    private static PendingIntent AlarmIntent(RecipeTimer timer)
    {
        var intent = new Intent(Context, typeof(TimerAlarmReceiver));
        intent.SetData(Android.Net.Uri.Parse("nibbles://timer/" + timer.Id));
        intent.PutExtra("timer", timer.Id.ToString());
        intent.PutExtra("title", timer.RecipeTitle.Length > 0
            ? timer.RecipeTitle + (timer.Step >= 0 ? $" · Step {timer.Step + 1}" : "") : "Nibbles timer");
        intent.PutExtra("action", timer.Action);
        return PendingIntent.GetBroadcast(Context, Number(timer.Id), intent,
            IntentFlags)!;
    }

    public partial Task ScheduleAsync(RecipeTimer timer)
    {
        EnsureChannel();
        if (!NotificationsEnabled)
            throw new InvalidOperationException("Timer notifications are disabled. Enable them in settings or start without alerts.");
        var alarm = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarm.CanScheduleExactAlarms())
            throw new InvalidOperationException("Allow alarms and reminders in settings before enabling background timer alerts.");
        var pending = AlarmIntent(timer);
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            alarm.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, timer.DueUtc.ToUnixTimeMilliseconds(), pending);
        else alarm.SetExact(AlarmType.RtcWakeup, timer.DueUtc.ToUnixTimeMilliseconds(), pending);
        Manager.Cancel(Number(timer.Id));
        return Task.CompletedTask;
    }

    public partial void Cancel(RecipeTimer timer)
    {
        ((AlarmManager)Context.GetSystemService(Context.AlarmService)!).Cancel(AlarmIntent(timer));
        Manager.Cancel(Number(timer.Id));
    }

    public partial void PlayForegroundSound()
    {
        var sound = Android.Media.RingtoneManager.GetRingtone(Context,
            Android.Media.RingtoneManager.GetDefaultUri(Android.Media.RingtoneType.Notification));
        sound?.Play();
    }

    public partial Task OpenSettingsAsync()
    {
        var alarm = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        Intent intent;
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarm.CanScheduleExactAlarms())
            intent = new Intent(Android.Provider.Settings.ActionRequestScheduleExactAlarm,
                Android.Net.Uri.Parse("package:" + Context.PackageName));
        else if (OperatingSystem.IsAndroidVersionAtLeast(26))
            intent = new Intent(Android.Provider.Settings.ActionAppNotificationSettings)
                .PutExtra(Android.Provider.Settings.ExtraAppPackage, Context.PackageName);
        else intent = new Intent(Android.Provider.Settings.ActionApplicationDetailsSettings,
            Android.Net.Uri.Parse("package:" + Context.PackageName));
        intent.AddFlags(ActivityFlags.NewTask);
        Context.StartActivity(intent);
        return Task.CompletedTask;
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class TimerAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null || !Guid.TryParse(intent.GetStringExtra("timer"), out var id)) return;
        TimerAlerts.EnsureChannel();
        var open = new Intent(context, typeof(MainActivity));
        open.SetAction("nibbles.timer");
        open.SetData(Android.Net.Uri.Parse("nibbles://timer/" + id));
        open.PutExtra("timer", id.ToString());
        open.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        var pending = PendingIntent.GetActivity(context, TimerAlerts.Number(id), open,
            TimerAlerts.IntentFlags);
        var notification = new NotificationCompat.Builder(context, TimerAlerts.Channel)
            .SetSmallIcon(Resource.Drawable.timer_notification)!
            .SetContentTitle("Timer finished")!
            .SetContentText($"{intent.GetStringExtra("title")} · {intent.GetStringExtra("action")}")!
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(
                $"{intent.GetStringExtra("title")}\n{intent.GetStringExtra("action")} · Timer finished"))
            !.SetPriority(NotificationCompat.PriorityHigh)!
            .SetCategory(NotificationCompat.CategoryAlarm)!
            .SetContentIntent(pending)!
            .SetAutoCancel(true)!
            .Build();
        TimerAlerts.Manager.Notify(TimerAlerts.Number(id), notification);
    }
}
