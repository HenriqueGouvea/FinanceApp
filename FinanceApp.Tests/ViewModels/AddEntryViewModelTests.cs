using Microsoft.Extensions.Logging.Abstractions;
using FinanceApp.Models;
using FinanceApp.Services;
using FinanceApp.ViewModels;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace FinanceApp.Tests.ViewModels;

public class AddEntryViewModelTests
{
    private readonly IFinanceService _service;
    private readonly ICategoryService _categoryService;
    private readonly IPaymentSourceService _paymentSourceService;
    private readonly IAlertService _alertService = Substitute.For<IAlertService>();
    private readonly AddEntryViewModel _vm;

    private static readonly FinancialCategory Housing = new() { Id = 1, Name = "Moradia", Icon = "🏠", Color = "#1E88E5" };
    private static readonly FinancialCategory Education = new() { Id = 2, Name = "Educação", Icon = "🎓", Color = "#8E24AA" };
    private static readonly FinancialCategory Salary = new() { Id = 3, Name = "Salário", Icon = "💼", Color = "#00897B", EntryType = FinancialEntryType.Income };
    private static readonly PaymentSource Checking = new() { Id = 1, Name = "Conta Corrente", Type = PaymentSourceType.BankAccount };
    private static readonly PaymentSource Card = new() { Id = 2, Name = "Nubank", Type = PaymentSourceType.CreditCard };
    private static readonly DateTime June = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Local);
    private static readonly DateTime JuneTenth = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Local);

    public AddEntryViewModelTests()
    {
        _service = Substitute.For<IFinanceService>();
        _categoryService = Substitute.For<ICategoryService>();
        _categoryService.GetAllAsync().Returns(Task.FromResult<IReadOnlyList<FinancialCategory>>([Housing, Education, Salary]));
        _service.GetPaymentsAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<int>()).Returns([]);
        // Entries being edited are in "Moradia" unless a test says otherwise.
        _service.GetEntryCategoryIdsAsync(Arg.Any<int>()).Returns([Housing.Id]);
        _paymentSourceService = Substitute.For<IPaymentSourceService>();
        _paymentSourceService.GetAllAsync().Returns(Task.FromResult<IReadOnlyList<PaymentSource>>([Checking, Card]));
        _vm = new AddEntryViewModel(_service, _categoryService, _paymentSourceService, new WriteGuard(Substitute.For<IAlertService>(), NullLogger<WriteGuard>.Instance), _alertService);
        _vm.PrepareAsync(new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local)).GetAwaiter().GetResult();
    }

    // --- Prepare ---

    [Fact]
    public async Task Prepare_ResetsFormFieldsToDefaults()
    {
        _vm.Description = "Old description";
        _vm.Amount = 999m;
        ToggleCategory(Housing);

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.Description.Should().BeEmpty();
        _vm.Amount.Should().Be(0m);
        _vm.SelectedCategoryIds.Should().BeEmpty();
        _vm.Categories.Should().OnlyContain(c => !c.IsSelected);
    }

    [Fact]
    public async Task Prepare_LoadsCategoriesFromService()
    {
        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        OfferedCategories().Should().Equal(Housing, Education);
    }

    [Fact]
    public async Task Prepare_CalledTwice_DoesNotDuplicateCategories()
    {
        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));
        await _vm.PrepareAsync(new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.Categories.Should().HaveCount(2);
    }

    [Fact]
    public async Task Prepare_ResetsRecurrenceAndEntryType()
    {
        _vm.EntryType = FinancialEntryType.Income;
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.EntryType.Should().Be(FinancialEntryType.Outcome);
        _vm.SelectedRecurrence.Should().BeNull();
        _vm.HasRecurrence.Should().BeFalse();
    }

    [Fact]
    public async Task Prepare_SetsTotalInstallmentsToNull()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 5;

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.TotalInstallments.Should().BeNull();
    }

    [Fact]
    public async Task Prepare_ResetsTitleToNovo()
    {
        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.PageTitle.Should().Be("Novo Lançamento");
    }

    [Fact]
    public async Task Prepare_ResetsEditingId()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry);

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);
        await _service.Received().SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Id == 0), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- PrepareForEdit ---

    [Fact]
    public async Task PrepareForEdit_SetsAllFieldsFromEntry()
    {
        _service.GetEntryCategoryIdsAsync(7).Returns([Education.Id]);
        var entry = new FinancialEntry
        {
            Id = 7,
            Description = "Laptop",
            Amount = 1500m,
            StartDate = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Local),
            EntryType = FinancialEntryType.Outcome,
            Recurrence = RecurrenceType.Installments,
            TotalInstallments = 10
        };

        await _vm.PrepareForEditAsync(entry);

        _vm.Description.Should().Be("Laptop");
        _vm.Amount.Should().Be(1500m);
        _vm.SelectedCategoryIds.Should().Equal(Education.Id);
        ChipOf(Education).IsSelected.Should().BeTrue();
        _vm.EntryType.Should().Be(FinancialEntryType.Outcome);
        _vm.SelectedRecurrence.Should().Be(RecurrenceType.Installments);
        _vm.TotalInstallments.Should().Be(10);
    }

    [Fact]
    public async Task PrepareForEdit_SetsTitleToEditar()
    {
        await _vm.PrepareForEditAsync(MakeEntry());

        _vm.PageTitle.Should().Be("Editar Lançamento");
    }

    [Fact]
    public async Task PrepareForEdit_SetsEditingId_SoSaveCallsUpdate()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry);

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Id == entry.Id), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task Save_EditingEntryWithEndDate_PreservesEndDate()
    {
        var entry = MakeEntry();
        entry.EndDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Local);
        await _vm.PrepareForEditAsync(entry);

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.EndDate == entry.EndDate), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task Save_AfterPrepareFollowingEdit_HasNoEndDate()
    {
        var entry = MakeEntry();
        entry.EndDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Local);
        await _vm.PrepareForEditAsync(entry);
        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.EndDate == null), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Categories by entry type ---

    [Fact]
    public void Categories_NewOutcome_OffersOnlyOutcomeCategories()
    {
        OfferedCategories().Should().Equal(Housing, Education);
    }

    [Fact]
    public void Categories_AfterSelectingIncome_OffersOnlyIncomeCategories()
    {
        _vm.SelectIncomeCommand.Execute(null);

        OfferedCategories().Should().Equal(Salary);
    }

    [Fact]
    public void Categories_SwitchingBackToOutcome_RestoresOutcomeCategories()
    {
        _vm.SelectIncomeCommand.Execute(null);

        _vm.SelectOutcomeCommand.Execute(null);

        OfferedCategories().Should().Equal(Housing, Education);
    }

    [Fact]
    public void SelectIncome_WithOutcomeCategorySelected_ClearsSelection()
    {
        ToggleCategory(Housing);

        _vm.SelectIncomeCommand.Execute(null);

        _vm.SelectedCategoryIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Prepare_AfterIncomeWasSelected_OffersOutcomeCategories()
    {
        _vm.SelectIncomeCommand.Execute(null);

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        OfferedCategories().Should().Equal(Housing, Education);
    }

    [Fact]
    public async Task PrepareForEdit_IncomeEntry_OffersIncomeCategoriesAndSelectsItsCategory()
    {
        var entry = MakeEntry();
        entry.EntryType = FinancialEntryType.Income;
        _service.GetEntryCategoryIdsAsync(entry.Id).Returns([Salary.Id]);

        await _vm.PrepareForEditAsync(entry);

        OfferedCategories().Should().Equal(Salary);
        _vm.SelectedCategoryIds.Should().Equal(Salary.Id);
    }

    [Fact]
    public async Task PrepareForEdit_EntryWithCategoryOfOtherType_KeepsThatCategory()
    {
        var entry = MakeEntry();
        entry.EntryType = FinancialEntryType.Income;

        await _vm.PrepareForEditAsync(entry);

        OfferedCategories().Should().Equal(Housing, Salary);
        _vm.SelectedCategoryIds.Should().Equal(Housing.Id);
    }

    [Fact]
    public async Task Prepare_AfterEditingMismatchedEntry_NoLongerOffersThatCategory()
    {
        var entry = MakeEntry();
        entry.EntryType = FinancialEntryType.Income;
        await _vm.PrepareForEditAsync(entry);

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));
        _vm.SelectIncomeCommand.Execute(null);

        OfferedCategories().Should().Equal(Salary);
    }

    // --- IsIncome / SelectIncome / SelectOutcome ---

    [Fact]
    public void IsInstallments_WhenRecurrenceIsInstallments_ReturnsTrue()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;

        _vm.IsInstallments.Should().BeTrue();
    }

    [Fact]
    public void IsInstallments_WhenRecurrenceIsRecurrent_ReturnsFalse()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        _vm.IsInstallments.Should().BeFalse();
    }

    [Fact]
    public void IsIncome_WhenEntryTypeIsIncome_ReturnsTrue()
    {
        _vm.EntryType = FinancialEntryType.Income;

        _vm.IsIncome.Should().BeTrue();
    }

    [Fact]
    public void IsIncome_WhenEntryTypeIsOutcome_ReturnsFalse()
    {
        _vm.EntryType = FinancialEntryType.Outcome;

        _vm.IsIncome.Should().BeFalse();
    }

    [Fact]
    public void SelectIncomeCommand_SetsEntryTypeToIncome()
    {
        _vm.SelectIncomeCommand.Execute(null);

        _vm.EntryType.Should().Be(FinancialEntryType.Income);
        _vm.IsIncome.Should().BeTrue();
    }

    [Fact]
    public void SelectOutcomeCommand_SetsEntryTypeToOutcome()
    {
        _vm.EntryType = FinancialEntryType.Income;

        _vm.SelectOutcomeCommand.Execute(null);

        _vm.EntryType.Should().Be(FinancialEntryType.Outcome);
        _vm.IsIncome.Should().BeFalse();
    }

    [Fact]
    public void OnEntryTypeChanged_RaisesPropertyChangedForIsIncome()
    {
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.EntryType = FinancialEntryType.Income;

        notified.Should().Contain(nameof(AddEntryViewModel.IsIncome));
    }

    // --- SelectedRecurrence ---

    [Fact]
    public void SelectedRecurrence_ChangedFromInstallmentsToRecurrent_ClearsTotalInstallments()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 5;

        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        _vm.TotalInstallments.Should().BeNull();
    }

    [Fact]
    public void HasRecurrence_AfterSelectingRecurrence_ReturnsTrue()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        _vm.HasRecurrence.Should().BeTrue();
    }

    [Fact]
    public void OnSelectedRecurrenceChanged_RaisesPropertyChangedForHasRecurrence()
    {
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        notified.Should().Contain(nameof(AddEntryViewModel.HasRecurrence));
    }

    // --- InstallmentsTotal ---

    [Fact]
    public void InstallmentsTotal_InstallmentsWithCount_ReturnsAmountTimesCount()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.Amount = 150m;
        _vm.TotalInstallments = 4;

        _vm.InstallmentsTotal.Should().Be(600m);
    }

    [Fact]
    public void InstallmentsTotal_InstallmentsWithoutCount_ReturnsNull()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.Amount = 150m;

        _vm.InstallmentsTotal.Should().BeNull();
    }

    [Fact]
    public void InstallmentsTotal_NonInstallments_ReturnsNull()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.Amount = 150m;

        _vm.InstallmentsTotal.Should().BeNull();
    }

    [Fact]
    public void OnAmountChanged_RaisesPropertyChangedForInstallmentsTotal()
    {
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.Amount = 10m;

        notified.Should().Contain(nameof(AddEntryViewModel.InstallmentsTotal));
    }

    // --- SaveCommand ---

    [Fact]
    public void SaveCommand_WithoutRecurrence_CannotExecute()
    {
        _vm.SaveCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void SaveCommand_AfterSelectingRecurrence_CanExecute()
    {
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        _vm.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public void RecurrenceTypes_OffersAnnual()
    {
        _vm.RecurrenceTypes.Should().Equal(
            RecurrenceType.OneTime, RecurrenceType.Recurrent, RecurrenceType.Installments, RecurrenceType.Annual);
    }

    [Fact]
    public void InstallmentsTotal_AnnualInInstallments_ReturnsYearlyTotal()
    {
        _vm.SelectedRecurrence = RecurrenceType.Annual;
        _vm.Amount = 800m;
        _vm.TotalInstallments = 3;

        _vm.IsAnnual.Should().BeTrue();
        _vm.InstallmentsTotal.Should().Be(2400m);
    }

    [Fact]
    public void InstallmentsTotal_AnnualSinglePayment_ReturnsNull()
    {
        _vm.SelectedRecurrence = RecurrenceType.Annual;
        _vm.Amount = 800m;
        _vm.TotalInstallments = 1;

        _vm.InstallmentsTotal.Should().BeNull();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, null)]
    [InlineData(3, 3)]
    [InlineData(15, 12)]
    public async Task SaveCommand_Annual_SavesInstallmentsWithinTheYear(int? typed, int? saved)
    {
        _vm.Description = "IPVA";
        _vm.Amount = 800m;
        _vm.SelectedRecurrence = RecurrenceType.Annual;
        _vm.TotalInstallments = typed;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e =>
            e.Recurrence == RecurrenceType.Annual && e.TotalInstallments == saved), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_RecurrentAfterTypingInstallments_SavesNoInstallments()
    {
        _vm.SelectedRecurrence = RecurrenceType.Annual;
        _vm.TotalInstallments = 3;
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.TotalInstallments == null), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_WithoutRecurrence_DoesNotCallService()
    {
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.DidNotReceive().SaveEntryAsync(Arg.Any<FinancialEntry>(), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_CallsServiceWithCorrectEntry()
    {
        _vm.Description = "Salary";
        _vm.Amount = 3000m;
        _vm.EntryType = FinancialEntryType.Income;
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e =>
            e.Description == "Salary" &&
            e.Amount == 3000m &&
            e.EntryType == FinancialEntryType.Income &&
            e.Recurrence == RecurrenceType.Recurrent), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_SetsStartDateToFirstOfTargetMonth()
    {
        await _vm.PrepareAsync(new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Local));
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e =>
            e.StartDate.Year == 2026 &&
            e.StartDate.Month == 4 &&
            e.StartDate.Day == 1), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_WithSeveralCategories_PassesThemInPickedOrder()
    {
        ToggleCategory(Education);
        ToggleCategory(Housing);
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Any<FinancialEntry>(),
            Arg.Is<IReadOnlyList<int>?>(ids => ids != null && ids.SequenceEqual(new[] { Education.Id, Housing.Id })));
    }

    [Fact]
    public async Task SaveCommand_WithoutCategory_PassesAnEmptyList()
    {
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Any<FinancialEntry>(), Arg.Is<IReadOnlyList<int>?>(ids => ids != null && ids.Count == 0));
    }

    [Fact]
    public async Task SaveCommand_EditingWithoutTouchingCategories_KeepsThem()
    {
        _service.GetEntryCategoryIdsAsync(42).Returns([Education.Id, Housing.Id]);
        await _vm.PrepareForEditAsync(MakeEntry());

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Any<FinancialEntry>(),
            Arg.Is<IReadOnlyList<int>?>(ids => ids != null && ids.SequenceEqual(new[] { Education.Id, Housing.Id })));
    }

    // --- Amount change scope ---

    [Fact]
    public async Task PrepareForEdit_WithMonthAmount_ShowsTheMonthAmount()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), June, monthAmount: 950m);

        _vm.Amount.Should().Be(950m);
    }

    [Fact]
    public async Task Save_EditingAmountOfRecurrent_AsksForTheMonths()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), June);
        _vm.Amount = 900m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _alertService.Received(1).ChooseAsync("Alterar o valor de \"Rent\"", AddEntryViewModel.CancelOption,
            AddEntryViewModel.ThisMonthOption, AddEntryViewModel.ThisAndFutureOption, AddEntryViewModel.AllMonthsOption);
    }

    [Theory]
    [InlineData(AddEntryViewModel.ThisMonthOption, AmountChangeScope.ThisMonth)]
    [InlineData(AddEntryViewModel.ThisAndFutureOption, AmountChangeScope.ThisAndFuture)]
    [InlineData(AddEntryViewModel.AllMonthsOption, AmountChangeScope.All)]
    public async Task Save_EditingAmountOfRecurrent_SavesWithTheChosenScope(string option, AmountChangeScope scope)
    {
        _alertService.ChooseAsync(default!, default!, default!).ReturnsForAnyArgs(option);
        await _vm.PrepareForEditAsync(MakeEntry(), June);
        _vm.Amount = 900m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Amount == 900m), Arg.Any<IReadOnlyList<int>?>(), 2026, 6, scope);
    }

    [Fact]
    public async Task Save_EditingAmountCancelled_SavesNothing()
    {
        _alertService.ChooseAsync(default!, default!, default!).ReturnsForAnyArgs((string?)null);
        var saved = false;
        _vm.SetSaveCallback(_ => { saved = true; return Task.CompletedTask; });
        await _vm.PrepareForEditAsync(MakeEntry(), June);
        _vm.Amount = 900m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.DidNotReceiveWithAnyArgs().SaveEntryAsync(default!, default);
        await _service.DidNotReceiveWithAnyArgs().SaveEntryAsync(default!, default, default, default, default);
        saved.Should().BeFalse();
    }

    [Fact]
    public async Task Save_EditingAmountOfOneTime_DoesNotAskAndChangesEveryMonth()
    {
        var entry = MakeEntry();
        entry.Recurrence = RecurrenceType.OneTime;
        await _vm.PrepareForEditAsync(entry, June);
        _vm.Amount = 900m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _alertService.DidNotReceiveWithAnyArgs().ChooseAsync(default!, default!, default!);
        await _service.Received(1).SaveEntryAsync(Arg.Any<FinancialEntry>(), Arg.Any<IReadOnlyList<int>?>(), 2026, 6, AmountChangeScope.All);
    }

    [Fact]
    public async Task Save_EditingWithoutChangingTheMonthAmount_KeepsTheTemplateAmountWithoutAsking()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), June, monthAmount: 950m);
        _vm.Description = "Aluguel";

        await _vm.SaveCommand.ExecuteAsync(null);

        await _alertService.DidNotReceiveWithAnyArgs().ChooseAsync(default!, default!, default!);
        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Amount == 800m && e.Description == "Aluguel"), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Current installment ---

    [Fact]
    public void CurrentInstallment_NewInstallments_IsShown()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;

        _vm.ShowsCurrentInstallment.Should().BeTrue();
    }

    [Fact]
    public async Task CurrentInstallment_EditingInstallments_IsHidden()
    {
        var entry = MakeEntry();
        entry.Recurrence = RecurrenceType.Installments;
        entry.TotalInstallments = 10;

        await _vm.PrepareForEditAsync(entry);

        _vm.ShowsCurrentInstallment.Should().BeFalse();
    }

    [Fact]
    public void CurrentInstallment_OtherRecurrence_IsHiddenAndCleared()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.CurrentInstallment = 3;

        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        _vm.ShowsCurrentInstallment.Should().BeFalse();
        _vm.CurrentInstallment.Should().BeNull();
    }

    [Fact]
    public async Task Save_CurrentInstallment_StartsThePurchaseThatManyMonthsEarlier()
    {
        await _vm.PrepareAsync(June);
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 10;
        _vm.CurrentInstallment = 3;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(
            Arg.Is<FinancialEntry>(e => e.StartDate == new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local) && e.TotalInstallments == 10),
            Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task Save_NoCurrentInstallment_StartsInTheMonthItIsAddedIn()
    {
        await _vm.PrepareAsync(June);
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 10;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.StartDate == June), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public void FirstInstallmentMonth_CurrentInstallmentAboveOne_IsThatManyMonthsEarlier()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 10;
        _vm.CurrentInstallment = 5;

        _vm.FirstInstallmentMonth.Should().Be(new DateTime(2025, 12, 1));
        _vm.CurrentInstallmentHint.Should().StartWith("A 1ª parcela foi em ");
    }

    [Fact]
    public void FirstInstallmentMonth_FirstInstallment_IsNull()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.CurrentInstallment = 1;

        _vm.FirstInstallmentMonth.Should().BeNull();
        _vm.CurrentInstallmentHint.Should().Be("A parcela que cai neste mês. Deixe vazio se a compra começa agora.");
    }

    [Theory]
    [InlineData(11)]
    [InlineData(0)]
    public void SaveCommand_CurrentInstallmentOutOfRange_CannotExecute(int current)
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 10;
        _vm.CurrentInstallment = current;

        _vm.SaveCommand.CanExecute(null).Should().BeFalse();
        _vm.CurrentInstallmentHint.Should().Be("A parcela atual não pode passar do nº de parcelas.");
    }

    [Fact]
    public void SaveCommand_CurrentInstallmentWithinTotal_CanExecute()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 10;
        _vm.CurrentInstallment = 10;

        _vm.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    // --- ToggleCategory ---

    [Fact]
    public void ToggleCategory_FirstPicked_IsTheMainOne()
    {
        ToggleCategory(Education);
        ToggleCategory(Housing);

        ChipOf(Education).IsMain.Should().BeTrue();
        ChipOf(Housing).IsMain.Should().BeFalse();
        ChipOf(Housing).Position.Should().Be(2);
        _vm.ShowsMainCategoryHint.Should().BeTrue();
        _vm.MainCategoryHint.Should().Contain("🎓 Educação");
    }

    [Fact]
    public void ToggleCategory_MainOneUnpicked_NextOneBecomesMain()
    {
        ToggleCategory(Education);
        ToggleCategory(Housing);

        ToggleCategory(Education);

        _vm.SelectedCategoryIds.Should().Equal(Housing.Id);
        ChipOf(Education).IsSelected.Should().BeFalse();
        ChipOf(Housing).IsMain.Should().BeTrue();
    }

    [Fact]
    public void ToggleCategory_SingleCategory_ShowsNoMainCategoryHint()
    {
        ToggleCategory(Housing);

        _vm.ShowsMainCategoryHint.Should().BeFalse();
        _vm.MainCategoryHint.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveCommand_PassesInstallmentsCount()
    {
        _vm.SelectedRecurrence = RecurrenceType.Installments;
        _vm.TotalInstallments = 6;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e =>
            e.Recurrence == RecurrenceType.Installments &&
            e.TotalInstallments == 6), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_InvokesOnSavedCallbackAfterSave()
    {
        FinancialEntry? captured = null;
        _vm.SetSaveCallback(e => { captured = e; return Task.CompletedTask; });
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        captured.Should().NotBeNull();
    }

    [Fact]
    public async Task SaveCommand_WhileCallbackRuns_CannotSaveAgain()
    {
        var closing = new TaskCompletionSource();
        _vm.SetSaveCallback(_ => closing.Task);
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        var save = _vm.SaveCommand.ExecuteAsync(null);

        _vm.SaveCommand.CanExecute(null).Should().BeFalse("a second tap while the page closes would save the entry twice");
        closing.SetResult();
        await save;
        await _service.Received(1).SaveEntryAsync(Arg.Any<FinancialEntry>(), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_WithEditingEntry_PassesNonZeroIdToService()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry);

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Id == entry.Id), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Estimated amount ---

    [Fact]
    public async Task Prepare_ResetsIsEstimated()
    {
        _vm.IsEstimated = true;

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.IsEstimated.Should().BeFalse();
    }

    [Fact]
    public async Task PrepareForEdit_EstimatedEntry_PrefillsIsEstimated()
    {
        var entry = MakeEntry();
        entry.IsEstimated = true;

        await _vm.PrepareForEditAsync(entry);

        _vm.IsEstimated.Should().BeTrue();
    }

    [Fact]
    public async Task SaveCommand_WithIsEstimated_PassesItToService()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.IsEstimated = true;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.IsEstimated), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Due date ---

    [Fact]
    public void DueDays_OfferNoDueDayThenEveryDayOfTheMonth()
    {
        _vm.DueDays.Should().Equal([AddEntryViewModel.NoDueDay, .. Enumerable.Range(1, 31)]);
    }

    [Fact]
    public async Task Prepare_ResetsDueDay()
    {
        _vm.SelectedDueDay = 10;

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.SelectedDueDay.Should().Be(AddEntryViewModel.NoDueDay);
    }

    [Fact]
    public async Task PrepareForEdit_EntryWithDueDay_PrefillsDueDay()
    {
        var entry = MakeEntry();
        entry.DueDay = 10;

        await _vm.PrepareForEditAsync(entry);

        _vm.SelectedDueDay.Should().Be(10);
    }

    [Fact]
    public async Task PrepareForEdit_EntryWithoutDueDay_SelectsNoDueDay()
    {
        _vm.SelectedDueDay = 10;

        await _vm.PrepareForEditAsync(MakeEntry());

        _vm.SelectedDueDay.Should().Be(AddEntryViewModel.NoDueDay);
    }

    [Fact]
    public async Task SaveCommand_WithDueDay_PassesItToService()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.SelectedDueDay = 10;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.DueDay == 10), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_NoDueDay_SavesNullDueDay()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.DueDay == null), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_EditClearsDueDay_SavesNullDueDay()
    {
        var entry = MakeEntry();
        entry.DueDay = 10;
        await _vm.PrepareForEditAsync(entry);

        _vm.SelectedDueDay = AddEntryViewModel.NoDueDay;
        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.Id == entry.Id && e.DueDay == null), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Credit card bill ---

    [Fact]
    public void IsOnCreditCardBill_OutcomePaidWithCreditCard_IsTrue()
    {
        _vm.SelectedPaymentSource = Card;

        _vm.IsOnCreditCardBill.Should().BeTrue();
    }

    [Fact]
    public void IsOnCreditCardBill_OutcomePaidWithBankAccount_IsFalse()
    {
        _vm.SelectedPaymentSource = Checking;

        _vm.IsOnCreditCardBill.Should().BeFalse();
    }

    [Fact]
    public void IsOnCreditCardBill_IncomeReceivedOnCreditCard_IsFalse()
    {
        _vm.SelectedPaymentSource = Card;

        _vm.SelectIncomeCommand.Execute(null);

        _vm.IsOnCreditCardBill.Should().BeFalse();
    }

    [Fact]
    public void SelectedPaymentSource_Changed_RaisesIsOnCreditCardBillChanged()
    {
        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _vm.SelectedPaymentSource = Card;

        changed.Should().Contain([nameof(AddEntryViewModel.IsOnCreditCardBill), nameof(AddEntryViewModel.CreditCardBillDueHint)]);
    }

    [Fact]
    public void EntryType_Changed_RaisesIsOnCreditCardBillChanged()
    {
        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _vm.SelectIncomeCommand.Execute(null);

        changed.Should().Contain(nameof(AddEntryViewModel.IsOnCreditCardBill));
    }

    [Fact]
    public void CreditCardBillDueHint_CardWithBillDueDay_ShowsTheDay()
    {
        _vm.SelectedPaymentSource = new PaymentSource { Id = 5, Name = "Visa", Type = PaymentSourceType.CreditCard, BillDueDay = 10 };

        _vm.CreditCardBillDueHint.Should().Be("Vence com a fatura do cartão de crédito (dia 10)");
    }

    [Fact]
    public void CreditCardBillDueHint_CardWithoutBillDueDay_OmitsTheDay()
    {
        _vm.SelectedPaymentSource = Card;

        _vm.CreditCardBillDueHint.Should().Be("Vence com a fatura do cartão de crédito");
    }

    [Fact]
    public async Task SaveCommand_OutcomeOnCreditCard_SavesNullDueDay()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.SelectedDueDay = 10;
        _vm.SelectedPaymentSource = Card;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.DueDay == null && e.PaymentSourceId == Card.Id), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_IncomeOnCreditCard_KeepsDueDay()
    {
        _vm.SelectIncomeCommand.Execute(null);
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.SelectedDueDay = 10;
        _vm.SelectedPaymentSource = Card;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.DueDay == 10), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_OutcomeOnCreditCard_SavesNeitherEstimatedNorPartialPayment()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.IsEstimated = true;
        _vm.AllowsPartialPayment = true;
        _vm.SelectedPaymentSource = Card;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => !e.IsEstimated && !e.AllowsPartialPayment), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_IncomeOnCreditCard_KeepsEstimatedAndPartialPayment()
    {
        _vm.SelectIncomeCommand.Execute(null);
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.IsEstimated = true;
        _vm.AllowsPartialPayment = true;
        _vm.SelectedPaymentSource = Card;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.IsEstimated && e.AllowsPartialPayment), Arg.Any<IReadOnlyList<int>?>());
    }

    // --- Partial payment flag ---

    [Fact]
    public async Task Prepare_ResetsAllowsPartialPayment()
    {
        _vm.AllowsPartialPayment = true;

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.AllowsPartialPayment.Should().BeFalse();
    }

    [Fact]
    public async Task PrepareForEdit_PartialPaymentEntry_PrefillsAllowsPartialPayment()
    {
        var entry = MakeEntry();
        entry.AllowsPartialPayment = true;

        await _vm.PrepareForEditAsync(entry);

        _vm.AllowsPartialPayment.Should().BeTrue();
    }

    [Fact]
    public async Task SaveCommand_WithAllowsPartialPayment_PassesItToService()
    {
        _vm.SelectedRecurrence = RecurrenceType.Recurrent;
        _vm.AllowsPartialPayment = true;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.AllowsPartialPayment), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public void PartialPaymentLabel_FollowsEntryType()
    {
        _vm.PartialPaymentLabel.Should().Be("Pagamento parcial");

        _vm.EntryType = FinancialEntryType.Income;

        _vm.PartialPaymentLabel.Should().Be("Recebimento parcial");
    }

    [Fact]
    public void ShowsPaidAmount_NewEntry_IsFalseEvenWhenFlagged()
    {
        _vm.AllowsPartialPayment = true;

        _vm.ShowsPaidAmount.Should().BeFalse();
    }

    [Fact]
    public async Task ShowsPaidAmount_EditingWithoutFlag_IsFalse()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), June, 800m);

        _vm.ShowsPaidAmount.Should().BeFalse();
    }

    [Fact]
    public async Task ShowsPaidAmount_EditingFlaggedEntry_IsTrue()
    {
        var entry = MakeEntry();
        entry.AllowsPartialPayment = true;

        await _vm.PrepareForEditAsync(entry, June);

        _vm.ShowsPaidAmount.Should().BeTrue();
    }

    [Fact]
    public async Task ShowsPaidAmount_TogglingFlagWhileEditing_RaisesPropertyChanged()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), June);
        var raised = new List<string?>();
        _vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        _vm.AllowsPartialPayment = true;

        _vm.ShowsPaidAmount.Should().BeTrue();
        raised.Should().Contain(nameof(AddEntryViewModel.ShowsPaidAmount));
    }

    [Fact]
    public async Task ShowsPaidAmount_FlagOffWithRecordedPayments_IsTrueSoTheyCanBeRemoved()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }
        ]);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 100m);

        _vm.ShowsPaidAmount.Should().BeTrue();
    }

    [Fact]
    public async Task ShowsPaidAmount_FlaggedEntryMovedToCreditCard_IsFalse()
    {
        var entry = MakeEntry();
        entry.AllowsPartialPayment = true;
        await _vm.PrepareForEditAsync(entry, June);
        var raised = new List<string?>();
        _vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        _vm.SelectedPaymentSource = Card;

        _vm.ShowsPaidAmount.Should().BeFalse();
        raised.Should().Contain(nameof(AddEntryViewModel.ShowsPaidAmount));
    }

    [Fact]
    public async Task ShowsPaidAmount_CreditCardEntryWithRecordedPayments_IsTrueSoTheyCanBeRemoved()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }
        ]);
        var entry = MakeEntry();
        entry.PaymentSourceId = Card.Id;

        await _vm.PrepareForEditAsync(entry, June, 100m);

        _vm.ShowsPaidAmount.Should().BeTrue();
    }

    // --- Paid amount ---

    [Fact]
    public async Task PrepareForEdit_WithPaidAmount_PrefillsIt()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local), 300m);

        _vm.PaidAmount.Should().Be(300m);
    }

    [Fact]
    public async Task Prepare_ResetsPaidAmount()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local), 300m);

        await _vm.PrepareAsync(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Local));

        _vm.PaidAmount.Should().Be(0m);
    }

    [Theory]
    [InlineData(FinancialEntryType.Outcome, "Valor já pago neste mês")]
    [InlineData(FinancialEntryType.Income, "Valor já recebido neste mês")]
    public void PaidAmountLabel_DependsOnEntryType(FinancialEntryType type, string expected)
    {
        _vm.EntryType = type;

        _vm.PaidAmountLabel.Should().Be(expected);
    }

    [Fact]
    public void EntryType_WhenChanged_RaisesPropertyChangedForPaidAmountLabel()
    {
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.EntryType = FinancialEntryType.Income;

        notified.Should().Contain(nameof(AddEntryViewModel.PaidAmountLabel));
    }

    [Fact]
    public async Task SaveCommand_EditingWithChangedPaidAmount_SetsItForTheOpenedMonth()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local), 0m);
        _vm.PaidAmount = 250m;

        await _vm.SaveCommand.ExecuteAsync(null);

        Received.InOrder(() =>
        {
            _service.SaveEntryAsync(Arg.Any<FinancialEntry>(), Arg.Any<IReadOnlyList<int>?>());
            _service.SetPaidAmountAsync(entry.Id, 2026, 6, 250m);
        });
    }

    [Fact]
    public async Task SaveCommand_EditingWithClearedPaidAmount_SetsZero()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local), 250m);
        _vm.PaidAmount = 0m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SetPaidAmountAsync(entry.Id, 2026, 6, 0m);
    }

    [Fact]
    public async Task SaveCommand_EditingWithUnchangedPaidAmount_DoesNotSetIt()
    {
        await _vm.PrepareForEditAsync(MakeEntry(), new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Local), 250m);
        _vm.Amount = 900m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.DidNotReceive().SetPaidAmountAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<decimal>());
    }

    [Fact]
    public async Task SaveCommand_EditingWithoutMonth_SetsPaidAmountForStartMonth()
    {
        var entry = MakeEntry();
        await _vm.PrepareForEditAsync(entry);
        _vm.PaidAmount = 100m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SetPaidAmountAsync(entry.Id, 2026, 4, 100m);
    }

    [Fact]
    public async Task SaveCommand_NewEntry_DoesNotSetPaidAmount()
    {
        _vm.SelectedRecurrence = RecurrenceType.OneTime;
        _vm.PaidAmount = 100m;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.DidNotReceive().SetPaidAmountAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<decimal>());
    }

    // --- Payments ---

    [Fact]
    public async Task PrepareForEdit_RecordedPayments_ListsThoseOfTheOpenedMonth()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth, Description = "Groceries" },
            new FinancialPayment { Id = 2, Amount = 50m, Date = JuneTenth.AddDays(2) }
        ]);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 150m);

        _vm.HasPayments.Should().BeTrue();
        _vm.Payments.Should().Equal(
            new PaymentItem(1, 100m, JuneTenth, "Groceries"),
            new PaymentItem(2, 50m, JuneTenth.AddDays(2), string.Empty));
        _vm.Payments[0].HasDescription.Should().BeTrue();
        _vm.Payments[1].HasDescription.Should().BeFalse();
    }

    [Fact]
    public async Task PrepareForEdit_NoRecordedPayments_HasNoPayments()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([]);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 0m);

        _vm.HasPayments.Should().BeFalse();
    }

    [Fact]
    public async Task Prepare_AfterEditingWithPayments_ClearsPayments()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 100m);

        await _vm.PrepareAsync(June);

        _vm.Payments.Should().BeEmpty();
    }

    [Theory]
    [InlineData(FinancialEntryType.Outcome, "Pagamentos neste mês")]
    [InlineData(FinancialEntryType.Income, "Recebimentos neste mês")]
    public void PaymentsHeader_DependsOnEntryType(FinancialEntryType type, string expected)
    {
        _vm.EntryType = type;

        _vm.PaymentsHeader.Should().Be(expected);
    }

    [Fact]
    public async Task DeletePaymentCommand_RemovesItFromListAndPaidAmountWithoutSaving()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth },
            new FinancialPayment { Id = 2, Amount = 50m, Date = JuneTenth }
        ]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 150m);

        _vm.DeletePaymentCommand.Execute(_vm.Payments[1]);

        _vm.Payments.Should().ContainSingle().Which.Id.Should().Be(1);
        _vm.PaidAmount.Should().Be(100m);
        await _service.DidNotReceive().DeletePaymentAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task DeletePaymentCommand_MoreThanPaidAmount_ClampsPaidAmountAtZero()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([new FinancialPayment { Id = 1, Amount = 300m, Date = JuneTenth }]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 250m);

        _vm.DeletePaymentCommand.Execute(_vm.Payments[0]);

        _vm.PaidAmount.Should().Be(0m);
    }

    [Fact]
    public async Task SaveCommand_AfterDeletingPayment_DeletesItWithoutSettingPaidAmount()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth },
            new FinancialPayment { Id = 2, Amount = 50m, Date = JuneTenth }
        ]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 150m);
        _vm.DeletePaymentCommand.Execute(_vm.Payments[1]);

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).DeletePaymentAsync(2);
        await _service.DidNotReceive().DeletePaymentAsync(1);
        await _service.DidNotReceive().SetPaidAmountAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<decimal>());
    }

    [Fact]
    public async Task SaveCommand_AfterDeletingPaymentAndChangingPaidAmount_DeletesThenSetsNewAmount()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 300m);
        _vm.DeletePaymentCommand.Execute(_vm.Payments[0]);
        _vm.PaidAmount = 250m;

        await _vm.SaveCommand.ExecuteAsync(null);

        Received.InOrder(() =>
        {
            _service.DeletePaymentAsync(1);
            _service.SetPaidAmountAsync(42, 2026, 6, 250m);
        });
    }

    [Fact]
    public async Task PrepareForEdit_AfterUnsavedDeletion_ForgetsIt()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 100m);
        _vm.DeletePaymentCommand.Execute(_vm.Payments[0]);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 100m);
        await _vm.SaveCommand.ExecuteAsync(null);

        _vm.Payments.Should().ContainSingle();
        await _service.DidNotReceive().DeletePaymentAsync(Arg.Any<int>());
    }

    // --- Payment source ---

    [Fact]
    public void Prepare_LoadsPaymentSourcesWithoutSelection()
    {
        _vm.PaymentSources.Should().Equal(Checking, Card);
        _vm.SelectedPaymentSource.Should().BeNull();
    }

    [Fact]
    public void PaymentSourceOptions_StartOnChoosingLater_WhichLeavesTheEntryWithoutOne()
    {
        _vm.PaymentSourceOptions.Should().Equal(AddEntryViewModel.ChooseLaterOption, Checking, Card);
        _vm.SelectedPaymentSourceOption.Should().BeSameAs(AddEntryViewModel.ChooseLaterOption);
        _vm.ShowsChooseSourceLaterHint.Should().BeTrue();

        _vm.SelectedPaymentSourceOption = Checking;
        _vm.SelectedPaymentSource.Should().BeSameAs(Checking);
        _vm.ShowsChooseSourceLaterHint.Should().BeFalse();

        _vm.SelectedPaymentSourceOption = AddEntryViewModel.ChooseLaterOption;
        _vm.SelectedPaymentSource.Should().BeNull();
    }

    [Fact]
    public async Task PrepareForEdit_PaymentsWithDifferentAccounts_NamesEachOne()
    {
        _service.GetPaymentsAsync(42, 2026, 6).Returns([
            new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth, PaymentSourceId = Checking.Id },
            new FinancialPayment { Id = 2, Amount = 50m, Date = JuneTenth, PaymentSourceId = Card.Id },
            new FinancialPayment { Id = 3, Amount = 5m, Date = JuneTenth }
        ]);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 155m);

        _vm.Payments.Select(p => p.SourceLabel).Should().Equal($"🏦 {Checking.Name}", $"💳 {Card.Name}", null);
        _vm.ShowsNoPaymentsHint.Should().BeFalse();
    }

    [Fact]
    public async Task PrepareForEdit_SettledWithAnAccount_SaysWhichOnePaidTheRest()
    {
        _service.GetSettlementSourceIdAsync(42, 2026, 6).Returns(Checking.Id);

        await _vm.PrepareForEditAsync(MakeEntry(), June, 150m);
        _vm.SettlementNote.Should().Contain($"🏦 {Checking.Name}").And.NotContain("Restante");
        _vm.ShowsMonthPayments.Should().BeTrue();

        _service.GetPaymentsAsync(42, 2026, 6).Returns([new FinancialPayment { Id = 1, Amount = 100m, Date = JuneTenth }]);
        await _vm.PrepareForEditAsync(MakeEntry(), June, 150m);
        _vm.SettlementNote.Should().Contain("Restante").And.Contain("50,00").And.Contain($"🏦 {Checking.Name}");
    }

    [Fact]
    public async Task Prepare_CalledTwice_DoesNotDuplicatePaymentSources()
    {
        await _vm.PrepareAsync(June);

        _vm.PaymentSources.Should().HaveCount(2);
    }

    [Fact]
    public async Task Prepare_AfterSelectingPaymentSource_ClearsSelection()
    {
        _vm.SelectedPaymentSource = Card;

        await _vm.PrepareAsync(June);

        _vm.SelectedPaymentSource.Should().BeNull();
    }

    [Fact]
    public void HasPaymentSources_WithSources_IsTrue()
    {
        _vm.HasPaymentSources.Should().BeTrue();
    }

    [Fact]
    public async Task HasPaymentSources_WithoutSources_IsFalse()
    {
        _paymentSourceService.GetAllAsync().Returns(Task.FromResult<IReadOnlyList<PaymentSource>>([]));
        using var monitor = _vm.Monitor();

        await _vm.PrepareAsync(June);

        _vm.HasPaymentSources.Should().BeFalse();
        monitor.Should().RaisePropertyChangeFor(vm => vm.HasPaymentSources);
    }

    [Fact]
    public void ShowsCreditCardChoiceHint_OutcomeWithCardAvailable_IsTrue()
    {
        _vm.ShowsCreditCardChoiceHint.Should().BeTrue();
    }

    [Fact]
    public void ShowsCreditCardChoiceHint_CardSelected_IsFalse()
    {
        _vm.SelectedPaymentSource = Card;

        _vm.ShowsCreditCardChoiceHint.Should().BeFalse();
    }

    [Fact]
    public void ShowsCreditCardChoiceHint_Income_IsFalse()
    {
        _vm.SelectIncomeCommand.Execute(null);

        _vm.ShowsCreditCardChoiceHint.Should().BeFalse();
    }

    [Fact]
    public async Task ShowsCreditCardChoiceHint_NoCreditCard_IsFalse()
    {
        _paymentSourceService.GetAllAsync().Returns(Task.FromResult<IReadOnlyList<PaymentSource>>([Checking]));

        await _vm.PrepareAsync(June);

        _vm.ShowsCreditCardChoiceHint.Should().BeFalse();
    }

    [Fact]
    public void PaymentSources_DoNotDependOnEntryType()
    {
        _vm.SelectIncomeCommand.Execute(null);

        _vm.PaymentSources.Should().Equal(Checking, Card);
    }

    [Fact]
    public async Task PrepareForEdit_SelectsEntryPaymentSource()
    {
        var entry = MakeEntry();
        entry.PaymentSourceId = Card.Id;

        await _vm.PrepareForEditAsync(entry);

        _vm.SelectedPaymentSource.Should().BeSameAs(Card);
    }

    [Fact]
    public async Task PrepareForEdit_EntryWithoutPaymentSource_SelectsNone()
    {
        _vm.SelectedPaymentSource = Card;

        await _vm.PrepareForEditAsync(MakeEntry());

        _vm.SelectedPaymentSource.Should().BeNull();
    }

    [Fact]
    public async Task SaveCommand_WithPaymentSource_PassesPaymentSourceId()
    {
        _vm.SelectedRecurrence = RecurrenceType.OneTime;
        _vm.SelectedPaymentSource = Card;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.PaymentSourceId == Card.Id), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public async Task SaveCommand_WithoutPaymentSource_PassesNullPaymentSourceId()
    {
        _vm.SelectedRecurrence = RecurrenceType.OneTime;

        await _vm.SaveCommand.ExecuteAsync(null);

        await _service.Received(1).SaveEntryAsync(Arg.Is<FinancialEntry>(e => e.PaymentSourceId == null), Arg.Any<IReadOnlyList<int>?>());
    }

    [Fact]
    public void PaymentSourceLabel_FollowsEntryType()
    {
        var notified = new List<string>();
        _vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        _vm.PaymentSourceLabel.Should().Be("Pago com");

        _vm.SelectIncomeCommand.Execute(null);

        _vm.PaymentSourceLabel.Should().Be("Recebido em");
        notified.Should().Contain(nameof(AddEntryViewModel.PaymentSourceLabel));
    }

    private IEnumerable<FinancialCategory> OfferedCategories() => _vm.Categories.Select(c => c.Category);

    private CategoryChip ChipOf(FinancialCategory category) => _vm.Categories.Single(c => c.Category.Id == category.Id);

    private void ToggleCategory(FinancialCategory category) => _vm.ToggleCategoryCommand.Execute(ChipOf(category));

    private static FinancialEntry MakeEntry() => new()
    {
        Id = 42,
        Description = "Rent",
        Amount = 800m,
        StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
        EntryType = FinancialEntryType.Outcome,
        Recurrence = RecurrenceType.Recurrent
    };

    // --- HelpFor ---

    [Fact]
    public void HelpFor_FollowsTheTypeAndRecurrencePicked()
    {
        _vm.SelectIncomeCommand.Execute(null);
        _vm.SelectedRecurrence = RecurrenceType.Installments;

        _vm.HelpFor(EntryField.PaymentSource).Title.Should().Be("Recebido em");
        _vm.HelpFor(EntryField.Amount).Title.Should().Be("Valor de cada parcela");
    }
}
