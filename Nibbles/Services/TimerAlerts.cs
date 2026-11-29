using Nibbles.Models;

namespace Nibbles.Services;

public sealed class TimerAlertException(Exception inner) : Exception(
    "Could not schedule the background timer alert. " +
    (string.IsNullOrWhiteSpace(inner.Message) ? $"Platform error {inner.HResult:X8}." : inner.Message), inner);

public partial class TimerAlerts
{
    public partial Task<string?> PrepareAsync();
    public partial Task ScheduleAsync(RecipeTimer timer);
    public partial void Cancel(RecipeTimer timer);
    public partial Task SynchronizeAsync(IReadOnlyList<RecipeTimer> timers, bool foreground);
    public partial Task OpenSettingsAsync();
    public static string? BackgroundLimitation =>
#if IOS
        "This iOS build rings continuously while Nibbles is open. In the background, iOS delivers a single notification chime, not a repeating alarm.";
#else
        null;
#endif
}
