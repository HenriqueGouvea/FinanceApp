using FinanceApp.UITests.Infrastructure;
using FluentAssertions;
using FluentAssertions.Execution;

namespace FinanceApp.UITests.Tests;

/// <summary>
/// What the app asks when paying: the account of an entry without one (each partial payment has its own) and the actual
/// amount of an estimated entry. When each is asked, and what is preselected, is covered by the PayEntryViewModel and
/// PartialPaymentViewModel tests; paying with nothing to ask by <see cref="EntryStatusTests"/>.
/// </summary>
[Collection(E2ECollection.Name)]
[Trait("Category", "E2E")]
public sealed class PayEntryTests : E2ETestBase
{
    private const string Itau = "Itaú E2E";
    private const string Inter = "Inter E2E";
    private const string Gym = "Academia E2E";
    private const string Power = "Luz E2E";
    private const string Groceries = "Mercado E2E";

    public PayEntryTests(AppiumServerFixture server) : base(server, data =>
    {
        var itau = data.AddPaymentSource(Itau, AppFormat.BankAccount, 2500m);
        data.AddPaymentSource(Inter, AppFormat.BankAccount, 100m);
        data.AddEntry(Gym, 100m);
        data.AddEntry(Power, 200m, isEstimated: true, paymentSourceId: itau);
        data.AddEntry(Groceries, 800m, allowsPartialPayment: true);
    })
    {
    }

    [Fact]
    [Trait("Smoke", "true")]
    public async Task Pay_EntryWithoutAccount_AsksForItAndShowsItInTheDetails()
    {
        MainPage.OpenPay(Gym).Cancel();
        MainPage.IsEntryPaid(Gym).Should().BeFalse("cancelling pays nothing");

        var popup = MainPage.OpenPay(Gym);
        using (new AssertionScope())
        {
            popup.AsksSource.Should().BeTrue();
            popup.AsksAmount.Should().BeFalse("the amount isn't an estimate");
            popup.CanConfirm.Should().BeFalse("no account was picked yet");
        }
        popup.SelectSource(Inter).Confirm();

        MainPage.WaitFor(() => MainPage.IsEntryPaid(Gym));
        MainPage.VisibleEntryPaymentSources.Should().BeEquivalentTo(Itau, Inter);
        MainPage.OpenEntry(Gym).SettlementNoteText.Should().Be($"Pago com 🏦 {Inter}");

        var inter = (await GetPaymentSourceRowsAsync()).Single(s => s.Name == Inter);
        var record = (await GetMonthlyEntryRowsAsync()).Should().ContainSingle().Subject;
        (record.Status, record.PaymentSourceId).Should().Be((AppFormat.Paid, inter.Id));
        (await GetEntryRowsAsync()).Single(e => e.Description == Gym).PaymentSourceId.Should().BeNull("only this month was paid with it");
    }

    [Fact]
    public async Task PartialPayments_WithDifferentAccounts_AreListedWithEachOne()
    {
        MainPage.OpenPartialPayment(Groceries).EnterAmount(150m).SelectSource(Itau).Save();
        MainPage.WaitFor(() => MainPage.EntryPaidSoFarText(Groceries) == AppFormat.Money(150));
        MainPage.OpenPartialPayment(Groceries).EnterAmount(50m).SelectSource(Inter).Save();
        MainPage.WaitFor(() => MainPage.EntryPaidSoFarText(Groceries) == AppFormat.Money(200));

        MainPage.OpenEntry(Groceries).PaymentSources.Should().Equal($"🏦 {Itau}", $"🏦 {Inter}");

        var ids = (await GetPaymentSourceRowsAsync()).ToDictionary(s => s.Name, s => (int?)s.Id);
        (await GetPaymentRowsAsync()).Select(p => (p.Amount, p.PaymentSourceId)).Should().Equal((150m, ids[Itau]), (50m, ids[Inter]));
    }

    [Fact]
    public async Task Pay_EstimatedEntry_ConfirmsTheActualAmountOfThatMonth()
    {
        var popup = MainPage.OpenPay(Power);
        using (new AssertionScope())
        {
            popup.AmountText.Should().Be(AppFormat.Money(200));
            popup.AsksSource.Should().BeFalse("the entry has its own account");
        }
        popup.EnterAmount(187.5m).Confirm();

        MainPage.WaitFor(() => MainPage.IsEntryPaid(Power));
        MainPage.EntryAmountText(Power).Should().Be(AppFormat.Money(187.5m));
        MainPage.SummaryPaidText.Should().Be(AppFormat.Money(187.5m));

        MainPage.GoToNextMonth().WaitForEntry(Power);
        MainPage.EntryAmountText(Power).Should().Be(AppFormat.Money(200), "the other months keep the estimate");

        (await GetMonthlyEntryRowsAsync()).Should().ContainSingle().Which.PaidAmount.Should().Be(187.5m);
        (await GetEntryRowsAsync()).Single(e => e.Description == Power).Amount.Should().Be(200m);
    }
}
