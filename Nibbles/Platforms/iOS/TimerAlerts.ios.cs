using Foundation;
using Nibbles.Models;
using UserNotifications;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    private static readonly TimerNotificationDelegate notificationDelegate = new();
    internal static void Configure()
    {
        UNUserNotificationCenter.Current.Delegate = notificationDelegate;
        UNUserNotificationCenter.Current.SetNotificationCategories(new NSSet<UNNotificationCategory>(
            UNNotificationCategory.FromIdentifier("recipe-timer",
                [UNNotificationAction.FromIdentifier("stop", "Stop alarm", UNNotificationActionOptions.None)],
                [], UNNotificationCategoryOptions.None)));
    }
    public partial async Task<string?> PrepareAsync()
    {
        Configure();
        var result = await UNUserNotificationCenter.Current.RequestAuthorizationAsync(
            UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound);
        if (result.Item2 is not null) throw new InvalidOperationException(result.Item2.LocalizedDescription);
        return result.Item1 ? null : "Enable Nibbles notifications in Settings for background timer alerts.";
    }

    public partial async Task ScheduleAsync(RecipeTimer timer)
    {
        var settings = await UNUserNotificationCenter.Current.GetNotificationSettingsAsync();
        if (settings.AuthorizationStatus != UNAuthorizationStatus.Authorized)
            throw new InvalidOperationException("Enable timer notifications in Settings or start without alerts.");
        var pending = await UNUserNotificationCenter.Current.GetPendingNotificationRequestsAsync();
        if (pending.Length >= 64 && pending.All(request => request.Identifier != timer.Id.ToString()))
            throw new InvalidOperationException("iOS allows 64 pending timer alerts. Stop an existing timer before adding another.");
        var content = new UNMutableNotificationContent
        {
            Title = "Timer finished",
            Subtitle = timer.RecipeTitle.Length > 0
                ? timer.RecipeTitle + (timer.Step >= 0 ? $" · Step {timer.Step + 1}" : "") : "Nibbles timer",
            Body = timer.Action,
            Sound = UNNotificationSound.Default,
            CategoryIdentifier = "recipe-timer",
            UserInfo = NSDictionary.FromObjectAndKey(new NSString(timer.Id.ToString()), new NSString("timer"))
        };
        var request = UNNotificationRequest.FromIdentifier(timer.Id.ToString(), content,
            UNTimeIntervalNotificationTrigger.CreateTrigger(Math.Max(1, (timer.DueUtc - DateTimeOffset.UtcNow).TotalSeconds), false));
        await UNUserNotificationCenter.Current.AddNotificationRequestAsync(request);
    }

    public partial void Cancel(RecipeTimer timer)
    {
        UNUserNotificationCenter.Current.RemovePendingNotificationRequests([timer.Id.ToString()]);
        UNUserNotificationCenter.Current.RemoveDeliveredNotifications([timer.Id.ToString()]);
    }
    public partial async Task OpenSettingsAsync()
    {
        if (!await UIKit.UIApplication.SharedApplication.OpenUrlAsync(
            new NSUrl(UIKit.UIApplication.OpenSettingsUrlString), new UIKit.UIApplicationOpenUrlOptions()))
            throw new InvalidOperationException("Could not open notification settings.");
    }

    private sealed class TimerNotificationDelegate : UNUserNotificationCenterDelegate
    {
        public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification,
            Action<UNNotificationPresentationOptions> completionHandler) =>
            completionHandler(UNNotificationPresentationOptions.Banner);

        public override async void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response,
            Action completionHandler)
        {
            try
            {
                if (Guid.TryParse(response.Notification.Request.Content.UserInfo["timer"]?.ToString(), out var id))
                {
                    if (response.ActionIdentifier == "stop") await RecipeTimerService.StopNotificationAsync(id);
                    else RecipeTimerService.OpenNotification(id);
                }
            }
            catch (Exception exception) { System.Diagnostics.Trace.TraceError("Could not stop the timer alarm: {0}", exception); }
            finally { completionHandler(); }
        }
    }
}
