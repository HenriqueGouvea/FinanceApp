namespace FinanceApp.Models;

/// <summary>
/// A single partial payment (or receipt) recorded against a month of an entry, e.g. one supermarket bill.
/// </summary>
public class FinancialPayment
{
    public int Id { get; set; }
    public int FinancialMonthlyEntryId { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    /// <summary>
    /// The account, card or voucher this payment was made with (or received in), or null when not given.
    /// </summary>
    public int? PaymentSourceId { get; set; }
}
