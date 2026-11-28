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
    public partial void PlayForegroundSound();
    public partial Task OpenSettingsAsync();
}
