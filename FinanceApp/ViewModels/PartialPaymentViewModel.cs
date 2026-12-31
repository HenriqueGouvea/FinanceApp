using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceApp.Models;
using FinanceApp.Services;

namespace FinanceApp.ViewModels;

/// <summary>
/// Records a payment (e.g. today's supermarket bill) on top of what an entry already has paid in one month.
/// </summary>
public partial class PartialPaymentViewModel : ObservableObject
{
    private readonly IFinanceService _financeService;
    private readonly IWriteGuard _writeGuard;
    private Func<Task>? _onSaved;
    private int _entryId;
    private DateTime _month;

    [ObservableProperty] string description = string.Empty;
    [ObservableProperty] FinancialEntryType entryType;
    [ObservableProperty] string paymentDescription = string.Empty;
    [ObservableProperty] DateTime paymentDate = DateTime.Today;
    [ObservableProperty] DateTime minimumDate = DateTime.Today;
    [ObservableProperty] DateTime maximumDate = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NewPaidAmount))]
    [NotifyPropertyChangedFor(nameof(NewOverBudgetAmount))]
    [NotifyPropertyChangedFor(nameof(IsNewTotalOverBudget))]
    decimal paidAmount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NewOverBudgetAmount))]
    [NotifyPropertyChangedFor(nameof(IsNewTotalOverBudget))]
    decimal totalAmount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NewPaidAmount))]
    [NotifyPropertyChangedFor(nameof(NewOverBudgetAmount))]
    [NotifyPropertyChangedFor(nameof(IsNewTotalOverBudget))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    decimal amount;

    /// <summary>
    /// The account this payment is made with: each one can use a different account.
    /// </summary>
    public PaymentSourceChoice Source { get; }

    public bool IsIncome => EntryType == FinancialEntryType.Income;
    public string Title => IsIncome ? "Receber parcial" : "Pagar parcial";
    public string PaidAmountLabel => IsIncome ? "Já recebido" : "Já gasto";
    public string AmountLabel => IsIncome ? "Valor recebido agora" : "Valor gasto agora";
    public decimal NewPaidAmount => PaidAmount + Amount;
    public decimal NewOverBudgetAmount => Math.Max(0, NewPaidAmount - TotalAmount);
    public bool IsNewTotalOverBudget => NewOverBudgetAmount > 0;

    public PartialPaymentViewModel(IFinanceService financeService, IPaymentSourceService paymentSourceService, IWriteGuard writeGuard)
    {
        _financeService = financeService;
        _writeGuard = writeGuard;
        Source = new PaymentSourceChoice(paymentSourceService);
        Source.PropertyChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
    }

    partial void OnEntryTypeChanged(FinancialEntryType value)
    {
        OnPropertyChanged(nameof(IsIncome));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(PaidAmountLabel));
        OnPropertyChanged(nameof(AmountLabel));
    }

    /// <summary>
    /// The payment date defaults to today, kept within <paramref name="month"/> when another month is shown.
    /// The account defaults to the one last used for the entry, then to the entry's own.
    /// </summary>
    public async Task PrepareAsync(MonthlyEntryProjection projection, DateTime month, DateTime? today = null)
    {
        _entryId = projection.FinancialEntryId;
        _month = new DateTime(month.Year, month.Month, 1);
        Description = projection.Description;
        EntryType = projection.EntryType;
        PaidAmount = projection.PaidAmount;
        TotalAmount = projection.PlannedAmount ?? projection.EffectiveAmount;
        Amount = 0;
        PaymentDescription = string.Empty;
        MinimumDate = _month;
        MaximumDate = _month.AddMonths(1).AddDays(-1);
        var date = (today ?? DateTime.Today).Date;
        PaymentDate = date < MinimumDate ? MinimumDate : date > MaximumDate ? MaximumDate : date;
        await Source.LoadAsync(EntryType, await _financeService.GetLastPaymentSourceIdAsync(_entryId) ?? projection.PaymentSource?.Id);
    }

    public void SetSaveCallback(Func<Task> onSaved)
    {
        _onSaved = onSaved;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        var saved = await _writeGuard.TryAsync(() =>
            _financeService.AddPaymentAsync(_entryId, _month.Year, _month.Month, Amount, PaymentDate, PaymentDescription.Trim(), Source.PaymentSourceId));
        if (saved && _onSaved is not null)
            await _onSaved();
    }

    private bool CanSave() => Amount > 0 && Source.IsMade;
}
