#if IOS || MACCATALYST
using AVFoundation;
using Foundation;
using Nibbles.Models;

namespace Nibbles.Services;

public partial class TimerAlerts
{
    private static AVAudioPlayer? player;
    public partial Task SynchronizeAsync(IReadOnlyList<RecipeTimer> timers, bool foreground)
    {
        var ringing = foreground && timers.Any(timer => timer.ShouldRing(DateTimeOffset.UtcNow, true));
        if (ringing && player is null)
        {
            player = AVAudioPlayer.FromData(NSData.FromArray(AlarmSound.CreateWave()), out var error)
                ?? throw new InvalidOperationException(error?.LocalizedDescription ?? "Could not create the timer alarm sound.");
            player.NumberOfLoops = -1;
            if (!player.Play())
            {
                player.Dispose();
                player = null;
                throw new InvalidOperationException("Could not play the timer alarm. Check your sound settings.");
            }
        }
        else if (!ringing && player is not null)
        {
            player.Stop();
            player.Dispose();
            player = null;
        }
        return Task.CompletedTask;
    }
}
#endif
