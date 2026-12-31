using FinanceApp.Models;
using FinanceApp.Services;
using FinanceApp.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace FinanceApp.Tests.Services;

public class PaymentSourceServiceTests
{
    private readonly TestDatabaseContext _context;
    private readonly PaymentSourceService _service;
    private readonly FinanceService _financeService;

    public PaymentSourceServiceTests()
    {
        _context = new TestDatabaseContext();
        _service = new PaymentSourceService(_context);
        _financeService = new FinanceService(_context, new CategoryService(_context), _service);
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_EmptyDatabase_ReturnsEmptyList()
    {
        var result = await _service.GetAllAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_MultipleSources_ReturnsOrderedByName()
    {
        await _service.SaveAsync(new PaymentSource { Name = "Nubank" });
        await _service.SaveAsync(new PaymentSource { Name = "itaú" });
        await _service.SaveAsync(new PaymentSource { Name = "Alelo" });

        var result = await _service.GetAllAsync();

        result.Select(s => s.Name).Should().Equal("Alelo", "itaú", "Nubank");
    }
    [Fact]
    public async Task GetAllAsync_ListLoadedBefore_ReflectsSavesAndDeletes()
    {
        await _service.GetAllAsync();
        var source = new PaymentSource { Name = "Nubank" };

        await _service.SaveAsync(source);
        (await _service.GetAllAsync()).Select(s => s.Name).Should().Equal("Nubank");

        await _service.SaveAsync(new PaymentSource { Id = source.Id, Name = "Inter" });
        (await _service.GetAllAsync()).Select(s => s.Name).Should().Equal("Inter");

        await _service.DeleteAsync(source.Id);
        (await _service.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_RowWrittenElsewhere_ShowsOnlyAfterClearCache()
    {
        await _service.GetAllAsync();
        var db = await _context.GetConnectionAsync();
        await db.InsertAsync(new PaymentSource { Name = "Nubank" });

        (await _service.GetAllAsync()).Should().BeEmpty();
        _service.ClearCache();
        (await _service.GetAllAsync()).Select(s => s.Name).Should().Equal("Nubank");
    }

    [Fact]
    public async Task GetAllAsync_ConcurrentCalls_ShareOneRead()
    {
        var first = _service.GetAllAsync();
        var second = _service.GetAllAsync();

        (await first).Should().BeSameAs(await second);
    }


    // --- SaveAsync ---

    [Fact]
    public async Task SaveAsync_NewSource_AssignsIdAndPersistsAllFields()
    {
        var source = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, Balance = 5000m };

        await _service.SaveAsync(source);

        source.Id.Should().NotBe(0);
        var stored = (await _service.GetAllAsync()).Single();
        stored.Name.Should().Be("Nubank");
        stored.Type.Should().Be(PaymentSourceType.CreditCard);
        stored.Balance.Should().Be(5000m);
    }

    [Fact]
    public async Task SaveAsync_ExistingSource_UpdatesInsteadOfInserting()
    {
        var source = new PaymentSource { Name = "Conta", Type = PaymentSourceType.BankAccount, Balance = 100m };
        await _service.SaveAsync(source);

        await _service.SaveAsync(new PaymentSource { Id = source.Id, Name = "Alelo", Type = PaymentSourceType.MealVoucher, Balance = 800.5m });

        var stored = (await _service.GetAllAsync()).Single();
        stored.Name.Should().Be("Alelo");
        stored.Type.Should().Be(PaymentSourceType.MealVoucher);
        stored.Balance.Should().Be(800.5m);
    }

    [Fact]
    public async Task SaveAsync_NameWithSurroundingWhitespace_TrimsName()
    {
        await _service.SaveAsync(new PaymentSource { Name = "  Inter  " });

        (await _service.GetAllAsync()).Single().Name.Should().Be("Inter");
    }

    // --- CountEntriesAsync ---

    [Fact]
    public async Task CountEntriesAsync_ReturnsOnlyEntriesLinkedToSource()
    {
        var card = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard };
        var account = new PaymentSource { Name = "Itaú" };
        await _service.SaveAsync(card);
        await _service.SaveAsync(account);
        await _financeService.SaveEntryAsync(MakeEntry("Netflix", card.Id));
        await _financeService.SaveEntryAsync(MakeEntry("Spotify", card.Id));
        await _financeService.SaveEntryAsync(MakeEntry("Rent", account.Id));

        var count = await _service.CountEntriesAsync(card.Id);

        count.Should().Be(2);
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_RemovesSource()
    {
        var source = new PaymentSource { Name = "Nubank" };
        await _service.SaveAsync(source);

        await _service.DeleteAsync(source.Id);

        (await _service.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_SourceInUse_KeepsEntriesAndClearsTheirSource()
    {
        var source = new PaymentSource { Name = "Nubank" };
        await _service.SaveAsync(source);
        var entry = MakeEntry("Netflix", source.Id);
        await _financeService.SaveEntryAsync(entry);

        await _service.DeleteAsync(source.Id);

        var stored = await _financeService.GetEntryByIdAsync(entry.Id);
        stored.Should().NotBeNull();
        stored!.PaymentSourceId.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_SourceUsedInPayments_KeepsThemWithoutTheSource()
    {
        var source = new PaymentSource { Name = "Nubank" };
        await _service.SaveAsync(source);
        var entry = MakeEntry("Supermarket", null);
        await _financeService.SaveEntryAsync(entry);
        var (year, month) = (entry.StartDate.Year, entry.StartDate.Month);
        await _financeService.AddPaymentAsync(entry.Id, year, month, 1m, entry.StartDate, string.Empty, source.Id);
        await _financeService.PayEntryAsync(entry.Id, year, month, null, source.Id);

        await _service.DeleteAsync(source.Id);

        (await _financeService.GetPaymentsAsync(entry.Id, year, month)).Should().ContainSingle().Which.PaymentSourceId.Should().BeNull();
        (await _financeService.GetSettlementSourceIdAsync(entry.Id, year, month)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_DoesNotAffectEntriesOfOtherSources()
    {
        var card = new PaymentSource { Name = "Nubank" };
        var account = new PaymentSource { Name = "Itaú" };
        await _service.SaveAsync(card);
        await _service.SaveAsync(account);
        var rent = MakeEntry("Rent", account.Id);
        await _financeService.SaveEntryAsync(rent);

        await _service.DeleteAsync(card.Id);

        (await _financeService.GetEntryByIdAsync(rent.Id))!.PaymentSourceId.Should().Be(account.Id);
    }

    // --- Credit card bill ---

    [Fact]
    public async Task SaveAsync_CreditCard_PersistsBillDueDayAndPaymentAccount()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _service.SaveAsync(account);
        var card = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, BillDueDay = 10, BillPaymentSourceId = account.Id };

        await _service.SaveAsync(card);

        var stored = (await _service.GetAllAsync()).Single(s => s.Id == card.Id);
        stored.BillDueDay.Should().Be(10);
        stored.BillPaymentSourceId.Should().Be(account.Id);
    }

    [Theory]
    [InlineData(PaymentSourceType.BankAccount)]
    [InlineData(PaymentSourceType.MealVoucher)]
    public async Task SaveAsync_NotACreditCard_ClearsBillFields(PaymentSourceType type)
    {
        var source = new PaymentSource { Name = "Itaú", Type = type, BillDueDay = 10, BillPaymentSourceId = 99 };

        await _service.SaveAsync(source);

        var stored = (await _service.GetAllAsync()).Single();
        stored.BillDueDay.Should().BeNull();
        stored.BillPaymentSourceId.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_AccountTurnedIntoVoucher_NoLongerPaysCardBills()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _service.SaveAsync(account);
        var card = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, BillPaymentSourceId = account.Id };
        await _service.SaveAsync(card);

        account.Type = PaymentSourceType.MealVoucher;
        await _service.SaveAsync(account);

        (await _service.GetAllAsync()).Single(s => s.Id == card.Id).BillPaymentSourceId.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_AccountRenamed_KeepsPayingCardBills()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _service.SaveAsync(account);
        var card = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, BillPaymentSourceId = account.Id };
        await _service.SaveAsync(card);

        account.Name = "Itaú Personnalité";
        await _service.SaveAsync(account);

        (await _service.GetAllAsync()).Single(s => s.Id == card.Id).BillPaymentSourceId.Should().Be(account.Id);
    }

    [Fact]
    public async Task DeleteAsync_AccountPayingCardBills_UnlinksTheCards()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _service.SaveAsync(account);
        var card = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, BillDueDay = 10, BillPaymentSourceId = account.Id };
        await _service.SaveAsync(card);

        await _service.DeleteAsync(account.Id);

        var stored = (await _service.GetAllAsync()).Single();
        stored.BillPaymentSourceId.Should().BeNull();
        stored.BillDueDay.Should().Be(10);
    }

    private static FinancialEntry MakeEntry(string description, int? paymentSourceId) => new()
    {
        Description = description,
        Amount = 100m,
        PaymentSourceId = paymentSourceId,
        StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
        Recurrence = RecurrenceType.Recurrent,
        EntryType = FinancialEntryType.Outcome
    };
}
