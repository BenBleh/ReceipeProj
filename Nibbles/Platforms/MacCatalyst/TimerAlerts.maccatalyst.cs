using Nibbles.Models;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    public partial Task<string?> PrepareAsync() => Task.FromResult<string?>(
        "Background timer alerts are not available in this Mac build. Keep Nibbles open to see completed timers.");
    public partial Task ScheduleAsync(RecipeTimer timer) => throw new PlatformNotSupportedException("Mac background timer alerts are not configured.");
    public partial void Cancel(RecipeTimer timer) { }
    public partial void PlayForegroundSound() => new AudioToolbox.SystemSound(1005).PlayAlertSound();
    public partial Task OpenSettingsAsync() { AppInfo.ShowSettingsUI(); return Task.CompletedTask; }
}
