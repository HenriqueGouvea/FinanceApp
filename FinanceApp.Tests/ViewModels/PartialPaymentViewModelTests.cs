using Microsoft.Extensions.Logging.Abstractions;
using FinanceApp.Models;
using FinanceApp.Services;
using FinanceApp.ViewModels;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace FinanceApp.Tests.ViewModels;

public class PartialPaymentViewModelTests
{
    private readonly IFinanceService _service;
    private readonly IPaymentSourceService _sources = Substitute.For<IPaymentSourceService>();
    private readonly PartialPaymentViewModel _vm;

    private static readonly PaymentSource Checking = new() { Id = 1, Name = "Itaú" };
    private static readonly PaymentSource Card = new() { Id = 2, Name = "Nubank", Type = PaymentSourceType.CreditCard };
    private static readonly DateTime June = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Local);
    private static readonly DateTime JuneTenth = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Local);

    public PartialPaymentViewModelTests()
    {
        _service = Substitute.For<IFinanceService>();
        _sources.GetAllAsync().Returns([]);
        _vm = new PartialPaymentViewModel(_service, _sources, new WriteGuard(Substitute.For<IAlertService>(), NullLogger<WriteGuard>.Instance));
    }

    // --- Prepare ---

    [Fact]
    public async Task Prepare_PartiallyPaidEntry_ShowsItsDescriptionAndAmounts()
    {
        await _vm.PrepareAsync(MakeProjection(paidAmount: 250m), June, JuneTenth);

        _vm.Description.Should().Be("Supermarket");
        _vm.PaidAmount.Should().Be(250m);
        _vm.TotalAmount.Should().Be(800m);
        _vm.Amount.Should().Be(0m);
        _vm.NewPaidAmount.Should().Be(250m);
    }

    [Fact]
    public async Task Prepare_OverBudgetEntry_ShowsPlannedAmountAsTotal()
    {
        await _vm.PrepareAsync(MakeProjection(paidAmount: 900m, effectiveAmount: 900m, plannedAmount: 800m), June, JuneTenth);

        _vm.TotalAmount.Should().Be(800m);
        _vm.NewOverBudgetAmount.Should().Be(100m);
    }

    [Fact]
    public async Task Prepare_CalledAgain_ResetsAmountAndPaymentDescription()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        _vm.Amount = 50m;
        _vm.PaymentDescription = "Groceries";

        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);

        _vm.Amount.Should().Be(0m);
        _vm.PaymentDescription.Should().BeEmpty();
    }

    [Theory]
    [InlineData(FinancialEntryType.Outcome, "Pagar parcial", "Já gasto", "Valor gasto agora")]
    [InlineData(FinancialEntryType.Income, "Receber parcial", "Já recebido", "Valor recebido agora")]
    public async Task Prepare_EntryType_SetsLabels(FinancialEntryType type, string title, string paidLabel, string amountLabel)
    {
        await _vm.PrepareAsync(MakeProjection(type: type), June, JuneTenth);

        _vm.Title.Should().Be(title);
        _vm.PaidAmountLabel.Should().Be(paidLabel);
        _vm.AmountLabel.Should().Be(amountLabel);
    }

    [Fact]
    public async Task Prepare_TodayInMonth_DefaultsDateToTodayWithinMonthBounds()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);

        _vm.PaymentDate.Should().Be(JuneTenth);
        _vm.MinimumDate.Should().Be(new DateTime(2026, 6, 1));
        _vm.MaximumDate.Should().Be(new DateTime(2026, 6, 30));
    }

    [Fact]
    public async Task Prepare_PastMonth_DefaultsDateToItsLastDay()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth.AddMonths(2));

        _vm.PaymentDate.Should().Be(new DateTime(2026, 6, 30));
    }

    [Fact]
    public async Task Prepare_FutureMonth_DefaultsDateToItsFirstDay()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth.AddMonths(-2));

        _vm.PaymentDate.Should().Be(new DateTime(2026, 6, 1));
    }

    // --- Amount ---

    [Fact]
    public async Task Amount_WhenChanged_UpdatesNewPaidAmount()
    {
        await _vm.PrepareAsync(MakeProjection(paidAmount: 250m), June, JuneTenth);

        _vm.Amount = 100m;

        _vm.NewPaidAmount.Should().Be(350m);
    }

    [Fact]
    public async Task Amount_WhenChanged_RaisesPropertyChangedForNewPaidAmount()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.Amount = 100m;

        notified.Should().Contain(nameof(PartialPaymentViewModel.NewPaidAmount));
        notified.Should().Contain(nameof(PartialPaymentViewModel.IsNewTotalOverBudget));
    }

    [Theory]
    [InlineData(550, false, 0)]
    [InlineData(600, true, 50)]
    public async Task Amount_BeyondPlannedAmount_FlagsNewTotalAsOverBudget(decimal amount, bool isOverBudget, decimal overBudgetAmount)
    {
        await _vm.PrepareAsync(MakeProjection(paidAmount: 250m), June, JuneTenth);

        _vm.Amount = amount;

        _vm.IsNewTotalOverBudget.Should().Be(isOverBudget);
        _vm.NewOverBudgetAmount.Should().Be(overBudgetAmount);
    }

    // --- Save ---

    [Fact]
    public async Task SaveCommand_WithZeroAmount_CannotExecute()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);

        _vm.SaveCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task SaveCommand_WithAmount_CanExecute()
    {
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);

        _vm.Amount = 10m;

        _vm.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task SaveCommand_RecordsPaymentForTheEntryMonthThenInvokesCallback()
    {
        var saved = false;
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        _vm.SetSaveCallback(() => { saved = true; return Task.CompletedTask; });
        _vm.Amount = 120m;
        _vm.PaymentDate = JuneTenth.AddDays(3);
        _vm.PaymentDescription = "  Weekly groceries ";

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).AddPaymentAsync(7, 2026, 6, 120m, JuneTenth.AddDays(3), "Weekly groceries");
        saved.Should().BeTrue();
    }

    // --- Account ---

    [Fact]
    public async Task PrepareAsync_SeveralSources_RequiresChoosingOneAndRecordsIt()
    {
        _sources.GetAllAsync().Returns([Checking, Card]);
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        _vm.Amount = 10m;

        _vm.Source.Label.Should().Be("Pago com");
        _vm.Source.Options.Select(s => s.Name).Should().Equal(PaymentSourceChoice.NotInformedName, "Itaú", "Nubank");
        _vm.SaveCommand.CanExecute(null).Should().BeFalse("the account wasn't chosen yet");

        _vm.Source.Selected = Card;
        _vm.Source.IsCreditCard.Should().BeTrue();
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).AddPaymentAsync(7, 2026, 6, 10m, JuneTenth, string.Empty, Card.Id);
    }

    [Fact]
    public async Task SaveCommand_NotInformedSource_RecordsThePaymentWithoutOne()
    {
        _sources.GetAllAsync().Returns([Checking, Card]);
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        _vm.Amount = 10m;

        _vm.Source.Selected = _vm.Source.Options[0];
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).AddPaymentAsync(7, 2026, 6, 10m, JuneTenth, string.Empty, null);
    }

    [Fact]
    public async Task PrepareAsync_EntryWithItsOwnSource_StartsOnItUntilAnotherIsUsed()
    {
        _sources.GetAllAsync().Returns([Checking, Card]);

        await _vm.PrepareAsync(MakeProjection() with { PaymentSource = Checking }, June, JuneTenth);
        _vm.Source.Selected.Should().BeSameAs(Checking);

        _service.GetLastPaymentSourceIdAsync(7).Returns(Card.Id);
        await _vm.PrepareAsync(MakeProjection() with { PaymentSource = Checking }, June, JuneTenth);
        _vm.Source.Selected.Should().BeSameAs(Card);
    }

    [Fact]
    public async Task PrepareAsync_Income_LeavesCreditCardsOutAndPicksTheOnlyAccount()
    {
        _sources.GetAllAsync().Returns([Checking, Card]);

        await _vm.PrepareAsync(MakeProjection(type: FinancialEntryType.Income), June, JuneTenth);

        _vm.Source.Label.Should().Be("Recebido em");
        _vm.Source.Options.Select(s => s.Name).Should().Equal(PaymentSourceChoice.NotInformedName, "Itaú");
        _vm.Source.Selected.Should().BeSameAs(Checking);
    }

    [Fact]
    public async Task SaveCommand_WhileCallbackRuns_CannotSaveAgain()
    {
        var closing = new TaskCompletionSource();
        await _vm.PrepareAsync(MakeProjection(), June, JuneTenth);
        _vm.SetSaveCallback(() => closing.Task);
        _vm.Amount = 120m;

        var save = _vm.SaveCommand.ExecuteAsync(null);

        _vm.SaveCommand.CanExecute(null).Should().BeFalse("a second tap while the popup closes would record the payment twice");
        closing.SetResult();
        await save;
    }

    private static MonthlyEntryProjection MakeProjection(
        FinancialEntryType type = FinancialEntryType.Outcome,
        decimal paidAmount = 0,
        decimal effectiveAmount = 800m,
        decimal? plannedAmount = null) =>
        new(
            FinancialEntryId: 7,
            FinancialMonthlyEntryId: null,
            Description: "Supermarket",
            EffectiveAmount: effectiveAmount,
            EntryType: type,
            Categories: ValueList<FinancialCategory>.Empty,
            Status: paidAmount > 0 ? FinancialMonthlyEntryStatus.PartiallyPaid : FinancialMonthlyEntryStatus.Pending,
            IsProjected: paidAmount == 0,
            InstallmentLabel: null,
            InstallmentTotalAmount: null,
            PaidAmount: paidAmount,
            PlannedAmount: plannedAmount
        );
}
