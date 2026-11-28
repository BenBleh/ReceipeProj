using Microsoft.Maui.Controls.Shapes;
using Nibbles.Models;
using Nibbles.Services;

namespace Nibbles.Components;

public sealed class TimerTray : ContentView
{
    public static readonly BindableProperty ShowWhenEmptyProperty = BindableProperty.Create(
        nameof(ShowWhenEmpty), typeof(bool), typeof(TimerTray), false);
    public bool ShowWhenEmpty { get => (bool)GetValue(ShowWhenEmptyProperty); set => SetValue(ShowWhenEmptyProperty, value); }
    private readonly Label origin = new() { FontFamily = "OpenSansSemibold", FontSize = 13 };
    private readonly Label remaining = new() { FontFamily = "OpenSansSemibold", FontSize = 28, AutomationId = "TrayCountdown" };
    private readonly Label error = new() { FontSize = 13, AutomationId = "TimerTrayError", IsVisible = false };
    private readonly Button primary = new() { MinimumWidthRequest = 48, Padding = 12 };
    private readonly Button all = new() { Text = "Timers", AutomationId = "OpenTimers" };
    private readonly Button restart = new() { Text = "Restart", IsVisible = false };
    private readonly VerticalStackLayout rows;
    private readonly Border card;
    private RecipeTimer? shown;
    private bool busy;
    private RecipeTimerService Service => TimerUI.Service;

    public TimerTray()
    {
        all.Style = (Style)Application.Current!.Resources["SecondaryButton"];
        restart.Style = all.Style;
        ButtonIcon.SetGlyph(all, IconFont.Timer);
        ButtonIcon.SetGlyph(restart, IconFont.RotateCcw);
        error.Style = (Style)Application.Current.Resources["ErrorLabel"];
        var actions = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = 12 };
        actions.Add(remaining); actions.Add(primary, 1); actions.Add(all, 2);
        rows = new VerticalStackLayout { Spacing = 8, Children = { origin, actions, restart, error } };
        card = new Border { Padding = 16, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }, Content = rows };
        Content = card;
        all.Clicked += async (_, _) => await Run(async () =>
        {
            if (Owner() is { } owner) await TimerUI.ShowAsync(owner);
        });
        primary.Clicked += async (_, _) => await Run(async () =>
        {
            if (shown is not null) await Service.UpdateAsync(shown.Id, shown.State switch
            { RecipeTimerState.Running => "pause", RecipeTimerState.Paused => "resume", _ => "done" });
        });
        restart.Clicked += async (_, _) => await Run(async () =>
        {
            if (shown is not null) await Service.UpdateAsync(shown.Id, "restart");
        });
        Loaded += async (_, _) =>
        {
            Service.Changed += Changed;
            await Service.RefreshAsync();
            Changed(this, EventArgs.Empty);
            await TimerUI.OpenPendingAsync();
        };
        Unloaded += (_, _) => Service.Changed -= Changed;
    }

    private Page? Owner()
    {
        Element? element = this;
        while (element is not null && element is not Page) element = element.Parent;
        return element as Page;
    }
    private void Changed(object? sender, EventArgs args)
    {
        shown = Service.Timers.OrderBy(timer => timer.State == RecipeTimerState.Finished ? 0 :
                timer.State == RecipeTimerState.Running ? 1 : 2)
            .ThenBy(timer => timer.DueUtc).FirstOrDefault();
        IsVisible = shown is not null || ShowWhenEmpty || Service.Error.Length > 0;
        origin.IsVisible = shown is not null;
        remaining.IsVisible = shown is not null;
        primary.IsVisible = shown is not null;
        restart.IsVisible = shown?.State == RecipeTimerState.Finished;
        all.Text = Service.Timers.Count > 0 ? $"Timers ({Service.Timers.Count})" : "Timers";
        if (shown is not null)
        {
            var title = shown.RecipeTitle.Length > 0
                ? shown.RecipeTitle + (shown.Step >= 0 ? $" · Step {shown.Step + 1}" : "") : shown.Action;
            origin.Text = shown.State == RecipeTimerState.Finished ? $"Timer finished · {title}" : $"{title} · {shown.Action}";
            remaining.Text = RecipeTimer.Display(shown.Remaining(DateTimeOffset.UtcNow));
            primary.Text = shown.State == RecipeTimerState.Finished ? "Done" : "";
            ButtonIcon.SetGlyph(primary, shown.State switch
            { RecipeTimerState.Running => IconFont.Pause, RecipeTimerState.Paused => IconFont.Play, _ => IconFont.Check });
            SemanticProperties.SetDescription(primary, shown.State switch
            { RecipeTimerState.Running => "Pause timer", RecipeTimerState.Paused => "Resume timer", _ => "Acknowledge timer" });
        }
        card.SetAppThemeColor(BackgroundColorProperty,
            Color.FromArgb(shown?.State == RecipeTimerState.Finished ? "#FFF6AB" : "#E6EEE7"),
            Color.FromArgb(shown?.State == RecipeTimerState.Finished ? "#3D3525" : "#23332D"));
        if (Service.Error.Length > 0) { error.Text = Service.Error; error.IsVisible = true; }
    }
    private async Task Run(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        error.IsVisible = false;
        try { await action(); }
        catch (Exception exception) { error.Text = exception.Message; error.IsVisible = true; System.Diagnostics.Debug.WriteLine(exception); }
        finally { busy = false; }
    }
}
