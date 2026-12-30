namespace FinanceApp.UITests.Infrastructure;

// Black-box mirrors of the app's tables. Kept independent from the app's models on purpose,
// so a schema change that breaks stored data is caught here instead of being compiled away.

public class FinancialEntryRow
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Recurrence { get; set; }
    public int EntryType { get; set; }
    public int? TotalInstallments { get; set; }
    public int? PaymentSourceId { get; set; }
    public bool IsEstimated { get; set; }
    public bool AllowsPartialPayment { get; set; }
    public int? DueDay { get; set; }
}

public class FinancialMonthlyEntryRow
{
    public int Id { get; set; }
    public int FinancialEntryId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int Status { get; set; }
    public decimal? OverrideAmount { get; set; }
    public decimal? PaidAmount { get; set; }
    public bool IsCancelled { get; set; }
    public int? PaymentSourceId { get; set; }
}

public class FinancialPaymentRow
{
    public int Id { get; set; }
    public int FinancialMonthlyEntryId { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? PaymentSourceId { get; set; }
}

public class FinancialCategoryRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int EntryType { get; set; }
}

public class FinancialCategoryEntryRow
{
    public int Id { get; set; }
    public int FinancialEntryId { get; set; }
    public int FinancialCategoryId { get; set; }
    public int Position { get; set; }
}

public class PaymentSourceRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
    public decimal Balance { get; set; }
    public int? BillDueDay { get; set; }
    public int? BillPaymentSourceId { get; set; }
}

public class SetupLinkRow
{
    public int Id { get; set; }
    public string Row { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public int FinancialEntryId { get; set; }
}
