using Microsoft.Maui;
using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Nibbles.WinUI
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : MauiWinUIApplication
    {
        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();
            Microsoft.Windows.AppLifecycle.AppInstance.FindOrRegisterForKey("Nibbles").Activated += (_, args) => OpenTimer(args);
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        protected override async void OnLaunched(LaunchActivatedEventArgs args)
        {
            var instance = Microsoft.Windows.AppLifecycle.AppInstance.FindOrRegisterForKey("Nibbles");
            var activation = Microsoft.Windows.AppLifecycle.AppInstance.GetCurrent().GetActivatedEventArgs();
            if (!instance.IsCurrent)
            {
                await instance.RedirectActivationToAsync(activation);
                Environment.Exit(0);
                return;
            }
            base.OnLaunched(args);
            OpenTimer(activation);
        }

        private static void OpenTimer(Microsoft.Windows.AppLifecycle.AppActivationArguments args)
        {
            var uri = args.Data is Windows.ApplicationModel.Activation.IProtocolActivatedEventArgs protocol
                ? protocol.Uri.ToString() :
                args.Data is Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs launch
                    ? launch.Arguments.Trim('"') : Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();
            var match = System.Text.RegularExpressions.Regex.Match(uri ?? "",
                @"nibbles://timer/(?<id>[0-9a-fA-F-]{36})(?![0-9a-fA-F-])");
            if (match.Success && Guid.TryParse(match.Groups["id"].Value, out var id))
            {
                if ((uri ?? "").Contains($"nibbles://timer/{id}/stop", StringComparison.OrdinalIgnoreCase))
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        try { await Nibbles.Services.RecipeTimerService.StopNotificationAsync(id); }
                        catch (Exception exception)
                        {
                            System.Diagnostics.Trace.TraceError("Could not stop timer alarm: {0}", exception);
                            if (Microsoft.Maui.Controls.Shell.Current?.CurrentPage is { } page)
                                await Nibbles.Services.AppDialogs.AlertAsync(page, "Could not stop alarm", exception.Message);
                        }
                    });
                else Nibbles.Services.RecipeTimerService.OpenNotification(id);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView
                        is Microsoft.UI.Xaml.Window window) window.Activate();
                });
            }
        }
    }

}
