using FinanceApp.Converters;
using FinanceApp.Models;

namespace FinanceApp.ViewModels;

/// <summary>
/// A recorded payment as listed on the entry page.
/// </summary>
public record PaymentItem(int Id, decimal Amount, DateTime Date, string Description)
{
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>
    /// The account, card or voucher the payment was made with (e.g. "🏦 Nubank"), or null when not given.
    /// </summary>
    public string? SourceLabel { get; init; }

    public bool HasSource => SourceLabel is not null;

    public static PaymentItem From(FinancialPayment payment, PaymentSource? source = null) =>
        new(payment.Id, payment.Amount, payment.Date, payment.Description) { SourceLabel = LabelOf(source) };

    public static string? LabelOf(PaymentSource? source) =>
        source is null ? null : $"{PaymentSourceTypeToIconConverter.IconOf(source.Type)} {source.Name}";
}
