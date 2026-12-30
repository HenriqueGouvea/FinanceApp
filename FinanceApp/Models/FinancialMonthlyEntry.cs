namespace FinanceApp.Models;

public class FinancialMonthlyEntry
{
    public int Id { get; set; }
    public int FinancialEntryId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public FinancialMonthlyEntryStatus Status { get; set; }
    public decimal? OverrideAmount { get; set; }
    /// <summary>
    /// Amount already paid (or received) in the month, for entries settled progressively (e.g. supermarket).
    /// </summary>
    public decimal? PaidAmount { get; set; }
    /// <summary>
    /// The account, card or voucher picked when the month was settled ("Pagar"), for an entry that has none of its own.
    /// Null when the entry's own source was used, or none was given.
    /// </summary>
    public int? PaymentSourceId { get; set; }
    public bool IsCancelled { get; set; }
}
