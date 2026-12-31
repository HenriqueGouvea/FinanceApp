using CommunityToolkit.Mvvm.ComponentModel;
using FinanceApp.Models;

namespace FinanceApp.ViewModels;

public partial class FieldHelpViewModel : ObservableObject
{
    [ObservableProperty] FieldHelp? help;

    public void Prepare(FieldHelp help) => Help = help;
}
