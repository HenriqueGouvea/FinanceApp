using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceApp.Converters;
using FinanceApp.Models;
using FinanceApp.Services;

namespace FinanceApp.ViewModels;

/// <summary>
/// What "Pagar"/"Receber" still needs to know before settling a month: the actual amount of an estimated entry, and the
/// account of an entry that has none.
/// </summary>
public partial class PayEntryViewModel : ObservableObject
{
    private readonly IFinanceService _financeService;
    private readonly IWriteGuard _writeGuard;
    private Func<Task>? _onSaved;
    private int _entryId;
    private DateTime _month;
    private bool _hasOwnSource;

    [ObservableProperty] string description = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIncome))]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(AmountLabel))]
    [NotifyPropertyChangedFor(nameof(AmountHint))]
    FinancialEntryType entryType;

    /// <summary>
    /// The entry is estimated, so its amount is confirmed when paying it.
    /// </summary>
    [ObservableProperty] bool asksAmount;

    /// <summary>
    /// What the month cost in the end, what was already paid included.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsksSource))]
    [NotifyPropertyChangedFor(nameof(IsBelowPaidAmount))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    decimal amount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsksSource))]
    [NotifyPropertyChangedFor(nameof(IsBelowPaidAmount))]
    [NotifyPropertyChangedFor(nameof(AmountHint))]
    [NotifyPropertyChangedFor(nameof(AmountLabel))]
    decimal paidAmount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AmountHint))]
    decimal plannedAmount;

    public PaymentSourceChoice Source { get; }

    public bool IsIncome => EntryType == FinancialEntryType.Income;
    public string Title => IsIncome ? "Receber" : "Pagar";
    public string AmountLabel => (IsIncome, PaidAmount > 0) switch
    {
        (false, false) => "Valor pago",
        (false, true) => "Total pago no mês",
        (true, false) => "Valor recebido",
        (true, true) => "Total recebido no mês"
    };

    public string AmountHint
    {
        get
        {
            var hint = $"O valor estimado é {MoneyConverter.Format(PlannedAmount)}. Corrija se veio diferente: muda só este mês.";
            return PaidAmount > 0
                ? $"{hint} Já {(IsIncome ? "recebido" : "pago")}: {MoneyConverter.Format(PaidAmount)}."
                : hint;
        }
    }

    /// <summary>
    /// The entry has no account of its own, the user has some to pick from, and there is something left to pay.
    /// </summary>
    public bool AsksSource => !_hasOwnSource && Source.HasOptions && Amount > PaidAmount;

    public bool IsBelowPaidAmount => Amount < PaidAmount;

    public PayEntryViewModel(IFinanceService financeService, IPaymentSourceService paymentSourceService, IWriteGuard writeGuard)
    {
        _financeService = financeService;
        _writeGuard = writeGuard;
        Source = new PaymentSourceChoice(paymentSourceService);
        Source.PropertyChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Returns false when there is nothing to ask, so the entry can be paid right away.
    /// </summary>
    public async Task<bool> PrepareAsync(MonthlyEntryProjection projection, DateTime month)
    {
        _entryId = projection.FinancialEntryId;
        _month = new DateTime(month.Year, month.Month, 1);
        _hasOwnSource = projection.HasPaymentSource;
        Description = projection.Description;
        EntryType = projection.EntryType;
        AsksAmount = projection.IsEstimated;
        PaidAmount = projection.PaidAmount;
        PlannedAmount = projection.PlannedOrEffectiveAmount;
        Amount = projection.EffectiveAmount;

        if (!_hasOwnSource)
            await Source.LoadAsync(EntryType, await _financeService.GetLastPaymentSourceIdAsync(_entryId));
        OnPropertyChanged(nameof(AsksSource));
        SaveCommand.NotifyCanExecuteChanged();

        return AsksAmount || AsksSource;
    }

    public void SetSaveCallback(Func<Task> onSaved)
    {
        _onSaved = onSaved;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        var saved = await _writeGuard.TryAsync(() => _financeService.PayEntryAsync(
            _entryId, _month.Year, _month.Month, AsksAmount ? Amount : null, AsksSource ? Source.PaymentSourceId : null));
        if (saved && _onSaved is not null)
            await _onSaved();
    }

    private bool CanSave() => Amount > 0 && !IsBelowPaidAmount && (!AsksSource || Source.IsMade);
}
