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

        var touchTarget = page.HelpButtonHeight;
        var help = page.OpenHelp("Recurrence");
        using (new AssertionScope())
        {
            help.TitleText.Should().Be("Recorrência");
            help.Explains(AppLabels.OneTime).Should().BeTrue();
            help.Explains(AppLabels.Installments).Should().BeTrue();
            help.TipText.Should().NotBeEmpty("the text scrolls to its end");
            help.CloseButtonVisibleHeight.Should().BeGreaterThanOrEqualTo(touchTarget, "the longest help must not push the button out of the popup");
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
