using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Nibbles.Models;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    internal const string Channel = "recipe-timer-alarms";
    internal static Context Context => Android.App.Application.Context;
    internal static NotificationManager Manager =>
        (NotificationManager)Context.GetSystemService(Context.NotificationService)!;
    internal static PendingIntentFlags IntentFlags => PendingIntentFlags.UpdateCurrent |
        (OperatingSystem.IsAndroidVersionAtLeast(23) ? PendingIntentFlags.Immutable : 0);

    private sealed class TimerNotificationPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(33) ? [("android.permission.POST_NOTIFICATIONS", true)] : [];
    }

    private static bool NotificationsEnabled =>
        (NotificationManagerCompat.From(Context) ?? throw new InvalidOperationException("Cannot access Android notification settings."))
            .AreNotificationsEnabled();

    internal static void EnsureChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var channel = new NotificationChannel(Channel, "Recipe timer alarms", NotificationImportance.High)
        {
            Description = "Repeating cooking alarms with a Stop alarm action"
        };
        channel.EnableVibration(true);
        // The media player owns the repeating alarm; the notification itself is silent.
        channel.SetSound(null, null);
        Manager.CreateNotificationChannel(channel);
    }

    public partial async Task<string?> PrepareAsync()
    {
        EnsureChannel();
        if (await Permissions.RequestAsync<TimerNotificationPermission>() != PermissionStatus.Granted || !NotificationsEnabled)
            return "Enable notifications to see and stop timer alarms when Nibbles is in the background.";
        if (OperatingSystem.IsAndroidVersionAtLeast(26) &&
            Manager.GetNotificationChannel(Channel)?.Importance == NotificationImportance.None)
            return "Recipe timer alarms are disabled. Enable the Recipe timer alarms channel in settings.";
        var alarm = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarm.CanScheduleExactAlarms())
            return "Allow alarms and reminders for Nibbles so repeating alarms start on time in the background.";
        return null;
    }

    internal static int Number(Guid id) => BitConverter.ToInt32(id.ToByteArray()) & int.MaxValue;
    private static PendingIntent AlarmIntent(RecipeTimer timer)
    {
        var intent = new Intent(Context, typeof(TimerAlarmReceiver));
        intent.SetData(Android.Net.Uri.Parse("nibbles://timer/" + timer.Id));
        intent.PutExtra("timer", timer.Id.ToString());
        return PendingIntent.GetBroadcast(Context, Number(timer.Id), intent, IntentFlags)!;
    }

    public partial Task ScheduleAsync(RecipeTimer timer)
    {
        EnsureChannel();
        if (!NotificationsEnabled)
            throw new InvalidOperationException("Timer notifications are disabled. Enable them or start without background alarms.");
        var alarm = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarm.CanScheduleExactAlarms())
            throw new InvalidOperationException("Allow alarms and reminders before enabling background timer alarms.");
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            alarm.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, timer.DueUtc.ToUnixTimeMilliseconds(), AlarmIntent(timer));
        else alarm.SetExact(AlarmType.RtcWakeup, timer.DueUtc.ToUnixTimeMilliseconds(), AlarmIntent(timer));
        Manager.Cancel(Number(timer.Id));
        return Task.CompletedTask;
    }

    public partial void Cancel(RecipeTimer timer)
    {
        ((AlarmManager)Context.GetSystemService(Context.AlarmService)!).Cancel(AlarmIntent(timer));
        TimerAlarmService.Remove(timer.Id);
        Manager.Cancel(Number(timer.Id));
    }

    public partial Task SynchronizeAsync(IReadOnlyList<RecipeTimer> timers, bool foreground) =>
        MainThread.InvokeOnMainThreadAsync(() => TimerAlarmService.Synchronize(timers, foreground));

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

    internal static Notification Notification(RecipeTimer? timer, string? error = null)
    {
        var builder = new NotificationCompat.Builder(Context, Channel)
            .SetSmallIcon(Resource.Drawable.timer_notification)!
            .SetContentTitle(error is null ? "Alarm ringing" : "Timer alarm could not start")!
            .SetContentText(error ?? (timer is null ? "Restoring timer alarms…" :
                $"{timer.RecipeTitle} · {timer.Action} · Sound repeats until Stop"))!
            .SetPriority(NotificationCompat.PriorityHigh)!
            .SetCategory(NotificationCompat.CategoryAlarm)!
            .SetOngoing(error is null)!
            .SetAutoCancel(false)!
            .SetOnlyAlertOnce(true)!;
        if (timer is not null)
        {
            var open = new Intent(Context, typeof(MainActivity));
            open.SetData(Android.Net.Uri.Parse("nibbles://timer/" + timer.Id));
            open.PutExtra("timer", timer.Id.ToString());
            open.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
            builder.SetContentIntent(PendingIntent.GetActivity(Context, Number(timer.Id), open, IntentFlags));
            var stop = new Intent(Context, typeof(TimerStopReceiver));
            stop.SetData(Android.Net.Uri.Parse("nibbles://timer/" + timer.Id + "/stop"));
            stop.PutExtra("timer", timer.Id.ToString());
            builder.AddAction(Resource.Drawable.timer_notification, "Stop alarm",
                PendingIntent.GetBroadcast(Context, Number(timer.Id), stop, IntentFlags));
        }
        return builder.Build() ?? throw new InvalidOperationException("Could not build the Android timer notification.");
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class TimerAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || !Guid.TryParse(intent?.GetStringExtra("timer"), out var id)) return;
        try { TimerAlarmService.Start(context); }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError("Could not start background timer alarm: {0}", exception);
            TimerAlerts.EnsureChannel();
            TimerAlerts.Manager.Notify(TimerAlerts.Number(id), TimerAlerts.Notification(null,
                "Open Nibbles to ring and stop this timer. " + exception.Message));
        }
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class TimerStopReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (!Guid.TryParse(intent?.GetStringExtra("timer"), out var id)) return;
        var pending = GoAsync();
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try { await RecipeTimerService.StopNotificationAsync(id); }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.TraceError("Could not stop timer alarm: {0}", exception);
                TimerAlerts.Manager.Notify(TimerAlerts.Number(id), TimerAlerts.Notification(null,
                    "Could not stop this alarm. Open Nibbles and try again. " + exception.Message));
            }
            finally { pending?.Finish(); }
        });
    }
}

