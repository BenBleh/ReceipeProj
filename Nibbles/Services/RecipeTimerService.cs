using Nibbles.Models;

namespace Nibbles.Services;

public sealed class RecipeTimerService
{
    private readonly RecipeTimerStore store = new(Path.Combine(FileSystem.AppDataDirectory, "recipe-timers.json"));
    private readonly TimerAlerts alerts = new();
    private readonly SemaphoreSlim gate = new(1, 1);
    private List<RecipeTimer> timers = [];
    private bool loaded;
    private bool foreground;
    public IReadOnlyList<RecipeTimer> Timers => timers;
    public string Error { get; private set; } = "";
    public event EventHandler? Changed;
    public event Action<Guid>? NotificationOpened;
    private Guid? pendingNotification;
    private static RecipeTimerService? current;
    private static Guid? startupNotification;

    public RecipeTimerService()
    {
        current = this;
        pendingNotification = startupNotification;
        startupNotification = null;
    }

    public static void OpenNotification(Guid id)
    {
        if (current is not { } service) { startupNotification = id; return; }
        MainThread.BeginInvokeOnMainThread(() =>
        {
            service.pendingNotification = id;
            service.NotificationOpened?.Invoke(id);
        });
    }

    public static Task StopNotificationAsync(Guid id) => TimerUI.Service.UpdateAsync(id, "stop");

    public async Task SetForegroundAsync(bool value)
    {
        foreground = value;
        await RefreshAsync();
    }

    public Guid? TakeNotification()
    {
        var id = pendingNotification;
        pendingNotification = null;
        return id;
    }

    public async Task RefreshAsync()
    {
        if (!await gate.WaitAsync(0)) return;
        try
        {
            if (!loaded)
            {
                timers = await store.ReadAsync();
                loaded = true;
            }
            var now = DateTimeOffset.UtcNow;
            var next = timers.Select(timer => timer.Reconcile(now)).ToList();
            var finished = next.Where(timer => timer.State == RecipeTimerState.Finished &&
                timers.Any(old => old.Id == timer.Id && old.State == RecipeTimerState.Running)).ToList();
            if (finished.Count > 0)
            {
                await store.WriteAsync(next);
                timers = next;
            }
            await alerts.SynchronizeAsync(timers, foreground);
            Error = "";
        }
        catch (Exception exception)
        {
            Error = $"Could not restore or update timers. {exception.Message}";
            System.Diagnostics.Debug.WriteLine(exception);
        }
        finally
        {
            gate.Release();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public Task<string?> PrepareAlertsAsync() => alerts.PrepareAsync();
    public Task OpenSettingsAsync() => alerts.OpenSettingsAsync();

    public async Task<RecipeTimer> StartAsync(string recipeId, string recipeTitle, int step, string action,
        string sourceKey, double seconds, bool backgroundAlerts)
    {
        if (!double.IsFinite(seconds) || seconds < 1 || seconds > MethodDurations.MaximumSeconds)
            throw new ArgumentException("Choose a duration between 1 second and 7 days.");
        if (string.IsNullOrWhiteSpace(action)) throw new ArgumentException("Give the timer a label.");
        await gate.WaitAsync();
        try
        {
            if (!loaded) { timers = await store.ReadAsync(); loaded = true; }
            if (sourceKey.Length > 0 && timers.FirstOrDefault(timer => timer.SourceKey == sourceKey) is { } existing)
                return existing;
            var timer = new RecipeTimer
            {
                RecipeId = recipeId,
                RecipeTitle = recipeTitle,
                Step = step,
                Action = action.Trim(),
                SourceKey = sourceKey,
                DurationSeconds = seconds,
                DueUtc = DateTimeOffset.UtcNow.AddSeconds(seconds),
                AlertsEnabled = backgroundAlerts
            };
            await SaveChangeAsync(timer, [.. timers, timer]);
            await alerts.SynchronizeAsync(timers, foreground);
            return timer;
        }
        finally { gate.Release(); Changed?.Invoke(this, EventArgs.Empty); }
    }

    public async Task UpdateAsync(Guid id, string action)
    {
        await gate.WaitAsync();
        try
        {
            if (!loaded) { timers = await store.ReadAsync(); loaded = true; }
            var saved = timers.SingleOrDefault(timer => timer.Id == id);
            if (saved is null && action is "stop" or "done") return;
            var old = (saved ?? throw new InvalidOperationException("This timer no longer exists.")).Reconcile(DateTimeOffset.UtcNow);
            RecipeTimer? next = action switch
            {
                "pause" => old.Pause(DateTimeOffset.UtcNow),
                "resume" => old.Resume(DateTimeOffset.UtcNow),
                "restart" => old.Restart(DateTimeOffset.UtcNow),
                "stop" or "done" => null,
                _ => throw new ArgumentException("Unknown timer action.")
            };
            var updated = timers.Where(timer => timer.Id != id).ToList();
            if (next is not null) updated.Add(next);
            if (next is { State: RecipeTimerState.Running }) await SaveChangeAsync(next, updated);
            else
            {
                if (old.AlertsEnabled) alerts.Cancel(old);
                try
                {
                    await store.WriteAsync(updated);
                    timers = updated;
                }
                catch (Exception persistenceError)
                {
                    await RestoreAlertAsync(old, persistenceError);
                    throw;
                }
            }
            await alerts.SynchronizeAsync(timers, foreground);
            Error = "";
        }
        finally { gate.Release(); Changed?.Invoke(this, EventArgs.Empty); }
    }

    private async Task SaveChangeAsync(RecipeTimer timer, List<RecipeTimer> updated)
    {
        if (timer.AlertsEnabled)
        {
            try { await alerts.ScheduleAsync(timer); }
            catch (Exception exception) { throw new TimerAlertException(exception); }
        }
        try
        {
            await store.WriteAsync(updated);
            timers = updated;
        }
        catch (Exception persistenceError)
        {
            if (timer.AlertsEnabled) alerts.Cancel(timer);
            if (timers.FirstOrDefault(previous => previous.Id == timer.Id) is { } previous)
                await RestoreAlertAsync(previous, persistenceError);
            throw;
        }
    }

    private async Task RestoreAlertAsync(RecipeTimer previous, Exception persistenceError)
    {
        try
        {
            if (previous.AlertsEnabled && previous.State == RecipeTimerState.Running &&
                previous.DueUtc > DateTimeOffset.UtcNow) await alerts.ScheduleAsync(previous);
            await alerts.SynchronizeAsync(timers, foreground);
        }
        catch (Exception alertError)
        {
            throw new AggregateException("Timer changes could not be saved and the original background alert could not be restored.",
                persistenceError, alertError);
        }
    }
}
