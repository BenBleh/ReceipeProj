namespace Nibbles.Models;

public enum RecipeTimerState { Running, Paused, Finished }

public sealed record RecipeTimer
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string RecipeId { get; init; } = "";
    public string RecipeTitle { get; init; } = "";
    public int Step { get; init; }
    public string Action { get; init; } = "";
    public string SourceKey { get; init; } = "";
    public double DurationSeconds { get; init; }
    public double PausedSeconds { get; init; }
    public DateTimeOffset DueUtc { get; init; }
    public RecipeTimerState State { get; init; } = RecipeTimerState.Running;
    public bool AlertsEnabled { get; init; }

    public bool ShouldRing(DateTimeOffset now, bool foreground) =>
        (State == RecipeTimerState.Finished || State == RecipeTimerState.Running && DueUtc <= now) &&
        (AlertsEnabled || foreground);

    public TimeSpan Remaining(DateTimeOffset now) => TimeSpan.FromSeconds(State switch
    {
        RecipeTimerState.Running => Math.Clamp((DueUtc - now).TotalSeconds, 0, DurationSeconds),
        RecipeTimerState.Paused => PausedSeconds,
        _ => 0
    });

    public RecipeTimer Reconcile(DateTimeOffset now) => State == RecipeTimerState.Running && DueUtc <= now
        ? this with { State = RecipeTimerState.Finished, PausedSeconds = 0 } : this;

    public RecipeTimer Pause(DateTimeOffset now)
    {
        var timer = Reconcile(now);
        return timer.State == RecipeTimerState.Running
            ? timer with { State = RecipeTimerState.Paused, PausedSeconds = timer.Remaining(now).TotalSeconds }
            : timer;
    }

    public RecipeTimer Resume(DateTimeOffset now) => State == RecipeTimerState.Paused
        ? this with { State = RecipeTimerState.Running, DueUtc = now.AddSeconds(PausedSeconds) }
        : throw new InvalidOperationException("Only a paused timer can resume.");

    public RecipeTimer Restart(DateTimeOffset now) =>
        this with { State = RecipeTimerState.Running, DueUtc = now.AddSeconds(DurationSeconds), PausedSeconds = 0 };

    public static string Display(TimeSpan remaining)
    {
        var seconds = (long)Math.Ceiling(remaining.TotalSeconds);
        return seconds >= 3600 ? $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
