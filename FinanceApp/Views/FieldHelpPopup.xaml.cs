using CommunityToolkit.Maui.Views;
using FinanceApp.ViewModels;

namespace FinanceApp.Views;

public partial class FieldHelpPopup : Popup
{
    // The title, the button, the paddings and the margins the popup keeps from the screen edges, with room for a larger
    // system font. Less than this pushes "Entendi" out of a 640-high screen.
    private const double SpaceAroundText = 270;

    public FieldHelpPopup(FieldHelpViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public void FitTo(double pageHeight) => HelpScroll.MaximumHeightRequest = Math.Max(160, pageHeight - SpaceAroundText);

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await this.CloseAsync();
    }
}
