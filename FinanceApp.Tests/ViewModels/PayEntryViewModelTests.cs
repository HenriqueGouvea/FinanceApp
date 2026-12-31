using FinanceApp.Models;
using FinanceApp.Services;
using FinanceApp.ViewModels;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace FinanceApp.Tests.ViewModels;

public class PayEntryViewModelTests
{
    private static readonly DateTime June = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Local);
    private static readonly PaymentSource Itau = new() { Id = 1, Name = "Itaú" };
    private static readonly PaymentSource Inter = new() { Id = 2, Name = "Inter" };

    private readonly IFinanceService _service = Substitute.For<IFinanceService>();
    private readonly IPaymentSourceService _sources = Substitute.For<IPaymentSourceService>();
    private readonly PayEntryViewModel _vm;

    public PayEntryViewModelTests()
    {
        _sources.GetAllAsync().Returns([Itau, Inter]);
        _vm = new PayEntryViewModel(_service, _sources, new WriteGuard(Substitute.For<IAlertService>(), NullLogger<WriteGuard>.Instance));
    }

    [Fact]
    public async Task PrepareAsync_FixedAmountWithItsOwnAccount_HasNothingToAsk()
    {
        (await _vm.PrepareAsync(MakeProjection(source: Itau), June)).Should().BeFalse();
    }

    [Fact]
    public async Task PrepareAsync_FixedAmountAndNoAccountsRegistered_HasNothingToAsk()
    {
        _sources.GetAllAsync().Returns([]);

        (await _vm.PrepareAsync(MakeProjection(), June)).Should().BeFalse();
    }

    [Fact]
    public async Task PrepareAsync_NoAccount_AsksOnlyForItAndPaysWithTheOneChosen()
    {
        (await _vm.PrepareAsync(MakeProjection(), June)).Should().BeTrue();
        (_vm.AsksAmount, _vm.AsksSource).Should().Be((false, true));
        _vm.SaveCommand.CanExecute(null).Should().BeFalse();
        var saved = false;
        _vm.SetSaveCallback(() => { saved = true; return Task.CompletedTask; });

        _vm.Source.Selected = Inter;
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).PayEntryAsync(7, 2026, 6, null, Inter.Id);
        saved.Should().BeTrue();
    }

    [Fact]
    public async Task PrepareAsync_PaidBefore_StartsOnTheLastAccountUsed()
    {
        _service.GetLastPaymentSourceIdAsync(7).Returns(Inter.Id);

        await _vm.PrepareAsync(MakeProjection(), June);

        _vm.Source.Selected.Should().BeSameAs(Inter);
        _vm.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task PrepareAsync_Estimated_StartsWithTheEstimateAndPaysTheAmountConfirmed()
    {
        (await _vm.PrepareAsync(MakeProjection(isEstimated: true, source: Itau), June)).Should().BeTrue();
        (_vm.AsksAmount, _vm.AsksSource, _vm.Amount).Should().Be((true, false, 200m));
        _vm.AmountHint.Should().Contain("R$ 200,00");

        _vm.Amount = 187.5m;
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).PayEntryAsync(7, 2026, 6, 187.5m, null);
    }

    [Fact]
    public async Task Amount_EstimatedAndPartiallyPaid_CannotBeBelowWhatWasPaid()
    {
        await _vm.PrepareAsync(MakeProjection(isEstimated: true, paidAmount: 150m), June);
        _vm.Source.Selected = Itau;

        _vm.Amount = 149m;
        (_vm.IsBelowPaidAmount, _vm.SaveCommand.CanExecute(null)).Should().Be((true, false));

        _vm.Amount = 150m;
        (_vm.IsBelowPaidAmount, _vm.SaveCommand.CanExecute(null)).Should().Be((false, true));
        _vm.AsksSource.Should().BeFalse("there is nothing left to pay");
    }

    [Theory]
    [InlineData(FinancialEntryType.Outcome, 0, "Pagar", "Valor pago")]
    [InlineData(FinancialEntryType.Outcome, 50, "Pagar", "Total pago no mês")]
    [InlineData(FinancialEntryType.Income, 0, "Receber", "Valor recebido")]
    [InlineData(FinancialEntryType.Income, 50, "Receber", "Total recebido no mês")]
    public async Task PrepareAsync_EntryType_SetsLabels(FinancialEntryType type, decimal paidAmount, string title, string amountLabel)
    {
        await _vm.PrepareAsync(MakeProjection(isEstimated: true, paidAmount: paidAmount, type: type), June);

        (_vm.Title, _vm.AmountLabel).Should().Be((title, amountLabel));
    }

    private static MonthlyEntryProjection MakeProjection(
        bool isEstimated = false, PaymentSource? source = null, decimal paidAmount = 0, FinancialEntryType type = FinancialEntryType.Outcome) =>
        new(7, null, "Luz", 200m, type, ValueList<FinancialCategory>.Empty,
            paidAmount > 0 ? FinancialMonthlyEntryStatus.PartiallyPaid : FinancialMonthlyEntryStatus.Pending,
            IsProjected: true, null, null, paidAmount, isEstimated, PaymentSource: source);
}
