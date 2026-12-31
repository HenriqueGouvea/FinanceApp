using CommunityToolkit.Maui.Views;
using FinanceApp.ViewModels;

namespace FinanceApp.Views;

public partial class FieldHelpPopup : Popup
{
    // The title, the button, the paddings, the system bars (a page's height includes them) and the margins the popup
    // keeps from the screen edges, with room for a larger system font. Much less than this pushes "Entendi" out of a 640-high screen.
    private const double SpaceAroundText = 320;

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
