using FinanceApp.Models;

namespace FinanceApp.Services;

public interface IFinanceService
{
    Task<IEnumerable<MonthlyEntryProjection>> GetMergedEntriesForMonthAsync(int year, int month);

    Task<FinancialEntry?> GetEntryByIdAsync(int id);

    /// <summary>
    /// The ids of the entry's categories in the order they were picked: the first is the main one.
    /// </summary>
    Task<IReadOnlyList<int>> GetEntryCategoryIdsAsync(int entryId);

    /// <summary>
    /// Saves the entry and, when <paramref name="categoryIds"/> is given, replaces its categories with them, in their
    /// order (the first is the main one, an empty list leaves it uncategorized). Null keeps the categories it has.
    /// </summary>
    Task SaveEntryAsync(FinancialEntry entry, IReadOnlyList<int>? categoryIds = null);

    /// <summary>
    /// Saves an edited entry whose amount changed in the month (<paramref name="year"/>, <paramref name="month"/>),
    /// with <paramref name="entry"/>'s amount applied to <paramref name="scope"/>: that month only (its own amount, the
    /// others keep the stored one), that month and the ones after it (earlier months keep the amount they had), or
    /// every month (amounts set for a single month are dropped). Its other fields apply to every month, as in
    /// <see cref="SaveEntryAsync"/>.
    /// </summary>
    Task SaveEntryAsync(FinancialEntry entry, IReadOnlyList<int>? categoryIds, int year, int month, AmountChangeScope scope);

    /// <summary>
    /// The month's incomes and outcomes added up by category (uncategorized ones under a null category), incomes
    /// first and the largest first, plus the month's totals. An entry with several categories counts in each one, so
    /// the categories can add up to more than the month's total.
    /// </summary>
    Task<CategoryReport> GetCategoryReportAsync(int year, int month);

    Task SaveMonthlyEntryAsync(FinancialMonthlyEntry entry);

    /// <summary>
    /// Sets the entry's status for a single month, persisting its monthly record on first change.
    /// Paid settles the whole planned amount (keeping a total paid above it); pending resets the month.
    /// </summary>
    Task SetEntryStatusAsync(int entryId, int year, int month, FinancialMonthlyEntryStatus status);

    /// <summary>
    /// Settles a single month with the details the user confirmed: <paramref name="totalAmount"/> is what the month cost
    /// in the end (e.g. an estimated bill that came lower or higher; null keeps the planned amount), never below what
    /// was already paid, and <paramref name="paymentSourceId"/> the account it was paid with (null when not given, or
    /// when it is the entry's own). The planned amount is kept, so reverting to pending brings it back.
    /// </summary>
    Task PayEntryAsync(int entryId, int year, int month, decimal? totalAmount, int? paymentSourceId);

    /// <summary>
    /// The account, card or voucher last picked when paying the entry in any month, or null when there is none.
    /// </summary>
    Task<int?> GetLastPaymentSourceIdAsync(int entryId);

    /// <summary>
    /// The account picked when the month was settled with <see cref="PayEntryAsync"/>, or null.
    /// </summary>
    Task<int?> GetSettlementSourceIdAsync(int entryId, int year, int month);

    /// <summary>
    /// Sets the status of every outcome on a credit card's bill for a single month, with the same rules as
    /// <see cref="SetEntryStatusAsync"/>: paying the bill settles all of its entries, pending resets them.
    /// </summary>
    Task SetCreditCardBillStatusAsync(int cardId, int year, int month, FinancialMonthlyEntryStatus status);

    /// <summary>
    /// How much of each credit card's limit is in use in the given month, by card id (every card is present).
    /// It is what is still unpaid on the card's outcomes up to that month (overdue bills included), plus the
    /// installments still to come, since a purchase in installments takes up its whole remaining amount at once.
    /// Recurrent and one-time outcomes of later months don't count until their month comes.
    /// </summary>
    Task<IReadOnlyDictionary<int, decimal>> GetUsedCreditLimitsAsync(int year, int month);

    /// <summary>
    /// Records how much of the entry was already paid (or received) in a single month: partially paid while above zero,
    /// even past the planned amount, since only <see cref="SetEntryStatusAsync"/> settles a month. A settled month stays
    /// paid unless the new total is below its planned amount. Clearing it (zero) reverts to pending and removes the
    /// month's payment records.
    /// </summary>
    Task SetPaidAmountAsync(int entryId, int year, int month, decimal paidAmount);

    /// <summary>
    /// Records a payment in a single month and adds it to what was already paid (or received), with the same
    /// status rules as <see cref="SetPaidAmountAsync"/>. Each payment can be made with a different account
    /// (<paramref name="paymentSourceId"/>).
    /// </summary>
    Task AddPaymentAsync(int entryId, int year, int month, decimal amount, DateTime date, string description, int? paymentSourceId = null);

    /// <summary>
    /// The payments recorded in a single month of the entry, oldest first.
    /// </summary>
    Task<IReadOnlyList<FinancialPayment>> GetPaymentsAsync(int entryId, int year, int month);

    /// <summary>
    /// Removes a payment record and subtracts it from what was paid in its month.
    /// </summary>
    Task DeletePaymentAsync(int paymentId);

    Task DeleteEntryAsync(int entryId, int year, int month, EntryDeleteScope scope);

    /// <summary>
    /// A tool for the development phase only, which clears all data from the database.
    /// </summary>
    Task ClearAllDataAsync();
}
