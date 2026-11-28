using Nibbles.Models;
using Nibbles.Services;

namespace RecipeAPI.Tests;

public sealed class RecipeTimerTests
{
    [Theory]
    [InlineData("Fry for 5 minutes on each side.", 300, 300)]
    [InlineData("Simmer 10–15 minutes.", 600, 900)]
    [InlineData("Bake for 1 hour and 30 minutes.", 5400, 5400)]
    [InlineData("Rest for half an hour.", 1800, 1800)]
    [InlineData("Whisk for thirty seconds.", 30, 30)]
    [InlineData("Cook 1.5 hrs.", 5400, 5400)]
    public void ExplicitDurationsAreDetectedWithoutChangingText(string text, double min, double max)
    {
        var duration = Assert.Single(MethodDurations.Find(text));
        Assert.Equal(min, duration.MinimumSeconds);
        Assert.Equal(max, duration.MaximumSeconds);
        Assert.Equal(duration.Text, text.Substring(duration.Start, duration.Length));
    }

    [Fact]
    public void DistinctDurationsAndVagueOrInvalidTextRemainDistinct()
    {
        var durations = MethodDurations.Find("Simmer 10-15 min, then rest 2 minutes. Heat to 180 degrees.");
        Assert.Equal(2, durations.Count);
        Assert.Empty(MethodDurations.Find("Cook until golden, 180 degrees, 0 seconds, 10-5 minutes, 99 days."));
    }

    [Fact]
    public void PauseResumeAndRestartUseDeadlineNotTickCount()
    {
        var now = DateTimeOffset.Parse("2026-11-29T00:00:00Z");
        var timer = new RecipeTimer { DurationSeconds = 300, DueUtc = now.AddSeconds(300) };
        var paused = timer.Pause(now.AddSeconds(60));
        Assert.Equal(RecipeTimerState.Paused, paused.State);
        Assert.Equal(TimeSpan.FromSeconds(240), paused.Remaining(now.AddHours(1)));
        var resumed = paused.Resume(now.AddHours(1));
        Assert.Equal(TimeSpan.FromSeconds(240), resumed.Remaining(now.AddHours(1)));
        Assert.Equal(RecipeTimerState.Finished, resumed.Reconcile(now.AddHours(2)).State);
        Assert.Equal(TimeSpan.FromSeconds(300), resumed.Restart(now.AddHours(2)).Remaining(now.AddHours(2)));
        Assert.Equal(RecipeTimerState.Finished, timer.Pause(now.AddSeconds(301)).State);
        Assert.Equal(TimeSpan.FromSeconds(300), timer.Pause(now.AddMinutes(-5)).Remaining(now));
    }

    [Fact]
    public async Task TimersRoundTripIndependentlyAndCorruptStateIsNotSilentlyReset()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var path = Path.Combine(directory, "timers.json");
        try
        {
            var store = new RecipeTimerStore(path);
            var first = new RecipeTimer { Action = "Chicken", DurationSeconds = 300, DueUtc = DateTimeOffset.UtcNow.AddMinutes(5) };
            var second = new RecipeTimer { Action = "Simmer", DurationSeconds = 600, PausedSeconds = 500, State = RecipeTimerState.Paused };
            await store.WriteAsync([first, second]);
            Assert.Equal(new[] { first, second }, await store.ReadAsync());
            await File.WriteAllTextAsync(path, "not json");
            await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => store.ReadAsync());
            Assert.Equal("not json", await File.ReadAllTextAsync(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }
}
