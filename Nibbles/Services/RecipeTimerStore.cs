using System.Text.Json;
using Nibbles.Models;

namespace Nibbles.Services;

public sealed class RecipeTimerStore(string path)
{
    public async Task<List<RecipeTimer>> ReadAsync()
    {
        if (!File.Exists(path)) return [];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var timers = await JsonSerializer.DeserializeAsync<List<RecipeTimer>>(stream)
            ?? throw new InvalidDataException("Saved timers are empty or invalid.");
        if (timers.Select(timer => timer.Id).Distinct().Count() != timers.Count ||
            timers.Any(timer => timer.Id == Guid.Empty || string.IsNullOrWhiteSpace(timer.Action) ||
                !Enum.IsDefined(timer.State) || !double.IsFinite(timer.DurationSeconds) ||
                timer.DurationSeconds <= 0 || timer.DurationSeconds > MethodDurations.MaximumSeconds ||
                !double.IsFinite(timer.PausedSeconds) || timer.PausedSeconds < 0 ||
                timer.PausedSeconds > timer.DurationSeconds))
            throw new InvalidDataException("Saved timer state is invalid. Timers were not replaced.");
        return timers;
    }

    public async Task WriteAsync(IReadOnlyList<RecipeTimer> timers)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        await File.WriteAllBytesAsync(temporary, JsonSerializer.SerializeToUtf8Bytes(timers));
        File.Move(temporary, path, true);
    }
}
