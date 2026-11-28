using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using Nibbles.Components;
using Nibbles.Models;
using Nibbles.Services;

namespace Nibbles;

public sealed class TimerPage : ContentPage
{
    private readonly RecipeTimerService service;
    private readonly Recipe? recipe;
    private readonly Step? step;
    private readonly MethodDuration? duration;
    private readonly TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly VerticalStackLayout body = new() { Spacing = 16 };
    private readonly Label error = new() { AutomationId = "TimerError", IsVisible = false };
    private readonly Entry label = new() { Placeholder = "Timer label", MaxLength = 100, AutomationId = "TimerLabel" };
    private readonly Entry hours = new() { Text = "0", Keyboard = Keyboard.Numeric, AutomationId = "TimerHours" };
    private readonly Entry minutes = new() { Text = "0", Keyboard = Keyboard.Numeric, AutomationId = "TimerMinutes" };
    private readonly Entry seconds = new() { Text = "0", Keyboard = Keyboard.Numeric, AutomationId = "TimerSeconds" };
    private readonly Dictionary<Guid, Label> countdowns = [];
    private readonly Label heading;
    private bool editing, busy, closing;
    private string listState = "";
    private Guid? focusId;
    public Task Completion => completion.Task;

    public TimerPage(RecipeTimerService service, Recipe? recipe, Step? step, MethodDuration? duration, Guid? timerId)
    {
        this.service = service; this.recipe = recipe; this.step = step; this.duration = duration; focusId = timerId;
        editing = duration is not null;
        heading = new Label { Text = editing ? "Start timer" : "Timers", Style = ResourceStyle("PageHeading") };
        var close = Button("Close", IconFont.CircleX, "QuietButton");
        close.AutomationId = "CloseTimers";
        close.Clicked += async (_, _) => await Close();
        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        header.Add(heading); header.Add(close, 1);
        error.Style = ResourceStyle("ErrorLabel");
        var content = new VerticalStackLayout { Spacing = 20, Padding = 24, Children = { header, error, body } };
        var card = new Border
        {
            StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 24 },
            MaximumWidthRequest = 600, MaximumHeightRequest = 720,
            HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.End,
            Content = new ScrollView { Content = content }
        };
        card.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F7F5F0"), Color.FromArgb("#172320"));
        var layout = new Grid();
        layout.Add(card);
        BackgroundColor = Color.FromArgb("#66172320");
        Content = layout;
        if (editing) ShowEditor();
#if IOS
        Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page.SetModalPresentationStyle(
            this.On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>(),
            Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle.OverFullScreen);
#endif
    }

    private static Style ResourceStyle(string key) => (Style)Application.Current!.Resources[key];
    private static Button Button(string text, string glyph, string? style = null)
    {
        var button = new Button { Text = text };
        if (style is not null) button.Style = ResourceStyle(style);
        ButtonIcon.SetGlyph(button, glyph);
        return button;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        service.Changed += Changed;
        await service.RefreshAsync();
        Changed(this, EventArgs.Empty);
    }

    protected override void OnDisappearing()
    {
        service.Changed -= Changed;
        base.OnDisappearing();
    }

    private void ShowEditor()
    {
        body.Clear();
        countdowns.Clear();
        heading.Text = "Start timer";
        if (recipe is not null) body.Add(new Label
        {
            Text = $"{recipe.Title}" + (step is not null ? $" · Step {step.Num + 1}" : ""),
            Style = ResourceStyle("MutedLabel")
        });
        label.Text = step is not null ? $"Step {step.Num + 1}" : "";
        body.Add(new Label { Text = "Label", FontFamily = "OpenSansSemibold" });
        body.Add(new Border { Style = ResourceStyle("Field"), Content = label });
        if (duration is not null)
        {
            body.Add(new Label { Text = "Recipe says " + duration.Text });
            if (duration.IsRange)
            {
                var choices = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 12 };
                foreach (var (value, column) in new[] { (duration.MinimumSeconds, 0), (duration.MaximumSeconds, 1) })
                {
                    var choice = Button(RecipeTimer.Display(TimeSpan.FromSeconds(value)), IconFont.Timer, "SecondaryButton");
                    choice.Clicked += (_, _) => SetDuration(value);
                    choices.Add(choice, column);
                }
                body.Add(choices);
                SetDuration(0);
            }
            else SetDuration(duration.MinimumSeconds);
        }
        else SetDuration(0);
        var inputs = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 12
        };
        var index = 0;
        foreach (var (name, input) in new[] { ("Hours", hours), ("Minutes", minutes), ("Seconds", seconds) })
        {
            SemanticProperties.SetDescription(input, "Timer " + name.ToLowerInvariant());
            inputs.Add(new VerticalStackLayout
            {
                Spacing = 8, Children = { new Label { Text = name }, new Border { Style = ResourceStyle("Field"), Content = input } }
            }, index++);
        }
        body.Add(inputs);
        var start = Button("Start timer", IconFont.Play);
        start.AutomationId = "StartTimer";
        start.Clicked += async (_, _) => await Act(Start);
        body.Add(start);
        var cancel = Button("Cancel", IconFont.CircleX, "SecondaryButton");
        cancel.Clicked += async (_, _) => await Close();
        body.Add(cancel);
    }

    private void SetDuration(double value)
    {
        var total = (long)value;
        hours.Text = (total / 3600).ToString(CultureInfo.InvariantCulture);
        minutes.Text = (total / 60 % 60).ToString(CultureInfo.InvariantCulture);
        seconds.Text = (total % 60).ToString(CultureInfo.InvariantCulture);
    }

    private async Task Start()
    {
        if (!int.TryParse(hours.Text, out var h) || !int.TryParse(minutes.Text, out var m) ||
            !int.TryParse(seconds.Text, out var s) || h < 0 || m is < 0 or > 59 || s is < 0 or > 59 ||
            (long)h * 3600 + m * 60 + s is < 1 or > (long)MethodDurations.MaximumSeconds)
            throw new ArgumentException("Enter a duration between 1 second and 7 days; minutes and seconds must be 0–59.");
        if (string.IsNullOrWhiteSpace(label.Text)) throw new ArgumentException("Give the timer a label.");
        var limitation = await service.PrepareAlertsAsync();
        var alertsEnabled = limitation is null;
        if (limitation is not null)
        {
            var choice = await AppDialogs.ChooseAsync(this, limitation, ["Open settings", "Start without alerts"]);
            if (choice == "Open settings") { await service.OpenSettingsAsync(); return; }
            if (choice != "Start without alerts") return;
        }
        async Task<RecipeTimer> SaveTimer(bool alerts) => await service.StartAsync(
            recipe?.Id ?? "", recipe?.Title ?? "", step?.Num ?? -1, label.Text,
            duration is not null ? $"{recipe?.Id}:{step?.Num}:{duration.Start}:{duration.Text}" : "",
            (long)h * 3600 + m * 60 + s, alerts);
        RecipeTimer timer;
        try { timer = await SaveTimer(alertsEnabled); }
        catch (TimerAlertException exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            var choice = await AppDialogs.ChooseAsync(this, exception.Message, ["Open settings", "Start without alerts"]);
            if (choice == "Open settings") { await service.OpenSettingsAsync(); return; }
            if (choice != "Start without alerts") return;
            timer = await SaveTimer(false);
        }
        focusId = timer.Id;
        editing = false;
        listState = "";
        Changed(this, EventArgs.Empty);
    }

    private void Changed(object? sender, EventArgs args)
    {
        if (!string.IsNullOrEmpty(service.Error)) ShowError(service.Error);
        if (editing) return;
        var state = string.Join("|", service.Timers.Select(timer => $"{timer.Id}:{timer.State}"));
        if (state != listState || body.Count == 0) { listState = state; ShowList(); }
        foreach (var timer in service.Timers)
            if (countdowns.TryGetValue(timer.Id, out var countdown))
                countdown.Text = RecipeTimer.Display(timer.Remaining(DateTimeOffset.UtcNow));
    }

    private void ShowList()
    {
        body.Clear(); countdowns.Clear(); heading.Text = "Timers";
        if (service.Timers.Count == 0) body.Add(new Label { Text = "No timers", Style = ResourceStyle("MutedLabel") });
        foreach (var timer in service.Timers.OrderBy(timer => timer.Id == focusId ? 0 : 1)
            .ThenBy(timer => timer.State).ThenBy(timer => timer.DueUtc))
        {
            var rows = new VerticalStackLayout { Spacing = 12, Padding = 16 };
            if (timer.RecipeId.Length > 0)
            {
                var origin = Button(timer.RecipeTitle + (timer.Step >= 0 ? $" · Step {timer.Step + 1}" : ""),
                    IconFont.ArrowUpRight, "QuietButton");
                origin.AutomationId = "TimerOrigin";
                origin.Clicked += async (_, _) => await Act(async () =>
                {
                    await Close();
                    var current = Shell.Current.CurrentPage;
                    if (current is CookingPage cooking && cooking.RecipeId == timer.RecipeId)
                        await cooking.RevealTimerStep(timer.Step);
                    else await Shell.Current.GoToAsync($"{nameof(CookingPage)}?recipeId={Uri.EscapeDataString(timer.RecipeId)}&resume=true&timerStep={timer.Step}");
                });
                rows.Add(origin);
            }
            else rows.Add(new Label { Text = "Nibbles timer", FontFamily = "OpenSansSemibold" });
            rows.Add(new Label
            {
                Text = $"{timer.Action} · {RecipeTimer.Display(TimeSpan.FromSeconds(timer.DurationSeconds))}" +
                    (timer.AlertsEnabled ? "" : " · Alerts off"), Style = ResourceStyle("MutedLabel"), FontSize = 13
            });
            var countdown = new Label { FontSize = 32, FontFamily = "OpenSansSemibold", AutomationId = "TimerCountdown" };
            countdowns.Add(timer.Id, countdown); rows.Add(countdown);
            rows.Add(new Label { Text = timer.State == RecipeTimerState.Finished ? "Timer finished" : timer.State.ToString() });
            var actions = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 12 };
            var primaryAction = timer.State switch { RecipeTimerState.Running => "pause", RecipeTimerState.Paused => "resume", _ => "done" };
            var primary = Button(timer.State switch { RecipeTimerState.Running => "Pause", RecipeTimerState.Paused => "Resume", _ => "Done" },
                timer.State switch { RecipeTimerState.Running => IconFont.Pause, RecipeTimerState.Paused => IconFont.Play, _ => IconFont.Check });
            primary.AutomationId = "Timer" + primaryAction;
            primary.Clicked += async (_, _) => await Act(() => service.UpdateAsync(timer.Id, primaryAction));
            var secondary = Button(timer.State == RecipeTimerState.Finished ? "Restart" : "Stop",
                timer.State == RecipeTimerState.Finished ? IconFont.RotateCcw : IconFont.Square,
                timer.State == RecipeTimerState.Finished ? "SecondaryButton" : "DangerButton");
            secondary.AutomationId = timer.State == RecipeTimerState.Finished ? "Timerrestart" : "Timerstop";
            secondary.Clicked += async (_, _) => await Act(async () =>
            {
                if (timer.State == RecipeTimerState.Finished) await service.UpdateAsync(timer.Id, "restart");
                else if (await AppDialogs.ConfirmAsync(this, "Stop timer?", $"{timer.Action} will be cancelled.", "Stop timer", destructive: true))
                    await service.UpdateAsync(timer.Id, "stop");
            });
            actions.Add(primary); actions.Add(secondary, 1); rows.Add(actions);
            var card = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }, Content = rows };
            card.SetAppThemeColor(BackgroundColorProperty, Colors.White, Color.FromArgb("#23332D"));
            body.Add(card);
        }
        var add = Button("Add timer", IconFont.Plus, "SecondaryButton");
        add.AutomationId = "AddTimer";
        add.Clicked += (_, _) => { editing = true; ShowEditor(); };
        body.Add(add);
    }

    private async Task Act(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        error.IsVisible = false;
        try { await action(); }
        catch (Exception exception)
        {
            ShowError(string.IsNullOrWhiteSpace(exception.Message)
                ? $"Could not update the timer ({exception.HResult:X8})." : exception.Message);
            System.Diagnostics.Debug.WriteLine(exception);
        }
        finally { busy = false; }
    }

    private void ShowError(string message)
    {
        error.Text = message;
        SemanticProperties.SetDescription(error, message);
        error.IsVisible = true;
    }
    private async Task Close()
    {
        if (closing) return;
        closing = true;
        await Navigation.PopModalAsync(false);
        completion.TrySetResult();
    }
    protected override bool OnBackButtonPressed() { _ = Close(); return true; }
}