[Service(Enabled = true, Exported = false, ForegroundServiceType = Android.Content.PM.ForegroundService.TypeMediaPlayback)]
public sealed class TimerAlarmService : Service
{
    private const int ServiceNotification = 2147483600;
    private static TimerAlarmService? instance;
    private readonly Dictionary<Guid, RecipeTimer> ringing = [];
    private Android.Media.MediaPlayer? player;
    private System.Threading.Timer? ticker;
    private string notificationState = "";

    internal static void Start(Context context)
    {
        var intent = new Intent(context, typeof(TimerAlarmService));
        if (OperatingSystem.IsAndroidVersionAtLeast(26)) context.StartForegroundService(intent);
        else context.StartService(intent);
    }

    internal static void Synchronize(IReadOnlyList<RecipeTimer> timers, bool foreground)
    {
        var alarms = timers.Where(timer => timer.ShouldRing(DateTimeOffset.UtcNow, foreground)).ToList();
        if (instance is { } service) service.Apply(alarms);
        else if (alarms.Count > 0) Start(TimerAlerts.Context);
    }

    internal static void Remove(Guid id)
    {
        if (instance is not { } service) return;
        service.ringing.Remove(id);
        service.Apply(service.ringing.Values.ToList());
    }

    public override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        TimerAlerts.EnsureChannel();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        StartForeground(ServiceNotification, TimerAlerts.Notification(ringing.Values.FirstOrDefault()));
        ticker ??= new System.Threading.Timer(_ => MainThread.BeginInvokeOnMainThread(async () =>
            await TimerUI.Service.RefreshAsync()), null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        return StartCommandResult.Sticky;
    }

    private void Apply(List<RecipeTimer> timers)
    {
        var removed = ringing.Keys.Except(timers.Select(timer => timer.Id)).ToList();
        foreach (var id in removed) TimerAlerts.Manager.Cancel(TimerAlerts.Number(id));
        ringing.Clear();
        foreach (var timer in timers) ringing.Add(timer.Id, timer);
        if (timers.Count == 0)
        {
            player?.Stop();
            player?.Release();
            player?.Dispose();
            player = null;
            if (OperatingSystem.IsAndroidVersionAtLeast(24)) StopForeground(StopForegroundFlags.Remove);
            else StopForeground(true);
            StopSelf();
            return;
        }
        if (player is null)
        {
            var next = new Android.Media.MediaPlayer();
            try
            {
                next.SetAudioAttributes(new Android.Media.AudioAttributes.Builder()!
                    .SetUsage(Android.Media.AudioUsageKind.Alarm)!
                    .SetContentType(Android.Media.AudioContentType.Sonification)!.Build());
                next.SetDataSource(this, Android.Media.RingtoneManager.GetDefaultUri(Android.Media.RingtoneType.Alarm)
                    ?? throw new InvalidOperationException("No Android alarm sound is configured."));
                next.Looping = true;
                next.SetWakeMode(this, WakeLockFlags.Partial);
                next.Prepare();
                next.Start();
                next.Error += (_, args) =>
                {
                    args.Handled = true;
                    Android.Util.Log.Error("NibblesTimer", $"Alarm playback failed: {args.What}/{args.Extra}");
                    player?.Release();
                    player?.Dispose();
                    player = null;
                    notificationState = "";
                    StartForeground(ServiceNotification, TimerAlerts.Notification(ringing.Values.FirstOrDefault(),
                        "Alarm audio failed. Check your alarm sound settings, or open Nibbles to stop this timer."));
                };
                player = next;
            }
            catch (Exception exception)
            {
                next.Release();
                next.Dispose();
                StartForeground(ServiceNotification, TimerAlerts.Notification(timers[0], exception.Message));
                throw;
            }
        }
        var state = string.Join("|", timers.Select(timer => timer.Id).Order());
        if (notificationState == state) return;
        notificationState = state;
        TimerAlerts.Manager.Cancel(TimerAlerts.Number(timers[0].Id));
        StartForeground(ServiceNotification, TimerAlerts.Notification(timers[0]));
        foreach (var timer in timers.Skip(1))
            TimerAlerts.Manager.Notify(TimerAlerts.Number(timer.Id), TimerAlerts.Notification(timer));
    }

    public override IBinder? OnBind(Intent? intent) => null;
    public override void OnDestroy()
    {
        ticker?.Dispose();
        ticker = null;
        player?.Stop();
        player?.Release();
        player?.Dispose();
        player = null;
        foreach (var id in ringing.Keys) TimerAlerts.Manager.Cancel(TimerAlerts.Number(id));
        if (instance == this) instance = null;
        base.OnDestroy();
    }
}
