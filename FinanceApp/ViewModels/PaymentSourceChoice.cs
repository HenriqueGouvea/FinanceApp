using CommunityToolkit.Mvvm.ComponentModel;
using FinanceApp.Models;
using FinanceApp.Services;

namespace FinanceApp.ViewModels;

/// <summary>
/// "Pago com"/"Recebido em" in the payment popups: which account, card or voucher one payment was made with. The user
/// can also say they'd rather not tell, so choosing never blocks a payment.
/// </summary>
public partial class PaymentSourceChoice : ObservableObject
{
    public const string NotInformedName = "Não informar";

    private readonly IPaymentSourceService _paymentSourceService;

    /// <summary>
    /// The sources to pick from, after <see cref="NotInformedName"/> (id 0); empty when the user has none.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOptions))]
    [NotifyPropertyChangedFor(nameof(IsMade))]
    IReadOnlyList<PaymentSource> options = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PaymentSourceId))]
    [NotifyPropertyChangedFor(nameof(IsMade))]
    [NotifyPropertyChangedFor(nameof(IsCreditCard))]
    PaymentSource? selected;

    [ObservableProperty] string label = string.Empty;

    public PaymentSourceChoice(IPaymentSourceService paymentSourceService)
    {
        _paymentSourceService = paymentSourceService;
    }

    public bool HasOptions => Options.Count > 0;

    /// <summary>
    /// Nothing is left to choose: a source (or "Não informar") was picked, or there are none.
    /// </summary>
    public bool IsMade => !HasOptions || Selected is not null;

    public int? PaymentSourceId => Selected is { Id: not 0 } source ? source.Id : null;

    /// <summary>
    /// A payment made with a credit card is only noted on the entry: it isn't added to the card's bill.
    /// </summary>
    public bool IsCreditCard => Selected is { Id: not 0, Type: PaymentSourceType.CreditCard };

    /// <summary>
    /// Loads the sources, with <paramref name="preferredId"/> picked (or the only source, when there is just one).
    /// Incomes aren't received in a credit card.
    /// </summary>
    public async Task LoadAsync(FinancialEntryType entryType, int? preferredId)
    {
        var sources = (await _paymentSourceService.GetAllAsync())
            .Where(s => entryType == FinancialEntryType.Outcome || s.Type != PaymentSourceType.CreditCard)
            .ToList();

        Label = entryType == FinancialEntryType.Income ? "Recebido em" : "Pago com";
        Options = sources.Count > 0 ? [new PaymentSource { Name = NotInformedName }, .. sources] : [];
        Selected = sources.FirstOrDefault(s => s.Id == preferredId) ?? (sources.Count == 1 ? sources[0] : null);
    }
}
