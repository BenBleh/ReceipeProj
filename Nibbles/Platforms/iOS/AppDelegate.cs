using Foundation;

namespace Nibbles
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override bool FinishedLaunching(UIKit.UIApplication application, NSDictionary? launchOptions)
        {
            var result = base.FinishedLaunching(application, launchOptions);
            Nibbles.Services.TimerAlerts.Configure();
            return result;
        }
    }
}
