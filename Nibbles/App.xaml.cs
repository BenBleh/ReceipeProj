using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Nibbles
{
    public partial class App : Application
    {
        private readonly Services.RecipeTimerService timers;
        public App(Services.RecipeTimerService timers)
        {
            InitializeComponent();
            this.timers = timers;
            timers.NotificationOpened += _ => MainThread.BeginInvokeOnMainThread(async () => await Services.TimerUI.OpenPendingAsync());
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell());
            var ticker = window.Dispatcher.CreateTimer();
            ticker.Interval = TimeSpan.FromSeconds(1);
            ticker.Tick += async (_, _) =>
            {
                await timers.RefreshAsync();
                await Services.TimerUI.OpenPendingAsync();
            };
            window.Created += async (_, _) => { ticker.Start(); await timers.RefreshAsync(); };
            window.Activated += async (_, _) =>
            {
                DeviceDisplay.Current.KeepScreenOn = Shell.Current?.CurrentPage is CookingPage || Services.TimerUI.KeepScreenAwake;
                ticker.Start(); await timers.SetForegroundAsync(true);
            };
            window.Resumed += async (_, _) =>
            {
                DeviceDisplay.Current.KeepScreenOn = Shell.Current?.CurrentPage is CookingPage || Services.TimerUI.KeepScreenAwake;
                ticker.Start(); await timers.SetForegroundAsync(true);
            };
            window.Deactivated += async (_, _) =>
            {
                ticker.Stop(); DeviceDisplay.Current.KeepScreenOn = false;
                await timers.SetForegroundAsync(false);
            };
            window.Stopped += async (_, _) =>
            {
                ticker.Stop(); DeviceDisplay.Current.KeepScreenOn = false;
                await timers.SetForegroundAsync(false);
            };
            window.Destroying += (_, _) => ticker.Stop();
            return window;
        }
    }
}