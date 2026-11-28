using Nibbles.Models;

namespace Nibbles.Services;

public static class TimerUI
{
    public static RecipeTimerService Service => IPlatformApplication.Current!.Services.GetRequiredService<RecipeTimerService>();
    public static bool IsOpen { get; private set; }
    public static bool KeepScreenAwake { get; private set; }

    public static async Task ShowAsync(Page owner, Recipe? recipe = null, Step? step = null,
        MethodDuration? duration = null, Guid? timerId = null)
    {
        if (IsOpen || AppDialogs.IsOpen) return;
        IsOpen = true;
        KeepScreenAwake = owner is CookingPage;
        try
        {
            var sheet = new TimerPage(Service, recipe, step, duration, timerId);
            await owner.Navigation.PushModalAsync(sheet, false);
            await sheet.Completion;
        }
        finally { IsOpen = false; KeepScreenAwake = false; }
    }

    public static async Task OpenPendingAsync()
    {
        if (IsOpen || AppDialogs.IsOpen || Shell.Current?.CurrentPage is not { } owner ||
            owner.Navigation.ModalStack.Count > 0) return;
        if (Service.TakeNotification() is { } id) await ShowAsync(owner, timerId: id);
    }
}
