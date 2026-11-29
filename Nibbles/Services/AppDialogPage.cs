using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.Shapes;
using Nibbles.Components;

namespace Nibbles.Services;

public abstract class AppDialogPage : ContentPage
{
    private readonly TaskCompletionSource<string?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Grid layout;
    private readonly ScrollView scroll;
    private readonly Border card;
    private readonly bool sheet;
    private readonly Label closeError = new() { IsVisible = false };
    protected readonly VerticalStackLayout body = new() { Spacing = 16 };
    protected readonly VerticalStackLayout buttons = new() { Spacing = 12 };
    protected readonly Label heading;
    private bool closing;
#if WINDOWS
    private Microsoft.UI.Xaml.FrameworkElement? nativeLayout;
#endif
    public Task<string?> Completion => completion.Task;
    protected virtual bool CanDismiss => true;

    protected AppDialogPage(string title, bool sheet)
    {
        this.sheet = sheet;
        if (sheet) body.Spacing = 12;
        Title = title;
        SafeAreaEdges = SafeAreaEdges.All;
        BackgroundColor = Color.FromArgb("#70000000");
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);
        Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page.SetModalPresentationStyle(On<iOS>(),
            Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle.OverFullScreen);
        heading = new Label { Text = title, Style = Resource<Style>("PageHeading"), FontSize = 25 };
        if (sheet) heading.Margin = new Thickness(0, 0, 0, 12);
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level1);
        closeError.Style = Resource<Style>("ErrorLabel");
        scroll = new ScrollView { Content = body };
        var content = new Grid
        {
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)],
            RowSpacing = sheet ? 12 : 24
        };
        content.Add(heading);
        content.Add(scroll, 0, 1);
        content.Add(buttons, 0, 2);
        card = new Border
        {
            Padding = 24,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            Content = content,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            AutomationId = "DialogCard"
        };
        card.SetAppThemeColor(BackgroundColorProperty, Resource<Color>("Surface"), Resource<Color>("DarkSurface"));
        layout = new Grid { SafeAreaEdges = SafeAreaEdges.All };
        if (sheet)
        {
            var backdrop = new BoxView { Color = Colors.Transparent, AutomationId = "DialogBackdrop" };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, args) =>
            {
                if (args.GetPosition(layout) is { } point && !card.Bounds.Contains(point) && CanDismiss)
                    await Close();
            };
            backdrop.GestureRecognizers.Add(tap);
            layout.Add(backdrop);
        }
        layout.Add(card);
        Content = layout;
        layout.SizeChanged += (_, _) => UpdateSize();
        Loaded += (_, _) =>
        {
            UpdateSize();
#if WINDOWS
            nativeLayout = layout.Handler?.PlatformView as Microsoft.UI.Xaml.FrameworkElement;
            if (nativeLayout is not null)
            {
                nativeLayout.TabFocusNavigation = Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Cycle;
                nativeLayout.PreviewKeyDown += KeyDown;
            }
#endif
            Dispatcher.Dispatch(() =>
            {
                FocusContent();
                SemanticScreenReader.Default.Announce(heading.Text);
            });
        };
    }

    protected virtual void FocusContent() { }
    protected static T Resource<T>(string key) => (T)Application.Current!.Resources[key];

    protected override void OnAppearing()
    {
        base.OnAppearing();
#if WINDOWS
        if (nativeLayout is not null)
        {
            nativeLayout.PreviewKeyDown -= KeyDown;
            nativeLayout.PreviewKeyDown += KeyDown;
        }
#endif
    }

    protected void UpdateSize()
    {
        if (layout.Width <= 0 || layout.Height <= 0) return;
        var phone = DeviceInfo.Idiom == DeviceIdiom.Phone;
        card.Margin = sheet && phone ? new Thickness(12, 24) : new Thickness(24);
        card.WidthRequest = Math.Min(500, Math.Max(1, layout.Width - card.Margin.HorizontalThickness));
        card.VerticalOptions = sheet && phone ? LayoutOptions.End : LayoutOptions.Center;
        var width = Math.Max(1, card.WidthRequest - card.Padding.HorizontalThickness);
        var fixedHeight = heading.Measure(width, double.PositiveInfinity).Height +
            buttons.Measure(width, double.PositiveInfinity).Height + (sheet ? 84 : 96);
        scroll.MaximumHeightRequest = Math.Max(48, layout.Height - card.Margin.VerticalThickness - fixedHeight);
    }

    protected async Task Close(string? result = null)
    {
        if (closing) return;
        closing = true;
        try
        {
            await Navigation.PopModalAsync(false);
            completion.TrySetResult(result);
        }
        catch (Exception exception)
        {
            closing = false;
            System.Diagnostics.Debug.WriteLine(exception);
            closeError.Text = $"Could not close this dialog. {exception.Message}";
            SemanticProperties.SetDescription(closeError, closeError.Text);
            closeError.IsVisible = true;
            if (!body.Children.Contains(closeError)) body.Add(closeError);
            UpdateSize();
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (CanDismiss) _ = Close();
        return true;
    }

    protected override void OnDisappearing()
    {
#if WINDOWS
        if (nativeLayout is not null) nativeLayout.PreviewKeyDown -= KeyDown;
#endif
        base.OnDisappearing();
        // A nested confirmation can cover this sheet without dismissing it.
        if (!closing && !Navigation.ModalStack.Contains(this)) completion.TrySetResult(null);
    }

#if WINDOWS
    private async void KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs args)
    {
        if (args.Key != Windows.System.VirtualKey.Escape) return;
        args.Handled = true;
        if (CanDismiss) await Close();
    }
#endif
}
