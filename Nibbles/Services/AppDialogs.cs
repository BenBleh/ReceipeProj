using Microsoft.Maui.Controls.Shapes;
using Nibbles.Models;
using Nibbles.Components;

namespace Nibbles.Services;

public static class AppDialogs
{
    public static bool IsOpen { get; private set; }

    public static async Task<bool> ConfirmAsync(Page owner, string title, string message,
        string accept, string cancel = "Cancel", bool destructive = false) =>
        await ShowAsync(owner, new DialogPage(title, message, accept, cancel, destructive)) is not null;

    public static async Task AlertAsync(Page owner, string title, string message, string accept = "OK") =>
        await ShowAsync(owner, new DialogPage(title, message, accept, null, false));

    public static Task<string?> PromptAsync(Page owner, string title, string message,
        string accept = "OK", string initialValue = "", int maxLength = 100, string cancel = "Cancel",
        Func<string, string?>? validate = null) =>
        ShowAsync(owner, new DialogPage(title, message, accept, cancel, false, initialValue, maxLength, validate));

    public static Task<string?> ChooseAsync(Page owner, string title, IEnumerable<string> actions,
        params string[] destructiveActions) =>
        ShowAsync(owner, new DialogPage(title, actions, destructiveActions));

    public static async Task<bool> IngredientAsync(Page owner, IngredientReference reference, Recipe recipe, decimal multiplier) =>
        await ShowAsync(owner, new DialogPage(reference, recipe, multiplier)) is not null;

    public sealed record IngredientDestination(string? Id, bool IsNew);

    public static async Task<IngredientDestination?> ChooseIngredientGroupAsync(Page owner, Recipe recipe,
        IReadOnlyCollection<Ingredient> ingredients)
    {
        var result = await ShowAsync(owner, new DialogPage(recipe, ingredients));
        return result switch
        {
            null => null,
            "new" => new(null, true),
            "ungrouped" => new(null, false),
            _ when result.StartsWith("group:", StringComparison.Ordinal) => new(result["group:".Length..], false),
            _ => throw new InvalidOperationException("The selected ingredient destination is invalid.")
        };
    }

    private static async Task<string?> ShowAsync(Page owner, DialogPage dialog)
    {
        if (IsOpen)
            throw new InvalidOperationException("An app dialog is already open.");
        try
        {
            IsOpen = true;
            await ShowPageAsync(owner, dialog);
            return await dialog.Completion;
        }
        finally { IsOpen = false; }
    }

