using FinanceApp.Converters;
using FinanceApp.Models;
using FinanceApp.ViewModels;
using FluentAssertions;
using FluentAssertions.Execution;
using System.Globalization;
using Xunit;

namespace FinanceApp.Tests.ViewModels;

public class EntryFieldHelpTests
{
    public static TheoryData<EntryField, FinancialEntryType> EveryField()
    {
        var data = new TheoryData<EntryField, FinancialEntryType>();
        foreach (var field in Enum.GetValues<EntryField>())
            foreach (var type in Enum.GetValues<FinancialEntryType>())
                data.Add(field, type);
        return data;
    }

    [Theory]
    [MemberData(nameof(EveryField))]
    public void For_EveryFieldAndType_HasIconTitleAndSummary(EntryField field, FinancialEntryType type)
    {
        var help = EntryFieldHelp.For(field, type, recurrence: null);

        using (new AssertionScope())
        {
            help.Icon.Should().NotBeEmpty();
            help.Title.Should().NotBeEmpty();
            help.Summary.Should().NotBeEmpty();
            help.Items.Should().OnlyContain(i => i.Icon != "" && i.Title != "" && i.Text != "");
        }
    }

    [Fact]
    public void For_Recurrence_ExplainsEveryOptionWithThePickersName()
    {
        var pickerLabels = Enum.GetValues<RecurrenceType>()
            .Select(r => RecurrenceTypeToLabelConverter.Instance.Convert(r, typeof(string), null, CultureInfo.CurrentCulture));

        var help = EntryFieldHelp.For(EntryField.Recurrence, FinancialEntryType.Outcome, null);

        help.Items.Select(i => i.Title).Should().BeEquivalentTo(pickerLabels);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.Recurrent)]
    [InlineData(RecurrenceType.Installments)]
    [InlineData(RecurrenceType.Annual)]
    public void For_Amount_IsTitledAsTheFieldIs(RecurrenceType? recurrence)
    {
        var caption = RecurrenceTypeToAmountLabelConverter.Instance.Convert(recurrence, typeof(string), null, CultureInfo.CurrentCulture);

        EntryFieldHelp.For(EntryField.Amount, FinancialEntryType.Outcome, recurrence).Title.Should().Be((string)caption!);
    }

    [Theory]
    [InlineData(FinancialEntryType.Outcome, "Pago com", "Pagar parcial")]
    [InlineData(FinancialEntryType.Income, "Recebido em", "Receber parcial")]
    public void For_EntryType_UsesTheWordsOfThatType(FinancialEntryType type, string sourceTitle, string partialAction)
    {
        using (new AssertionScope())
        {
            EntryFieldHelp.For(EntryField.PaymentSource, type, null).Title.Should().Be(sourceTitle);
            EntryFieldHelp.For(EntryField.PartialPayment, type, null).Tip.Should().Contain(partialAction);
        }
    }
}
