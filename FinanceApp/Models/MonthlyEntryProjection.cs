namespace FinanceApp.Models;

/// <summary>
/// Represents a consolidated view of a financial entry for a specific month.
/// This is a non-persisted projection that merges the 'template' (FinancialEntry) with its potential 'physical override' (FinancialMonthlyEntry).
/// </summary>
/// <param name="FinancialEntryId">The ID of the parent template.</param>
/// <param name="FinancialMonthlyEntryId">The ID of the physical record in the database, or null if it's purely projected.</param>
/// <param name="Description">The display description of the entry.</param>
/// <param name="EffectiveAmount">The final value to be displayed (the template amount or the monthly override, raised to the paid amount when more was paid, or the amount confirmed when an estimated entry was paid).</param>
/// <param name="EntryType">Income or Outcome.</param>
/// <param name="Categories">The entry's categories in the order they were picked (the first is the main one), empty when uncategorized.</param>
/// <param name="Status">The current payment status (Pending, Paid, etc.).</param>
/// <param name="IsProjected">True if this occurrence exists only in memory; False if it has been persisted/modified in the DB.</param>
/// <param name="InstallmentLabel">Formatted string for installments (e.g., '02/10') or null for other types.</param>
/// <param name="InstallmentTotalAmount">Full amount of all installments (template amount × total installments), or null for other types.</param>
/// <param name="PaidAmount">Amount already paid (or received) in the month: the whole amount once paid, zero while pending.</param>
/// <param name="IsEstimated">True when the template amount is only an estimate.</param>
/// <param name="PlannedAmount">The month's amount before payments (the template amount or the monthly override), or null when equal to <paramref name="EffectiveAmount"/>.</param>
/// <param name="AllowsPartialPayment">True when the template accepts partial payments.</param>
/// <param name="DueDate">The day the entry falls due in the month, or null when it has no due date.</param>
/// <param name="PaymentSource">The account or card the entry is paid with (or received in), or null when not linked.</param>
/// <param name="BillPaymentAccount">For an outcome paid with a credit card, the bank account that pays the card's bill, or null when not set.</param>
/// <param name="PaidWith">The accounts, cards or vouchers picked for the month's payments, in the order first used; null when none was picked.</param>
public record MonthlyEntryProjection(
    int FinancialEntryId,
    int? FinancialMonthlyEntryId,
    string Description,
    decimal EffectiveAmount,
    FinancialEntryType EntryType,
    ValueList<FinancialCategory> Categories,
    FinancialMonthlyEntryStatus Status,
    bool IsProjected,
    string? InstallmentLabel,
    decimal? InstallmentTotalAmount,
    decimal PaidAmount = 0,
    bool IsEstimated = false,
    decimal? PlannedAmount = null,
    bool AllowsPartialPayment = false,
    DateTime? DueDate = null,
    PaymentSource? PaymentSource = null,
    PaymentSource? BillPaymentAccount = null,
    ValueList<PaymentSource>? PaidWith = null
)
{
    /// <summary>
    /// Every other row of its section (the 2nd, 4th...) is tinted, so rows are easier to tell apart.
    /// </summary>
    public bool IsAlternateRow { get; init; }

    /// <summary>
    /// The main category (the first one picked), shown as the row's icon, or null when uncategorized.
    /// </summary>
    public FinancialCategory? Category => Categories.Count > 0 ? Categories[0] : null;
    public bool HasCategory => Categories.Count > 0;
    public bool HasSeveralCategories => Categories.Count > 1;
    public string CategoryNames => string.Join(", ", Categories.Select(c => c.Name));
    /// <summary>
    /// The row's icon already shows a single category, so its details line only names them when there are several
    /// (or says "Sem categoria").
    /// </summary>
    public bool ShowsCategoriesInRow => Categories.Count != 1;
    public bool ShowsInstallmentTotalInRow => InstallmentTotalAmount is not null;

    // The details line joins its parts with " · ": each part brings the one before it, unless it is the first shown.
    public bool StatusNeedsSeparator => ShowsCategoriesInRow;
    public bool DueDateNeedsSeparator => ShowsCategoriesInRow;
    public bool InstallmentTotalNeedsSeparator => ShowsCategoriesInRow || IsPaid || ShowsDueDateInRow;
    public bool PaymentSourceNeedsSeparator => InstallmentTotalNeedsSeparator || ShowsInstallmentTotalInRow;

    public bool HasDueDate => DueDate is not null;
    public bool HasPaymentSource => PaymentSource is not null;
    /// <summary>
    /// The sources the row names: those the month was actually paid with, or else the entry's own.
    /// </summary>
    private IReadOnlyList<PaymentSource> RowPaymentSources =>
        PaidWith is { Count: > 0 } ? PaidWith : PaymentSource is not null ? [PaymentSource] : [];
    public string RowPaymentSourceNames => string.Join(", ", RowPaymentSources.Select(s => s.Name));
    /// <summary>
    /// The type (shown as an icon) of the first source the row names.
    /// </summary>
    public PaymentSourceType? RowPaymentSourceType => RowPaymentSources.Count > 0 ? RowPaymentSources[0].Type : null;
    /// <summary>
    /// An outcome paid with a credit card: it is grouped under the card's bill and falls due with it.
    /// </summary>
    public bool IsOnCreditCardBill => EntryType == FinancialEntryType.Outcome && PaymentSource?.Type == PaymentSourceType.CreditCard;
    /// <summary>
    /// Entries on a credit card bill don't repeat the due date: the bill row shows it.
    /// </summary>
    public bool ShowsDueDate => HasDueDate && !IsOnCreditCardBill;
    /// <summary>
    /// Falls due today and is still unpaid (or not fully received), so the row highlights it.
    /// </summary>
    public bool IsDueToday => DueDate?.Date == DateTime.Today && !IsPaid;
    public bool IsPaid => Status == FinancialMonthlyEntryStatus.Paid;
    public bool IsPartiallyPaid => Status == FinancialMonthlyEntryStatus.PartiallyPaid;
    public bool IsPending => Status == FinancialMonthlyEntryStatus.Pending;
    public decimal PendingAmount => Math.Max(0, EffectiveAmount - PaidAmount);
    /// <summary>
    /// How much more than planned was paid (or received) in the month, e.g. a supermarket bill above its estimate.
    /// </summary>
    public decimal OverBudgetAmount => Math.Max(0, PaidAmount - (PlannedAmount ?? EffectiveAmount));
    public bool IsOverBudget => OverBudgetAmount > 0;
    /// <summary>
    /// The row shows the amount paid so far under its price (above the planned amount it shows the struck planned amount instead).
    /// </summary>
    public bool ShowsPaidSoFar => IsPartiallyPaid && !IsOverBudget;
    public bool ShowsPaymentProgress => IsPartiallyPaid || IsOverBudget;
    /// <summary>
    /// The amount the row shows: while partially paid within the plan, what was paid so far ("R$ 450,00", with
    /// "de R$ 1.200,00" under it); otherwise the month's amount.
    /// </summary>
    public decimal ShownAmount => ShowsPaidSoFar ? PaidAmount : EffectiveAmount;
    /// <summary>
    /// The row shows the due date until the entry is paid: then "Pago"/"Recebido" takes its place.
    /// </summary>
    public bool ShowsDueDateInRow => ShowsDueDate && !IsPaid;
    /// <summary>
    /// Entries on a credit card bill don't repeat the card: they are listed under its bill.
    /// </summary>
    public bool ShowsPaymentSourceInRow => RowPaymentSources.Count > 0 && !IsOnCreditCardBill;
    public decimal PlannedOrEffectiveAmount => PlannedAmount ?? EffectiveAmount;
}
