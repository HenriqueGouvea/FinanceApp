using FinanceApp.UITests.Pages;

namespace FinanceApp.UITests.Infrastructure;

/// <summary>
/// Relaunches the app with empty data before each test (xUnit creates one instance per test), skips the first-run
/// setup wizard and lands on the entries page. Tests of the wizard itself pass <c>skipSetup: false</c> and start on it.
/// Tests whose arrange is just "this data already exists" pass a <c>seed</c> that writes it straight into the
/// database (see <see cref="SeedData"/>): creating it through the UI costs ~10 s per entry. Keep the UI for the
/// behaviour under test.
/// Derived classes must carry [Collection(E2ECollection.Name)] so they share the Appium server and session.
/// </summary>
public abstract class E2ETestBase
{
    protected AppSession Session { get; }
    protected MainPageObject MainPage { get; }

    protected E2ETestBase(AppiumServerFixture server, Action<SeedData>? seed = null, bool skipSetup = true, bool showHoldHint = false)
    {
        Session = server.StartApp(seed is null ? null : db => seed(new SeedData(db)), showHoldHint);
        try
        {
            if (seed is not null)
            {
                // Any entry or payment source makes the wizard skip itself.
                MainPage = new MainPageObject(Session).WaitUntilLoaded();
                return;
            }

            var setup = new SetupPageObject(Session).WaitUntilLoaded();
            MainPage = skipSetup ? setup.Skip() : new MainPageObject(Session);
        }
        catch
        {
            server.DiscardSession();
            throw;
        }
    }

    protected Task<List<FinancialEntryRow>> GetEntryRowsAsync() =>
        Session.Database.QueryAsync<FinancialEntryRow>("SELECT * FROM FinancialEntry");

    protected Task<List<FinancialMonthlyEntryRow>> GetMonthlyEntryRowsAsync() =>
        Session.Database.QueryAsync<FinancialMonthlyEntryRow>("SELECT * FROM FinancialMonthlyEntry");

    protected Task<List<FinancialPaymentRow>> GetPaymentRowsAsync() =>
        Session.Database.QueryAsync<FinancialPaymentRow>("SELECT * FROM FinancialPayment ORDER BY Id");

    protected Task<List<SetupLinkRow>> GetSetupLinkRowsAsync() =>
        Session.Database.QueryAsync<SetupLinkRow>("SELECT * FROM SetupLink");

    protected Task<List<FinancialCategoryRow>> GetCategoryRowsAsync() =>
        Session.Database.QueryAsync<FinancialCategoryRow>("SELECT * FROM FinancialCategory");

    /// <summary>
    /// The ids of the entry's categories in the order they were picked: the first is the main one.
    /// </summary>
    protected async Task<List<int>> GetEntryCategoryIdsAsync(int entryId) =>
        [.. (await Session.Database.QueryAsync<FinancialCategoryEntryRow>(
            "SELECT * FROM FinancialCategoryEntry WHERE FinancialEntryId = ? ORDER BY Position, Id", entryId))
            .Select(l => l.FinancialCategoryId)];

    /// <summary>
    /// Each categorized entry's main category id, by entry id (an uncategorized entry isn't in it).
    /// </summary>
    protected async Task<Dictionary<int, int?>> GetMainCategoryIdsAsync() =>
        (await Session.Database.QueryAsync<FinancialCategoryEntryRow>("SELECT * FROM FinancialCategoryEntry ORDER BY Position, Id"))
            .GroupBy(l => l.FinancialEntryId)
            .ToDictionary(g => g.Key, g => (int?)g.First().FinancialCategoryId);

    protected Task<List<PaymentSourceRow>> GetPaymentSourceRowsAsync() =>
        Session.Database.QueryAsync<PaymentSourceRow>("SELECT * FROM PaymentSource");
}