    internal static async Task ShowPageAsync(Page owner, AppDialogPage dialog)
    {
#if WINDOWS
        var focused = owner.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement { XamlRoot: { } root }
            ? Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root) as Microsoft.UI.Xaml.UIElement : null;
#else
        var focusedView = owner.GetVisualTreeDescendants().OfType<VisualElement>().FirstOrDefault(view => view.IsFocused);
#endif
#if ANDROID
        var window = Platform.CurrentActivity?.Window;
        var inputMode = window?.Attributes?.SoftInputMode;
#endif
        try
        {
#if ANDROID
            // Modal pages otherwise retain Android's pan mode, which can hide the actions.
            window?.SetSoftInputMode(Android.Views.SoftInput.AdjustResize);
#endif
            await owner.Navigation.PushModalAsync(dialog, false);
            await dialog.Completion;
        }
        finally
        {
#if ANDROID
            if (inputMode.HasValue) window?.SetSoftInputMode(inputMode.Value);
#endif
#if WINDOWS
            focused?.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
#else
            focusedView?.Focus();
#endif
        }
    }

    private sealed class DialogPage : AppDialogPage
    {
        private readonly Entry? input;
        private readonly Label error = new() { IsVisible = false, AutomationId = "DialogError" };
        private readonly Button? safe;
        private readonly Func<string, string?>? inputValidator;
        private Button? submitButton;

        public DialogPage(string title, string message, string accept, string? cancel, bool destructive,
            string? initialValue = null, int maxLength = 100, Func<string, string?>? validate = null) : this(title, false)
        {
            inputValidator = validate;
            body.Add(new Label { Text = message, FontSize = 16 });
            if (initialValue is not null)
            {
                body.Add(new Label { Text = "Group name", FontSize = 13 });
                input = new Entry
                {
                    Text = initialValue,
                    MaxLength = maxLength,
                    ReturnType = ReturnType.Done,
                    AutomationId = "DialogInput"
                };
                SemanticProperties.SetDescription(input, "Group name");
                var field = new Border { Style = Resource<Style>("Field"), Content = input };
                body.Add(field);
                body.Add(error);
                if (validate is null)
                    body.Add(new Label { Text = $"{maxLength} characters maximum", Style = Resource<Style>("MutedLabel") });
                input.TextChanged += (_, _) =>
                {
                    if (inputValidator is null) error.IsVisible = false;
                    else UpdateInputValidation(showError: true);
                    UpdateSize();
                };
                input.Completed += async (_, _) => await Submit(accept);
            }
            safe = MakeButton(cancel ?? accept, cancel is not null ? "SecondaryButton" : null);
            safe.Clicked += async (_, _) => await Close(cancel is null ? accept : null);
            if (cancel is not null)
            {
                buttons.Add(safe);
                var confirm = MakeButton(accept);
                submitButton = confirm;
                if (destructive)
                {
                    confirm.Style = Resource<Style>("DangerButton");
                    ButtonIcon.SetGlyph(confirm, IconFont.Trash2);
                }
                confirm.Clicked += async (_, _) => await Submit(accept);
                buttons.Add(confirm);
            }
            else buttons.Add(safe);
            if (inputValidator is not null) UpdateInputValidation(showError: false);
        }

        public DialogPage(Recipe recipe, IReadOnlyCollection<Ingredient> ingredients)
            : this($"Move {ingredients.Count} {(ingredients.Count == 1 ? "ingredient" : "ingredients")}", true)
        {
            body.Add(new Label { Text = "Choose a destination", Style = Resource<Style>("MutedLabel") });
            string? destination = null;
            var move = MakeButton($"Move {ingredients.Count} {(ingredients.Count == 1 ? "ingredient" : "ingredients")}");
            ButtonIcon.SetGlyph(move, IconFont.Move);
            move.IsEnabled = false;
            move.AutomationId = "MoveSelectedIngredients";
            var radioGroup = Guid.NewGuid().ToString();
            var sections = RecipeIngredients.Sections(recipe, includeEmptyUngrouped: true);
            foreach (var section in sections.OrderBy(section => section.Id is null ? 0 : 1))
            {
                var name = section.Id is null ? "Ingredients (no group)" : section.Name;
                var alreadyHere = ingredients.Count(section.Ingredients.Contains);
                var incoming = ingredients.Count - alreadyHere;
                var option = new RadioButton
                {
                    Content = name,
                    GroupName = radioGroup,
                    MinimumHeightRequest = 48,
                    HorizontalOptions = LayoutOptions.Fill
                };
                var rows = new VerticalStackLayout { Spacing = 4 };
                rows.Add(option);
                if (alreadyHere > 0)
                    rows.Add(new Label
                    {
                        Text = incoming == 0 ? "Already in this group" : $"{alreadyHere} already here; {incoming} will move",
                        Style = Resource<Style>("MutedLabel"),
                        FontSize = 12,
                        Margin = new Thickness(44, 0, 0, 0)
                    });
                var destinationCard = IngredientCard(rows);
                destinationCard.SetAppThemeColor(BackgroundColorProperty, Resource<Color>("Surface"), Resource<Color>("DarkCanvas"));
                option.CheckedChanged += (_, args) =>
                {
                    destinationCard.SetAppThemeColor(BackgroundColorProperty,
                        Resource<Color>(args.Value ? "Tint" : "Surface"), Resource<Color>(args.Value ? "PrimaryDark" : "DarkCanvas"));
                    if (!args.Value) return;
                    destination = section.Id is null ? "ungrouped" : "group:" + section.Id;
                    move.IsEnabled = incoming > 0;
                };
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => option.IsChecked = true;
                destinationCard.GestureRecognizers.Add(tap);
                body.Add(destinationCard);
            }
            var create = MakeButton("New group", "SheetButton");
            create.Clicked += async (_, _) => await Close("new");
            body.Add(create);
            move.Clicked += async (_, _) =>
            {
                if (destination is not null && move.IsEnabled) await Close(destination);
            };
            buttons.Add(move);
            safe = MakeButton("Cancel", "SecondaryButton");
            safe.Clicked += async (_, _) => await Close(null);
            buttons.Add(safe);
        }

        public DialogPage(string title, IEnumerable<string> actions, string[] destructiveActions) : this(title, true)
        {
            foreach (var action in actions)
            {
                var button = MakeButton(action, "SheetButton");
                button.HorizontalOptions = LayoutOptions.Fill;
                if (destructiveActions.Contains(action, StringComparer.Ordinal))
                {
                    button.Style = Resource<Style>("DangerButton");
                    ButtonIcon.SetGlyph(button, IconFont.Trash2);
                    button.Margin = new Thickness(0, 8, 0, 0);
                    buttons.Margin = new Thickness(0, 8, 0, 0);
                }
                button.Clicked += async (_, _) => await Close(action);
                body.Add(button);
            }
            safe = MakeButton("Cancel", "SecondaryButton");
            safe.Clicked += async (_, _) => await Close(null);
            buttons.Add(safe);
        }

        public DialogPage(IngredientReference reference, Recipe recipe, decimal multiplier)
            : this(reference.Groups.SingleOrDefault()?.Group.Name ??
                (reference.Ingredients.Count == 1 ? "Ingredient" : "Related ingredients"), true)
        {
            var groupReference = reference.Groups.SingleOrDefault();
            var ingredients = groupReference?.Ingredients ?? reference.Ingredients;
            body.Spacing = 12;
            var context = groupReference is not null ? $"Ingredient group · {groupReference.CountDescription}" :
                reference.Ingredients.Count == 1 ? $"From “{reference.Text}”" :
                $"“{reference.Text}” matches more than one line.";
            if (multiplier != 1) context += $" · Using {multiplier:0.###}× amounts";
            body.Add(new Label { Text = context, Style = Resource<Style>("MutedLabel"), FontSize = 14 });
            var groupRows = new VerticalStackLayout { Spacing = 20 };
            foreach (var ingredient in ingredients)
            {
                var rows = new VerticalStackLayout { Spacing = 8, BindingContext = ingredient };
                var group = RecipeIngredients.Sections(recipe).First(section => section.Ingredients.Contains(ingredient));
                if (groupReference is null && group.ShowHeading)
                    rows.Add(new Label { Text = group.Name, Style = Resource<Style>("MutedLabel"), FontSize = 13 });
                var line = new Label { FontSize = 20, LineBreakMode = LineBreakMode.WordWrap };
                line.SetBinding(Label.TextProperty, nameof(Ingredient.DisplayDescription));
                rows.Add(line);
                if (multiplier != 1)
                    rows.Add(new Label
                    {
                        Text = $"Original: {ingredient.FQIngrediantDescription}",
                        FontSize = 14,
                        Style = Resource<Style>("MutedLabel")
                    });
                var review = new Label
                {
                    Text = "Review manually · amount unchanged",
                    FontSize = 12,
                    Style = Resource<Style>("MutedLabel")
                };
                review.SetBinding(IsVisibleProperty, nameof(Ingredient.ScalingNeedsReview));
                rows.Add(review);
                if (groupReference is null) body.Add(IngredientCard(rows));
                else groupRows.Add(rows);
            }
            if (groupReference is not null) body.Add(IngredientCard(groupRows));
            var show = MakeButton(groupReference is not null || ingredients.Count == 1 ? "Show in ingredients" : "Show both in ingredients");
            ButtonIcon.SetGlyph(show, IconFont.List);
            if (groupReference is null && ingredients.Count > 2) show.Text = "Show all in ingredients";
            show.Clicked += async (_, _) => await Close("show");
            buttons.Add(show);
            safe = MakeButton("Back to method", "SecondaryButton");
            safe.Clicked += async (_, _) => await Close(null);
            buttons.Add(safe);
        }

        private static Border IngredientCard(View content)
        {
            var card = new Border
            {
                Padding = 16,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = content
            };
            card.SetAppThemeColor(BackgroundColorProperty, Resource<Color>("Tint"), Resource<Color>("DarkSurface"));
            return card;
        }

        private DialogPage(string title, bool sheet) : base(title, sheet)
        {
            error.Style = Resource<Style>("ErrorLabel");
        }

        protected override void FocusContent()
        {
            if (input is not null)
            {
                input.Focus();
                input.CursorPosition = 0;
                input.SelectionLength = input.Text?.Length ?? 0;
            }
            else safe?.Focus();
        }
        private static Button MakeButton(string text, string? style = null)
        {
            var button = new Button
            {
                Text = text,
                MinimumHeightRequest = 48,
                Style = Resource<Style>(style ?? "BaseButton")
            };
            var glyph = text switch
            {
                "Move up" => IconFont.ArrowUp,
                "Move down" => IconFont.ArrowDown,
                "Move to group" or "Create & move" => IconFont.Move,
                "Rename" => IconFont.Pencil,
                "Save name" => IconFont.Save,
                "New group" or "Add group" => IconFont.FolderPlus,
                "Back to method" or "Back to recipe" => IconFont.ArrowLeft,
                _ => null
            };
            if (glyph is not null) ButtonIcon.SetGlyph(button, glyph);
            return button;
        }

        private async Task Submit(string accept)
        {
            var validationError = input is null ? null : inputValidator is not null
                ? inputValidator(input.Text?.Trim() ?? "")
                : string.IsNullOrWhiteSpace(input.Text) ? "Give your ingredient group a name." : null;
            if (validationError is not null)
            {
                error.Text = validationError;
                SemanticProperties.SetDescription(error, error.Text);
                error.IsVisible = true;
                UpdateSize();
                input?.Focus();
                SemanticScreenReader.Default.Announce(error.Text);
                return;
            }
            await Close(input is null ? accept : input.Text?.Trim() ?? "");
        }

        private void UpdateInputValidation(bool showError)
        {
            var message = inputValidator?.Invoke(input?.Text?.Trim() ?? "");
            if (submitButton is not null) submitButton.IsEnabled = message is null;
            error.Text = message;
            SemanticProperties.SetDescription(error, message ?? "");
            error.IsVisible = showError && message is not null;
        }

    }
}
