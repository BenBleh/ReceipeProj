using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Nibbles.Services;

namespace Nibbles.AlarmHost;

[SupportedOSPlatform("windows")]
internal static class Program
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(string? sound, nint module, uint flags);

    private static int Main(string[] args)
    {
        if (args.Length != 2) return 1;
        var path = Path.GetFullPath(args[0]);
        var errorPath = path + ".alarm-error";
        using var mutex = new Mutex(true, @"Local\Nibbles.AlarmHost." + args[1], out var owner);
        if (!owner) return 0;
        try
        {
            using var foreground = EventWaitHandle.OpenExisting(@"Local\Nibbles.TimerForeground." + args[1]);
            var store = new RecipeTimerStore(path);
            var wave = Path.Combine(Path.GetDirectoryName(path)!, "timer-alarm.wav");
            File.WriteAllBytes(wave, AlarmSound.CreateWave());
            var playing = false;
            var failures = 0;
            while (true)
            {
                try
                {
                    var timers = store.ReadAsync().GetAwaiter().GetResult();
                    var inForeground = foreground.WaitOne(0) &&
                        File.GetLastWriteTimeUtc(path + ".foreground") > DateTime.UtcNow.AddSeconds(-3);
                    var ringing = timers.Any(timer => timer.ShouldRing(DateTimeOffset.UtcNow, inForeground));
                    if (ringing != playing)
                    {
                        if (!PlaySound(ringing ? wave : null, 0, ringing ? 0x00020009u : 0))
                            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not play the timer alarm.");
                        playing = ringing;
                    }
                    failures = 0;
                    if (File.Exists(errorPath)) File.Delete(errorPath);
                    if (!playing && !timers.Any(timer => timer.AlertsEnabled || inForeground)) return 0;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or Win32Exception)
                {
                    File.WriteAllText(errorPath, "Could not read or play timer alarms. " + exception.Message);
                    if (!playing && ++failures >= 20) return 1;
                }
                Thread.Sleep(250);
            }
        }
        catch (Exception exception)
        {
            File.WriteAllText(errorPath, "The Windows timer alarm helper failed. " + exception.Message);
            return 1;
        }
        finally
        {
            PlaySound(null, 0, 0);
            mutex.ReleaseMutex();
        }
    }
}
