using FinanceApp.UITests.Infrastructure;
using FinanceApp.UITests.Pages;
using FluentAssertions;
using FluentAssertions.Execution;

namespace FinanceApp.UITests.Tests;

[Collection(E2ECollection.Name)]
[Trait("Category", "E2E")]
public sealed class FieldHelpTests : E2ETestBase
{
    public FieldHelpTests(AppiumServerFixture server) : base(server,
        data => data.AddEntry("Aluguel E2E", 1500m))
    {
    }

    [Fact]
    public void FieldHelp_NewEntry_ExplainsTheFieldAndKeepsTheForm()
    {
        var page = MainPage.OpenAddEntry()
            .WaitForDescriptionFocus()
            .EnterDescription("Geladeira E2E")
            .SelectRecurrence(AppLabels.Installments);

        var help = page.OpenHelp("Recurrence");
        using (new AssertionScope())
        {
            help.TitleText.Should().Be("Recorrência");
            help.ItemTitles.Should().Equal(AppLabels.OneTime, AppLabels.Recurrent, AppLabels.Installments, AppLabels.Annual);
        }
        help.Close();

        // The amount's help follows the recurrence picked.
        help = page.OpenHelp("Amount");
        help.TitleText.Should().Be("Valor de cada parcela");
        help.Close();

        using (new AssertionScope())
        {
            page.DescriptionText.Should().Be("Geladeira E2E");
            page.RecurrenceText.Should().Be(AppLabels.Installments);
            page.IsDescriptionFocusedWithKeyboard.Should().BeFalse("closing a help leaves the form where it was");
        }
    }

    [Fact]
    public void FieldHelp_EditedEntry_ExplainsLockedFieldsToo()
    {
        var page = MainPage.WaitForEntry("Aluguel E2E").OpenEntry("Aluguel E2E");
        page.IsEntryTypeEnabled.Should().BeFalse();

        var help = page.OpenHelp("EntryType");

        help.TitleText.Should().Be("Despesa ou receita?");
        help.Close();
    }
}
