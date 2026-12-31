using CommunityToolkit.Maui.Views;
using FinanceApp.ViewModels;

namespace FinanceApp.Views;

public partial class PayEntryPopup : Popup
{
    public PayEntryPopup(PayEntryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await this.CloseAsync();
    }
}
