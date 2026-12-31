using CommunityToolkit.Maui.Extensions;
using FinanceApp.Models;
using FinanceApp.ViewModels;

namespace FinanceApp.Views;

public partial class AddEntryPage : ContentPage
{
    private bool _hasFocusedDescription;
    private bool _isHelpOpen;

    public AddEntryPage(AddEntryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        // Closing a popup navigates back here too, and must leave the form where it was.
        if (_hasFocusedDescription)
            return;
        _hasFocusedDescription = true;

        // On Android a focus requested while the page is still being pushed is lost, so it waits for the navigation to end.
        Dispatcher.Dispatch(() => DescriptionEntry.Focus());
    }

    private async void OnHelpClicked(object? sender, EventArgs e)
    {
        // A second tap before the popup shows would open it twice.
        if (_isHelpOpen || sender is not ImageButton { CommandParameter: EntryField field })
            return;

        _isHelpOpen = true;
        try
        {
            await DescriptionEntry.HideSoftInputAsync(CancellationToken.None);

            var popup = Handler?.MauiContext?.Services.GetService<FieldHelpPopup>()
                ?? throw new InvalidOperationException($"{nameof(FieldHelpPopup)} not found.");
            ((FieldHelpViewModel)popup.BindingContext).Prepare(((AddEntryViewModel)BindingContext).HelpFor(field));
            popup.FitTo(Height);

            await this.ShowPopupAsync(popup);
        }
        finally
        {
            _isHelpOpen = false;
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
