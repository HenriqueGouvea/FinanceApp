using FinanceApp.Data;
using FinanceApp.Models;
using FinanceApp.Services;
using FinanceApp.Tests.Infrastructure;
using FluentAssertions;
using SQLite;
using Xunit;

namespace FinanceApp.Tests.Services;

public class FinanceServiceTests
{
    private readonly TestDatabaseContext _context;
    private readonly CategoryService _categoryService;
    private readonly PaymentSourceService _paymentSourceService;
    private readonly FinanceService _service;

    private static readonly DateTime AprilTenth = new(2026, 4, 10, 0, 0, 0, DateTimeKind.Local);

    public FinanceServiceTests()
    {
        _context = new TestDatabaseContext();
        _categoryService = new CategoryService(_context);
        _paymentSourceService = new PaymentSourceService(_context);
        _service = new FinanceService(_context, _categoryService, _paymentSourceService);
    }

    [Fact]
    public async Task GetMergedEntries_MultipleTemplates_ReturnsAllActiveProjections()
    {
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        });
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Annual bonus",
            Amount = 1000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.OneTime,
            EntryType = FinancialEntryType.Income
        });
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Laptop",
            Amount = 400m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Installments,
            TotalInstallments = 3,
            EntryType = FinancialEntryType.Outcome
        });

        var results = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        results.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetMergedEntries_PhysicalRecordExists_MergesWithTemplate()
    {
        var template = new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        };
        await _service.SaveEntryAsync(template);

        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = template.Id,
            Year = 2026,
            Month = 4,
            Status = FinancialMonthlyEntryStatus.Paid,
            OverrideAmount = 9999m
        });

        var results = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        var projection = results.Should().HaveCount(1).And.Subject.Single();

        projection.EffectiveAmount.Should().Be(9999m);
        projection.Status.Should().Be(FinancialMonthlyEntryStatus.Paid);
        projection.IsProjected.Should().BeFalse();
        projection.FinancialMonthlyEntryId.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMergedEntries_CancelledPhysicalRecord_ExcludesFromList()
    {
        var template = new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        };
        await _service.SaveEntryAsync(template);

        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = template.Id,
            Year = 2026,
            Month = 4,
            IsCancelled = true
        });

        var results = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        results.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveEntryAsync_OneTimeEntry_AppearsOnlyInItsMonth()
    {
        var entry = new FinancialEntry
        {
            Description = "One-time bonus",
            Amount = 500m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.OneTime,
            EntryType = FinancialEntryType.Income
        };

        await _service.SaveEntryAsync(entry);

        var inApril = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        var inMarch = await _service.GetMergedEntriesForMonthAsync(2026, 3);
        var inMay = await _service.GetMergedEntriesForMonthAsync(2026, 5);

        inApril.Should().HaveCount(1);
        inMarch.Should().BeEmpty();
        inMay.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveEntryAsync_RecurrentEntry_AppearsFromStartDateOnwards()
    {
        var entry = new FinancialEntry
        {
            Description = "Monthly salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        };

        await _service.SaveEntryAsync(entry);

        var beforeStart = await _service.GetMergedEntriesForMonthAsync(2026, 3);
        var atStart = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        var farFuture = await _service.GetMergedEntriesForMonthAsync(2030, 12);

        beforeStart.Should().BeEmpty();
        atStart.Should().HaveCount(1);
        farFuture.Should().HaveCount(1);
    }

    [Fact]
    public async Task SaveEntryAsync_InstallmentsEntry_ProjectsExactlyNMonths()
    {
        var entry = new FinancialEntry
        {
            Description = "Laptop installments",
            Amount = 400m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Installments,
            TotalInstallments = 3,
            EntryType = FinancialEntryType.Outcome
        };

        await _service.SaveEntryAsync(entry);

        var april = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        var june = await _service.GetMergedEntriesForMonthAsync(2026, 6);
        var july = await _service.GetMergedEntriesForMonthAsync(2026, 7);

        april.Should().HaveCount(1);
        june.Should().HaveCount(1);
        july.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveMonthlyEntry_NewRecord_PersistsToDb()
    {
        var template = new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        };
        await _service.SaveEntryAsync(template);

        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = template.Id,
            Year = 2026,
            Month = 4,
            Status = FinancialMonthlyEntryStatus.Paid,
            OverrideAmount = 750m
        });

        var db = await _context.GetConnectionAsync();
        var persisted = await db.Table<FinancialMonthlyEntry>()
            .Where(r => r.FinancialEntryId == template.Id && r.Year == 2026 && r.Month == 4)
            .FirstOrDefaultAsync();

        persisted.Should().NotBeNull();
        persisted!.Status.Should().Be(FinancialMonthlyEntryStatus.Paid);
        persisted.OverrideAmount.Should().Be(750m);
    }

    [Fact]
    public async Task GetMergedEntries_IncomeEntry_ReturnsProjectionWithIncomeType()
    {
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        });

        var results = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        results.Should().HaveCount(1);
        results.Single().EntryType.Should().Be(FinancialEntryType.Income);
    }

    [Fact]
    public async Task GetMergedEntries_OutcomeEntry_ReturnsProjectionWithOutcomeType()
    {
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Rent",
            Amount = 1200m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Outcome
        });

        var results = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        results.Should().HaveCount(1);
        results.Single().EntryType.Should().Be(FinancialEntryType.Outcome);
    }

    [Fact]
    public async Task GetMergedEntries_MixedTypes_BothAppearWithCorrectType()
    {
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        });
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Rent",
            Amount = 1200m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Outcome
        });

        var results = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).ToList();

        results.Should().HaveCount(2);
        results.Should().ContainSingle(r => r.EntryType == FinancialEntryType.Income && r.Description == "Salary");
        results.Should().ContainSingle(r => r.EntryType == FinancialEntryType.Outcome && r.Description == "Rent");
    }

    [Fact]
    public async Task GetMergedEntries_EntryWithCategory_ResolvesCategoryOnProjection()
    {
        var category = new FinancialCategory { Name = "Moradia", Icon = "🏠", Color = "#1E88E5" };
        await _categoryService.SaveAsync(category);
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [category.Id]);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.Category.Should().NotBeNull();
        projection.Category!.Name.Should().Be("Moradia");
        projection.Category.Icon.Should().Be("🏠");
        projection.Category.Color.Should().Be("#1E88E5");
    }

    [Fact]
    public async Task GetMergedEntries_EntryWithoutCategory_ProjectionHasNullCategory()
    {
        await SaveTemplateAsync(RecurrenceType.Recurrent);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.Category.Should().BeNull();
        projection.Categories.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMergedEntries_EntryWithSeveralCategories_ListsThemInPickedOrderWithTheFirstAsMain()
    {
        var health = new FinancialCategory { Name = "Saúde" };
        var children = new FinancialCategory { Name = "Filhos" };
        await _categoryService.SaveAsync(health);
        await _categoryService.SaveAsync(children);
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [children.Id, health.Id]);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.Categories.Select(c => c.Name).Should().Equal("Filhos", "Saúde");
        projection.Category!.Name.Should().Be("Filhos");
    }

    [Fact]
    public async Task GetMergedEntries_SameDataLoadedTwice_ProjectionsAreEqual()
    {
        var health = new FinancialCategory { Name = "Saúde" };
        await _categoryService.SaveAsync(health);
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id]);

        var first = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        var second = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        second.Should().Be(first);
    }

    [Fact]
    public async Task GetMergedEntries_EntryWithPaymentSource_ResolvesSourceOnProjection()
    {
        var source = new PaymentSource { Name = "Nubank", Type = PaymentSourceType.CreditCard, Balance = 5000m };
        await _paymentSourceService.SaveAsync(source);
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        template.PaymentSourceId = source.Id;
        await _service.SaveEntryAsync(template);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.HasPaymentSource.Should().BeTrue();
        projection.PaymentSource!.Name.Should().Be("Nubank");
        projection.PaymentSource.Type.Should().Be(PaymentSourceType.CreditCard);
    }

    [Fact]
    public async Task GetMergedEntries_PhysicalRecordWithPaymentSource_ResolvesSourceOnProjection()
    {
        var source = new PaymentSource { Name = "Itaú" };
        await _paymentSourceService.SaveAsync(source);
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        template.PaymentSourceId = source.Id;
        await _service.SaveEntryAsync(template);
        await _service.SetEntryStatusAsync(template.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.IsProjected.Should().BeFalse();
        projection.PaymentSource!.Name.Should().Be("Itaú");
    }

    [Fact]
    public async Task GetMergedEntries_EntryWithoutPaymentSource_ProjectionHasNullSource()
    {
        await SaveTemplateAsync(RecurrenceType.Recurrent);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.PaymentSource.Should().BeNull();
        projection.HasPaymentSource.Should().BeFalse();
    }

    [Fact]
    public async Task GetMergedEntries_InstallmentsEntry_ReturnsFullInstallmentTotal()
    {
        await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 10);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Single();

        projection.EffectiveAmount.Should().Be(100m);
        projection.InstallmentLabel.Should().Be("3/10");
        projection.InstallmentTotalAmount.Should().Be(1000m);
    }

    [Theory]
    [InlineData(2026, 3, false)]
    [InlineData(2026, 4, true)]
    [InlineData(2026, 5, false)]
    [InlineData(2027, 3, false)]
    [InlineData(2027, 4, true)]
    [InlineData(2030, 4, true)]
    public async Task GetMergedEntries_AnnualEntry_FallsInItsMonthEveryYear(int year, int month, bool expected)
    {
        await SaveTemplateAsync(RecurrenceType.Annual);

        var projections = await _service.GetMergedEntriesForMonthAsync(year, month);

        projections.Any().Should().Be(expected);
        if (expected)
        {
            projections.Single().InstallmentLabel.Should().BeNull("a single yearly payment has no installments");
            projections.Single().InstallmentTotalAmount.Should().BeNull();
        }
    }

    [Theory]
    [InlineData(2026, 3, null)]
    [InlineData(2026, 4, "1/3")]
    [InlineData(2026, 6, "3/3")]
    [InlineData(2026, 7, null)]
    [InlineData(2027, 3, null)]
    [InlineData(2027, 5, "2/3")]
    public async Task GetMergedEntries_AnnualEntryInInstallments_FallsInConsecutiveMonthsEveryYear(int year, int month, string? label)
    {
        await SaveTemplateAsync(RecurrenceType.Annual, totalInstallments: 3);

        var projections = await _service.GetMergedEntriesForMonthAsync(year, month);

        projections.Select(p => p.InstallmentLabel).Should().Equal(label is null ? [] : [label]);
        if (label is not null)
            projections.Single().InstallmentTotalAmount.Should().Be(300m, "the total of each year");
    }

    [Fact]
    public async Task GetMergedEntries_AnnualEntryWithEndDate_StopsAfterIt()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Annual);
        await _service.DeleteEntryAsync(entry.Id, 2027, 4, EntryDeleteScope.ThisAndFuture);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().ContainSingle();
        (await _service.GetMergedEntriesForMonthAsync(2027, 4)).Should().BeEmpty();
        (await _service.GetMergedEntriesForMonthAsync(2028, 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task GetMergedEntries_InstallmentsEntryWithOverride_TotalUsesTemplateAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 10);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = entry.Id,
            Year = 2026,
            Month = 4,
            OverrideAmount = 150m
        });

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.EffectiveAmount.Should().Be(150m);
        projection.InstallmentTotalAmount.Should().Be(1000m);
    }

    [Theory]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.Recurrent)]
    public async Task GetMergedEntries_NonInstallmentsEntry_HasNullInstallmentTotal(RecurrenceType recurrence)
    {
        await SaveTemplateAsync(recurrence);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.InstallmentTotalAmount.Should().BeNull();
    }

    [Fact]
    public async Task GetEntryByIdAsync_ExistingEntry_ReturnsCorrectEntry()
    {
        var entry = new FinancialEntry
        {
            Description = "Salary",
            Amount = 3000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        };
        await _service.SaveEntryAsync(entry);

        var result = await _service.GetEntryByIdAsync(entry.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(entry.Id);
        result.Description.Should().Be("Salary");
        result.Amount.Should().Be(3000m);
    }

    [Fact]
    public async Task GetEntryByIdAsync_NonExistentId_ReturnsNull()
    {
        var result = await _service.GetEntryByIdAsync(9999);

        result.Should().BeNull();
    }

    [Fact]
    public async Task SaveEntryAsync_ExistingEntry_UpdatesInsteadOfInserting()
    {
        var entry = new FinancialEntry
        {
            Description = "Original",
            Amount = 100m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.OneTime,
            EntryType = FinancialEntryType.Outcome
        };
        await _service.SaveEntryAsync(entry);
        var originalId = entry.Id;

        entry.Description = "Updated";
        entry.Amount = 200m;
        await _service.SaveEntryAsync(entry);

        var db = await _context.GetConnectionAsync();
        var allEntries = await db.Table<FinancialEntry>().ToListAsync();
        allEntries.Should().HaveCount(1);
        allEntries.Single().Id.Should().Be(originalId);
        allEntries.Single().Description.Should().Be("Updated");
        allEntries.Single().Amount.Should().Be(200m);
    }

    [Fact]
    public async Task SetEntryStatusAsync_ProjectedEntry_PersistsMonthlyRecordWithStatus()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.FinancialEntryId.Should().Be(entry.Id);
        record.Year.Should().Be(2026);
        record.Month.Should().Be(5);
        record.Status.Should().Be(FinancialMonthlyEntryStatus.Paid);
        record.IsCancelled.Should().BeFalse();
    }

    [Fact]
    public async Task SetEntryStatusAsync_Paid_ProjectionIsPaidOnlyInThatMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 3);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        var paid = (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single();
        paid.IsPaid.Should().BeTrue();
        paid.IsProjected.Should().BeFalse();
        paid.InstallmentLabel.Should().Be("2/3");
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsPaid.Should().BeFalse();
        (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Single().IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task SetEntryStatusAsync_ExistingRecord_UpdatesItWithoutDuplicating()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = entry.Id,
            Year = 2026,
            Month = 5,
            Status = FinancialMonthlyEntryStatus.Paid,
            OverrideAmount = 120m
        });

        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Pending);

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.Status.Should().Be(FinancialMonthlyEntryStatus.Pending);
        record.OverrideAmount.Should().Be(120m);
    }

    [Fact]
    public async Task SetEntryStatusAsync_DoesNotAffectOtherEntriesInSameMonth()
    {
        var paid = await SaveTemplateAsync(RecurrenceType.Recurrent);
        var other = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetEntryStatusAsync(paid.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var projections = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).ToList();
        projections.Single(p => p.FinancialEntryId == paid.Id).IsPaid.Should().BeTrue();
        projections.Single(p => p.FinancialEntryId == other.Id).IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task SetEntryStatusAsync_PartiallyPaidEntry_ClearsPaidAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 40m);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(100m);
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Single().PaidAmount.Should().BeNull();
    }

    [Fact]
    public async Task SetEntryStatusAsync_PaidAfterPayingMoreThanPlanned_KeepsPaidAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 130m, AprilTenth, string.Empty);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.EffectiveAmount.Should().Be(130m);
        projection.PaidAmount.Should().Be(130m);
        projection.OverBudgetAmount.Should().Be(30m);
    }

    [Fact]
    public async Task DeletePaymentAsync_SettledEntry_StaysPaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 80m, AprilTenth, string.Empty);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 50m, AprilTenth, "Extra");
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);
        var extra = (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Single(p => p.Description == "Extra");

        await _service.DeletePaymentAsync(extra.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.EffectiveAmount.Should().Be(100m, "back within the planned amount, the whole planned amount is settled");
        projection.IsOverBudget.Should().BeFalse();
        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().ContainSingle();
    }

    [Fact]
    public async Task SetPaidAmountAsync_LessThanAmount_PersistsPartiallyPaidRecord()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 5, 40m);

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.FinancialEntryId.Should().Be(entry.Id);
        record.Year.Should().Be(2026);
        record.Month.Should().Be(5);
        record.PaidAmount.Should().Be(40m);
        record.Status.Should().Be(FinancialMonthlyEntryStatus.PartiallyPaid);
    }

    [Fact]
    public async Task SetPaidAmountAsync_LessThanAmount_ProjectionShowsPaidAndPendingOnlyInThatMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 5, 40m);

        var partial = (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single();
        partial.IsPartiallyPaid.Should().BeTrue();
        partial.EffectiveAmount.Should().Be(100m);
        partial.PaidAmount.Should().Be(40m);
        partial.PendingAmount.Should().Be(60m);
        var other = (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Single();
        other.IsPending.Should().BeTrue();
        other.PaidAmount.Should().Be(0m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_EqualToAmount_StaysPartiallyPaidUntilSettled()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 100m);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue("only \"Pagar\" settles a month");
        projection.PendingAmount.Should().Be(0m);
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Single().Status.Should().Be(FinancialMonthlyEntryStatus.PartiallyPaid);
    }

    [Fact]
    public async Task SetPaidAmountAsync_MoreThanAmount_RaisesEffectiveAmountForThatMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 130m);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.EffectiveAmount.Should().Be(130m);
        projection.PaidAmount.Should().Be(130m);
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().EffectiveAmount.Should().Be(100m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_Zero_RevertsToPendingAndClearsPaidAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 40m);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 0m);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsPending.Should().BeTrue();
        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.Status.Should().Be(FinancialMonthlyEntryStatus.Pending);
        record.PaidAmount.Should().BeNull();
    }

    [Fact]
    public async Task SetPaidAmountAsync_ExistingRecord_UsesOverrideAmountAndKeepsIt()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = entry.Id,
            Year = 2026,
            Month = 4,
            OverrideAmount = 50m
        });

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 70m);

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.PaidAmount.Should().Be(70m);
        record.OverrideAmount.Should().Be(50m);
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().PlannedAmount.Should().Be(50m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_TemplateAmountLoweredBelowPaidAmount_StaysPartiallyPaidAndOverBudget()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 60m);

        entry.Amount = 40m;
        await _service.SaveEntryAsync(entry);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.OverBudgetAmount.Should().Be(20m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_SettledEntryBelowPlannedAmount_ReopensAsPartiallyPaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 40m);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(40m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_SettledEntryAbovePlannedAmount_StaysPaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 130m);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(130m);
        projection.IsOverBudget.Should().BeTrue();
    }

    [Fact]
    public async Task SetPaidAmountAsync_SettledEntryCleared_RevertsToPending()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 0m);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsPending.Should().BeTrue();
    }

    [Fact]
    public async Task SetPaidAmountAsync_UnknownEntry_DoesNotPersistRecord()
    {
        await _service.SetPaidAmountAsync(999, 2026, 4, 40m);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task AddPaymentAsync_ProjectedEntry_PersistsPartiallyPaidRecord()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.AddPaymentAsync(entry.Id, 2026, 5, 30m, AprilTenth, string.Empty);

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Subject;
        record.Month.Should().Be(5);
        record.PaidAmount.Should().Be(30m);
        record.Status.Should().Be(FinancialMonthlyEntryStatus.PartiallyPaid);
    }

    [Fact]
    public async Task AddPaymentAsync_PartiallyPaidEntry_AddsToPaidAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 30m);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 25m, AprilTenth, string.Empty);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(55m);
        projection.PendingAmount.Should().Be(45m);
    }

    [Fact]
    public async Task AddPaymentAsync_ReachingAmount_StaysPartiallyPaidUntilSettled()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 60m);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 40m, AprilTenth, string.Empty);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(100m);
    }

    [Fact]
    public async Task AddPaymentAsync_BeyondAmount_StaysPartiallyPaidAndRaisesAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 80m, AprilTenth, string.Empty);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 50m, AprilTenth, string.Empty);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.EffectiveAmount.Should().Be(130m);
        projection.PendingAmount.Should().Be(0m);
    }

    [Fact]
    public async Task AddPaymentAsync_PaidEntry_AddsOnTopOfWholeAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 20m, AprilTenth, string.Empty);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.EffectiveAmount.Should().Be(120m);
    }

    [Fact]
    public async Task AddPaymentAsync_UnknownEntry_DoesNotPersistRecord()
    {
        await _service.AddPaymentAsync(999, 2026, 4, 40m, AprilTenth, string.Empty);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().BeEmpty();
        (await db.Table<FinancialPayment>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task AddPaymentAsync_ProjectedEntry_RecordsPaymentWithDateAndDescription()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth.AddHours(15), "Weekly groceries");

        var db = await _context.GetConnectionAsync();
        var record = (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Single();
        var payment = (await db.Table<FinancialPayment>().ToListAsync()).Should().ContainSingle().Subject;
        payment.FinancialMonthlyEntryId.Should().Be(record.Id);
        payment.Amount.Should().Be(30m);
        payment.Date.Should().Be(AprilTenth);
        payment.Description.Should().Be("Weekly groceries");
    }

    [Fact]
    public async Task GetPaymentsAsync_SeveralPayments_ReturnsThatMonthsPaymentsByDate()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth.AddDays(5), "Second");
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 20m, AprilTenth, "First");
        await _service.AddPaymentAsync(entry.Id, 2026, 5, 10m, AprilTenth.AddMonths(1), "Other month");

        var payments = await _service.GetPaymentsAsync(entry.Id, 2026, 4);

        payments.Select(p => p.Description).Should().Equal("First", "Second");
    }

    [Fact]
    public async Task GetPaymentsAsync_NoMonthlyRecord_ReturnsEmpty()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeletePaymentAsync_PartiallyPaidEntry_RemovesPaymentAndSubtractsIt()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, "Kept");
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 20m, AprilTenth, "Deleted");
        var deleted = (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Single(p => p.Description == "Deleted");

        await _service.DeletePaymentAsync(deleted.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(30m);
        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().ContainSingle().Which.Description.Should().Be("Kept");
    }

    [Fact]
    public async Task DeletePaymentAsync_PaidEntryBelowAmountAfterwards_BecomesPartiallyPaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 60m, AprilTenth, string.Empty);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 40m, AprilTenth, string.Empty);
        var last = (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Last();

        await _service.DeletePaymentAsync(last.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPartiallyPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(60m);
    }

    [Fact]
    public async Task DeletePaymentAsync_OnlyPayment_RevertsToPending()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);
        var payment = (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Single();

        await _service.DeletePaymentAsync(payment.Id);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsPending.Should().BeTrue();
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Single().PaidAmount.Should().BeNull();
        (await db.Table<FinancialPayment>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task DeletePaymentAsync_UnknownPayment_DoesNothing()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);

        await _service.DeletePaymentAsync(999);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().PaidAmount.Should().Be(30m);
    }

    [Fact]
    public async Task SetPaidAmountAsync_Zero_RemovesThatMonthsPayments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);
        await _service.AddPaymentAsync(entry.Id, 2026, 5, 30m, AprilTenth.AddMonths(1), string.Empty);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 0m);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().BeEmpty();
        (await _service.GetPaymentsAsync(entry.Id, 2026, 5)).Should().ContainSingle();
    }

    [Fact]
    public async Task SetPaidAmountAsync_NewTotal_KeepsRecordedPayments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 50m);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().ContainSingle();
    }

    [Fact]
    public async Task SetEntryStatusAsync_Pending_RemovesThatMonthsPayments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Pending);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task SetEntryStatusAsync_Paid_KeepsRecordedPayments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Should().ContainSingle();
    }

    // --- Paying with confirmed details ---

    [Theory]
    [InlineData(80)]
    [InlineData(130)]
    public async Task PayEntryAsync_AmountOtherThanPlanned_IsTheMonthsAmountUntilPendingAgain(decimal total)
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.PayEntryAsync(entry.Id, 2026, 4, total, null);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        (projection.IsPaid, projection.EffectiveAmount, projection.PaidAmount, projection.PendingAmount, projection.PlannedAmount)
            .Should().Be((true, total, total, 0m, 100m));
        (await MonthAmountAsync(2026, 5)).Should().Be(100m, "the estimate stays for the other months");

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Pending);
        projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        (projection.IsPending, projection.EffectiveAmount).Should().Be((true, 100m));
    }

    [Fact]
    public async Task PayEntryAsync_BelowWhatWasAlreadyPaid_KeepsWhatWasPaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 60m, AprilTenth, string.Empty);

        await _service.PayEntryAsync(entry.Id, 2026, 4, 50m, null);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().EffectiveAmount.Should().Be(60m);
    }

    [Fact]
    public async Task DeletePaymentAsync_SettledBelowPlanned_SubtractsItFromTheConfirmedAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);
        await _service.PayEntryAsync(entry.Id, 2026, 4, 80m, null);
        var payment = (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Single();

        await _service.DeletePaymentAsync(payment.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        (projection.IsPaid, projection.EffectiveAmount).Should().Be((true, 50m));
    }

    [Fact]
    public async Task PayEntryAsync_WithSource_ShowsItOnlyInThatMonthUntilPendingAgain()
    {
        var account = await SaveSourceAsync("Itaú");
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.PayEntryAsync(entry.Id, 2026, 4, null, account.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        (projection.IsPaid, projection.EffectiveAmount, projection.RowPaymentSourceNames, projection.ShowsPaymentSourceInRow)
            .Should().Be((true, 100m, "Itaú", true));
        (await _service.GetSettlementSourceIdAsync(entry.Id, 2026, 4)).Should().Be(account.Id);
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().ShowsPaymentSourceInRow.Should().BeFalse();
        (await _service.GetEntryByIdAsync(entry.Id))!.PaymentSourceId.Should().BeNull();

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Pending);
        (await _service.GetSettlementSourceIdAsync(entry.Id, 2026, 4)).Should().BeNull();
    }

    [Fact]
    public async Task PayEntryAsync_WithCreditCard_StaysOutOfItsBillAndLimit()
    {
        var card = await SaveSourceAsync("Nubank", PaymentSourceType.CreditCard);
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.PayEntryAsync(entry.Id, 2026, 4, null, card.Id);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsOnCreditCardBill.Should().BeFalse();
        (await _service.GetUsedCreditLimitsAsync(2026, 4))[card.Id].Should().Be(0m);
    }

    [Fact]
    public async Task AddPaymentAsync_DifferentSources_KeepsEachPaymentsAndNamesThemInTheRow()
    {
        var itau = await SaveSourceAsync("Itaú");
        var inter = await SaveSourceAsync("Inter");
        var own = await SaveSourceAsync("Caixa");
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: own.Id);

        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty, itau.Id);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 20m, AprilTenth, string.Empty, inter.Id);

        (await _service.GetPaymentsAsync(entry.Id, 2026, 4)).Select(p => p.PaymentSourceId).Should().Equal(itau.Id, inter.Id);
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().RowPaymentSourceNames.Should().Be("Itaú, Inter");

        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().RowPaymentSourceNames
            .Should().Be("Itaú, Inter, Caixa", "the rest was paid with the entry's own account");
    }

    [Fact]
    public async Task GetLastPaymentSourceIdAsync_IsTheLatestMonthsLastOne()
    {
        var itau = await SaveSourceAsync("Itaú");
        var inter = await SaveSourceAsync("Inter");
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        (await _service.GetLastPaymentSourceIdAsync(entry.Id)).Should().BeNull();

        await _service.PayEntryAsync(entry.Id, 2026, 4, null, itau.Id);
        (await _service.GetLastPaymentSourceIdAsync(entry.Id)).Should().Be(itau.Id);

        await _service.AddPaymentAsync(entry.Id, 2026, 5, 10m, AprilTenth.AddMonths(1), string.Empty, itau.Id);
        await _service.AddPaymentAsync(entry.Id, 2026, 5, 10m, AprilTenth.AddMonths(1), string.Empty, inter.Id);
        (await _service.GetLastPaymentSourceIdAsync(entry.Id)).Should().Be(inter.Id);
    }

    [Fact]
    public async Task GetMergedEntries_PaidMoreThanPlanned_ProjectionIsOverBudget()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 80m, AprilTenth, string.Empty);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 50m, AprilTenth, string.Empty);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.PlannedAmount.Should().Be(100m);
        projection.EffectiveAmount.Should().Be(130m);
        projection.IsOverBudget.Should().BeTrue();
        projection.OverBudgetAmount.Should().Be(30m);
    }

    [Fact]
    public async Task GetMergedEntries_PaidMoreThanOverrideAmount_UsesOverrideAsPlannedAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = entry.Id,
            Year = 2026,
            Month = 4,
            OverrideAmount = 50m
        });

        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, 70m);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.PlannedAmount.Should().Be(50m);
        projection.OverBudgetAmount.Should().Be(20m);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(100)]
    public async Task GetMergedEntries_PaidUpToPlanned_ProjectionIsNotOverBudget(decimal paidAmount)
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetPaidAmountAsync(entry.Id, 2026, 4, paidAmount);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.IsOverBudget.Should().BeFalse();
        projection.OverBudgetAmount.Should().Be(0m);
    }

    [Fact]
    public async Task GetMergedEntries_MarkedPaidWithoutPayments_ProjectionIsNotOverBudget()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsOverBudget.Should().BeFalse();
    }

    [Fact]
    public async Task GetMergedEntries_EstimatedTemplate_ProjectionIsEstimated()
    {
        var entry = new FinancialEntry
        {
            Description = "Energy",
            Amount = 200m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Outcome,
            IsEstimated = true
        };
        await _service.SaveEntryAsync(entry);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsEstimated.Should().BeTrue();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().IsEstimated.Should().BeTrue();
    }

    [Fact]
    public async Task GetMergedEntries_PartialPaymentTemplate_ProjectionAllowsPartialPayment()
    {
        var entry = new FinancialEntry
        {
            Description = "Supermarket",
            Amount = 900m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Outcome,
            AllowsPartialPayment = true
        };
        await _service.SaveEntryAsync(entry);
        await _service.AddPaymentAsync(entry.Id, 2026, 5, 100m, new DateTime(2026, 5, 10, 0, 0, 0, DateTimeKind.Local), string.Empty);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().AllowsPartialPayment.Should().BeTrue();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().AllowsPartialPayment.Should().BeTrue();
    }

    [Fact]
    public async Task GetMergedEntries_RegularTemplate_ProjectionDoesNotAllowPartialPayment()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().AllowsPartialPayment.Should().BeFalse();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().AllowsPartialPayment.Should().BeFalse();
    }

    [Fact]
    public async Task GetMergedEntries_RecurrentWithDueDay_DueDateFallsOnThatDayEveryMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 10);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().DueDate
            .Should().Be(new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Local));
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().DueDate
            .Should().Be(new DateTime(2026, 5, 10, 0, 0, 0, DateTimeKind.Local), "a persisted month keeps the template's due day");
        (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Single().DueDate
            .Should().Be(new DateTime(2026, 6, 10, 0, 0, 0, DateTimeKind.Local));
    }

    [Fact]
    public async Task GetMergedEntries_DueDayPastEndOfMonth_DueDateFallsOnLastDay()
    {
        await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 31);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().DueDate
            .Should().Be(new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Local));
        (await _service.GetMergedEntriesForMonthAsync(2027, 2)).Single().DueDate
            .Should().Be(new DateTime(2027, 2, 28, 0, 0, 0, DateTimeKind.Local));
        (await _service.GetMergedEntriesForMonthAsync(2028, 2)).Single().DueDate
            .Should().Be(new DateTime(2028, 2, 29, 0, 0, 0, DateTimeKind.Local), "2028 is a leap year");
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().DueDate
            .Should().Be(new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Local));
    }

    [Fact]
    public async Task GetMergedEntries_WithoutDueDay_HasNoDueDate()
    {
        await SaveTemplateAsync(RecurrenceType.Recurrent);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.DueDate.Should().BeNull();
        projection.HasDueDate.Should().BeFalse();
    }

    [Fact]
    public async Task SaveEntryAsync_ChangeDueDay_PersistsNewDueDay()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 3, dueDay: 5);

        entry.DueDay = 20;
        await _service.SaveEntryAsync(entry);

        (await _service.GetEntryByIdAsync(entry.Id))!.DueDay.Should().Be(20);
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single().DueDate
            .Should().Be(new DateTime(2026, 5, 20, 0, 0, 0, DateTimeKind.Local));
    }

    [Fact]
    public async Task DeleteEntryAsync_OneTimeEntry_RemovesTemplate()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.OneTime);

        await _service.DeleteEntryAsync(entry.Id, 2026, 4, EntryDeleteScope.ThisMonth);

        (await _service.GetEntryByIdAsync(entry.Id)).Should().BeNull();
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisMonth_HidesOnlyThatMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.DeleteEntryAsync(entry.Id, 2026, 5, EntryDeleteScope.ThisMonth);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().ContainSingle();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Should().BeEmpty();
        (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Should().ContainSingle();
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisMonthWithExistingPhysicalRecord_MarksItCancelled()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = entry.Id,
            Year = 2026,
            Month = 5,
            Status = FinancialMonthlyEntryStatus.Paid
        });

        await _service.DeleteEntryAsync(entry.Id, 2026, 5, EntryDeleteScope.ThisMonth);

        var db = await _context.GetConnectionAsync();
        var records = await db.Table<FinancialMonthlyEntry>().ToListAsync();
        records.Should().ContainSingle().Which.IsCancelled.Should().BeTrue();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisAndFuture_KeepsPastMonthsAndHidesFutureOnes()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry { FinancialEntryId = entry.Id, Year = 2026, Month = 5 });
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry { FinancialEntryId = entry.Id, Year = 2026, Month = 7 });

        await _service.DeleteEntryAsync(entry.Id, 2026, 6, EntryDeleteScope.ThisAndFuture);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().ContainSingle();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Should().ContainSingle();
        (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Should().BeEmpty();
        (await _service.GetMergedEntriesForMonthAsync(2027, 1)).Should().BeEmpty();

        var db = await _context.GetConnectionAsync();
        var records = await db.Table<FinancialMonthlyEntry>().ToListAsync();
        records.Should().ContainSingle().Which.Month.Should().Be(5);
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisAndFuture_RemovesPaymentsOfDeletedMonthsOnly()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, "Kept");
        await _service.AddPaymentAsync(entry.Id, 2026, 6, 30m, AprilTenth.AddMonths(2), "Deleted");

        await _service.DeleteEntryAsync(entry.Id, 2026, 5, EntryDeleteScope.ThisAndFuture);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialPayment>().ToListAsync()).Should().ContainSingle().Which.Description.Should().Be("Kept");
    }

    [Fact]
    public async Task DeleteEntryAsync_All_RemovesPayments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, AprilTenth, string.Empty);

        await _service.DeleteEntryAsync(entry.Id, 2026, 4, EntryDeleteScope.All);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialPayment>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisAndFutureOnInstallments_TruncatesRemainingInstallments()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 6);

        await _service.DeleteEntryAsync(entry.Id, 2026, 7, EntryDeleteScope.ThisAndFuture);

        (await _service.GetMergedEntriesForMonthAsync(2026, 6)).Should().ContainSingle();
        (await _service.GetMergedEntriesForMonthAsync(2026, 7)).Should().BeEmpty();
        (await _service.GetMergedEntriesForMonthAsync(2026, 9)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisAndFutureFromStartMonth_RemovesTemplate()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.DeleteEntryAsync(entry.Id, 2026, 4, EntryDeleteScope.ThisAndFuture);

        (await _service.GetEntryByIdAsync(entry.Id)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteEntryAsync_All_ForgetsTheSetupWizardRowThatCreatedIt()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        var db = await _context.GetConnectionAsync();
        await db.InsertAsync(new SetupLink { Row = SetupRows.Expense("Aluguel"), FinancialEntryId = entry.Id });

        await _service.DeleteEntryAsync(entry.Id, 2026, 8, EntryDeleteScope.All);

        (await db.Table<SetupLink>().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task DeleteEntryAsync_All_RemovesTemplateAndMonthlyRecords()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry { FinancialEntryId = entry.Id, Year = 2026, Month = 5 });

        await _service.DeleteEntryAsync(entry.Id, 2026, 8, EntryDeleteScope.All);

        (await _service.GetEntryByIdAsync(entry.Id)).Should().BeNull();
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_All_KeepsOtherEntries()
    {
        var deleted = await SaveTemplateAsync(RecurrenceType.Recurrent);
        var kept = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.DeleteEntryAsync(deleted.Id, 2026, 4, EntryDeleteScope.All);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4))
            .Should().ContainSingle().Which.FinancialEntryId.Should().Be(kept.Id);
    }

    [Fact]
    public async Task DeleteEntryAsync_FailsHalfway_ThrowsAndKeepsEveryRow()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry { FinancialEntryId = entry.Id, Year = 2026, Month = 5 });
        await _service.AddPaymentAsync(entry.Id, 2026, 5, 30m, new DateTime(2026, 5, 3), string.Empty);
        // The monthly rows go first, so the template's delete fails after they're gone.
        await FailOnAsync("BEFORE DELETE ON FinancialEntry");

        var act = () => _service.DeleteEntryAsync(entry.Id, 2026, 8, EntryDeleteScope.All);

        await act.Should().ThrowAsync<SQLiteException>();
        var db = await _context.GetConnectionAsync();
        (await _service.GetEntryByIdAsync(entry.Id)).Should().NotBeNull();
        (await db.Table<FinancialMonthlyEntry>().CountAsync()).Should().Be(1);
        (await db.Table<FinancialPayment>().CountAsync()).Should().Be(1);
    }

    // --- SaveEntryAsync amount scope ---

    [Fact]
    public async Task SaveEntryAsync_AmountThisMonth_ChangesOnlyThatMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        entry.Amount = 150m;
        entry.Description = "Academia";
        await _service.SaveEntryAsync(entry, null, 2026, 6, AmountChangeScope.ThisMonth);

        (await MonthAmountAsync(2026, 5)).Should().Be(100m);
        (await MonthAmountAsync(2026, 6)).Should().Be(150m);
        (await MonthAmountAsync(2026, 7)).Should().Be(100m);
        var stored = await _service.GetEntryByIdAsync(entry.Id);
        stored!.Amount.Should().Be(100m);
        stored.Description.Should().Be("Academia");
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisMonthBackToTemplateAmount_DropsTheMonthOverride()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 6, AmountChangeScope.ThisMonth);

        entry.Amount = 100m;
        await _service.SaveEntryAsync(entry, null, 2026, 6, AmountChangeScope.ThisMonth);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Which.OverrideAmount.Should().BeNull();
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisAndFuture_KeepsEarlierMonthsAmounts()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        entry.Amount = 120m;
        await _service.SaveEntryAsync(entry, null, 2026, 5, AmountChangeScope.ThisMonth);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 7, AmountChangeScope.ThisAndFuture);

        (await MonthAmountAsync(2026, 4)).Should().Be(100m);
        (await MonthAmountAsync(2026, 5)).Should().Be(120m);
        (await MonthAmountAsync(2026, 6)).Should().Be(100m);
        (await MonthAmountAsync(2026, 7)).Should().Be(150m);
        (await MonthAmountAsync(2027, 3)).Should().Be(150m);
        (await _service.GetEntryByIdAsync(entry.Id))!.Amount.Should().Be(150m);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisAndFuture_DropsLaterMonthOverrides()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        entry.Amount = 120m;
        await _service.SaveEntryAsync(entry, null, 2026, 9, AmountChangeScope.ThisMonth);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 6, AmountChangeScope.ThisAndFuture);

        (await MonthAmountAsync(2026, 9)).Should().Be(150m);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisAndFutureOnInstallments_KeepsEarlierInstallmentsOnly()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 3);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 5, AmountChangeScope.ThisAndFuture);

        (await MonthAmountAsync(2026, 4)).Should().Be(100m);
        (await MonthAmountAsync(2026, 5)).Should().Be(150m);
        (await MonthAmountAsync(2026, 6)).Should().Be(150m);
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().ContainSingle().Which.Month.Should().Be(4);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisAndFutureFromStartMonth_ChangesEveryMonth()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 4, AmountChangeScope.ThisAndFuture);

        (await MonthAmountAsync(2026, 4)).Should().Be(150m);
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveEntryAsync_AmountAllMonths_DropsMonthOverrides()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        entry.Amount = 120m;
        await _service.SaveEntryAsync(entry, null, 2026, 5, AmountChangeScope.ThisMonth);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 7, AmountChangeScope.All);

        (await MonthAmountAsync(2026, 4)).Should().Be(150m);
        (await MonthAmountAsync(2026, 5)).Should().Be(150m);
        (await MonthAmountAsync(2026, 8)).Should().Be(150m);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisMonthOnOneTime_ChangesTheTemplate()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.OneTime);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 4, AmountChangeScope.ThisMonth);

        (await _service.GetEntryByIdAsync(entry.Id))!.Amount.Should().Be(150m);
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveEntryAsync_AmountThisMonthOnPaidMonth_KeepsItPaidWithTheNewAmount()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SetEntryStatusAsync(entry.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, null, 2026, 5, AmountChangeScope.ThisMonth);

        var may = (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Single();
        may.IsPaid.Should().BeTrue();
        may.PaidAmount.Should().Be(150m);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountScopeWithCategories_ReplacesThem()
    {
        var (health, children, _) = await SaveThreeCategoriesAsync();
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);

        entry.Amount = 150m;
        await _service.SaveEntryAsync(entry, [children.Id, health.Id], 2026, 5, AmountChangeScope.ThisMonth);

        (await _service.GetEntryCategoryIdsAsync(entry.Id)).Should().Equal(children.Id, health.Id);
    }

    [Fact]
    public async Task SaveEntryAsync_AmountScopeFailsHalfway_ThrowsAndKeepsEveryRow()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        // The earlier months get their amount first, so the template's update fails after they're written.
        await FailOnAsync("BEFORE UPDATE ON FinancialEntry");

        entry.Amount = 150m;
        var act = () => _service.SaveEntryAsync(entry, null, 2026, 7, AmountChangeScope.ThisAndFuture);

        await act.Should().ThrowAsync<SQLiteException>();
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().CountAsync()).Should().Be(0);
        (await MonthAmountAsync(2026, 8)).Should().Be(100m);
    }

    // --- Failed writes ---

    [Fact]
    public async Task SaveEntryAsync_WriteFails_Throws()
    {
        await FailOnAsync("BEFORE INSERT ON FinancialEntry");

        var act = () => _service.SaveEntryAsync(new FinancialEntry { Description = "Aluguel", Amount = 1000, StartDate = DateTime.Today });

        await act.Should().ThrowAsync<SQLiteException>();
    }

    [Fact]
    public async Task AddPaymentAsync_PaymentInsertFails_ThrowsAndLeavesMonthUnpaid()
    {
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await FailOnAsync("BEFORE INSERT ON FinancialPayment");

        var act = () => _service.AddPaymentAsync(entry.Id, 2026, 4, 30m, new DateTime(2026, 4, 3), string.Empty);

        await act.Should().ThrowAsync<SQLiteException>();
        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialMonthlyEntry>().CountAsync()).Should().Be(0);
    }

    // --- Credit card bill ---

    [Fact]
    public async Task GetMergedEntries_OutcomeOnCreditCard_FallsDueWithTheBillInsteadOfItsOwnDueDay()
    {
        var card = await SaveCardAsync(billDueDay: 10);
        await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 25, paymentSourceId: card.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.IsOnCreditCardBill.Should().BeTrue();
        projection.DueDate.Should().Be(new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Local));
        projection.ShowsDueDate.Should().BeFalse();
    }

    [Fact]
    public async Task GetMergedEntries_CreditCardWithoutBillDueDay_OutcomeHasNoDueDate()
    {
        var card = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 25, paymentSourceId: card.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.DueDate.Should().BeNull();
    }

    [Fact]
    public async Task GetMergedEntries_BillDueDayPastEndOfMonth_FallsOnLastDay()
    {
        var card = await SaveCardAsync(billDueDay: 31);
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.DueDate.Should().Be(new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Local));
    }

    [Fact]
    public async Task GetMergedEntries_OutcomeOnCreditCard_ResolvesBillPaymentAccount()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _paymentSourceService.SaveAsync(account);
        var card = await SaveCardAsync(billPaymentSourceId: account.Id);
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.BillPaymentAccount!.Name.Should().Be("Itaú");
    }

    [Fact]
    public async Task GetMergedEntries_IncomeOnCreditCard_KeepsItsOwnDueDateAndIsNotOnTheBill()
    {
        var card = await SaveCardAsync(billDueDay: 10);
        var refund = await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 25, paymentSourceId: card.Id);
        refund.EntryType = FinancialEntryType.Income;
        await _service.SaveEntryAsync(refund);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.IsOnCreditCardBill.Should().BeFalse();
        projection.DueDate.Should().Be(new DateTime(2026, 4, 25, 0, 0, 0, DateTimeKind.Local));
        projection.BillPaymentAccount.Should().BeNull();
    }

    [Fact]
    public async Task GetMergedEntries_OutcomeOnBankAccount_KeepsItsOwnDueDate()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _paymentSourceService.SaveAsync(account);
        await SaveTemplateAsync(RecurrenceType.Recurrent, dueDay: 25, paymentSourceId: account.Id);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();

        projection.IsOnCreditCardBill.Should().BeFalse();
        projection.DueDate.Should().Be(new DateTime(2026, 4, 25, 0, 0, 0, DateTimeKind.Local));
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_Paid_PaysEveryOutcomeOnTheCardThatMonth()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        var market = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var entries = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        entries.Should().OnlyContain(e => e.IsPaid);
        entries.Select(e => e.FinancialEntryId).Should().BeEquivalentTo([netflix.Id, market.Id]);
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_FailsHalfway_ThrowsAndPaysNothing()
    {
        var card = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        var market = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await FailOnAsync($"BEFORE INSERT ON FinancialMonthlyEntry WHEN NEW.FinancialEntryId = {market.Id}");

        var act = () => _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        await act.Should().ThrowAsync<SQLiteException>();
        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().OnlyContain(e => !e.IsPaid);
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_Paid_LeavesOtherCardsAccountsAndMonthsPending()
    {
        var card = await SaveCardAsync();
        var otherCard = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        var onOtherCard = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: otherCard.Id);
        var unlinked = await SaveTemplateAsync(RecurrenceType.Recurrent);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var april = await _service.GetMergedEntriesForMonthAsync(2026, 4);
        april.Single(e => e.FinancialEntryId == onOtherCard.Id).IsPending.Should().BeTrue();
        april.Single(e => e.FinancialEntryId == unlinked.Id).IsPending.Should().BeTrue();
        (await _service.GetMergedEntriesForMonthAsync(2026, 5)).Should().OnlyContain(e => e.IsPending);
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_Paid_DoesNotPayIncomesOnTheCard()
    {
        var card = await SaveCardAsync();
        var refund = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        refund.EntryType = FinancialEntryType.Income;
        await _service.SaveEntryAsync(refund);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single().IsPending.Should().BeTrue();
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_Paid_SettlesPartiallyPaidEntriesKeepingTheirPayments()
    {
        var card = await SaveCardAsync();
        var market = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await _service.AddPaymentAsync(market.Id, 2026, 4, 40m, AprilTenth, string.Empty);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var projection = (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Single();
        projection.IsPaid.Should().BeTrue();
        projection.PaidAmount.Should().Be(100m);
        (await _service.GetPaymentsAsync(market.Id, 2026, 4)).Should().ContainSingle();
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_Pending_ResetsEveryOutcomeOnTheCard()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        var market = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await _service.SetEntryStatusAsync(netflix.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);
        await _service.AddPaymentAsync(market.Id, 2026, 4, 40m, AprilTenth, string.Empty);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Pending);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().OnlyContain(e => e.IsPending && e.PaidAmount == 0);
        (await _service.GetPaymentsAsync(market.Id, 2026, 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task SetCreditCardBillStatusAsync_SkipsEntriesCancelledThatMonth()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await _service.DeleteEntryAsync(netflix.Id, 2026, 4, EntryDeleteScope.ThisMonth);

        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        (await _service.GetMergedEntriesForMonthAsync(2026, 4)).Should().BeEmpty();
    }

    // --- GetUsedCreditLimitsAsync ---

    [Fact]
    public async Task GetUsedCreditLimitsAsync_CardWithoutEntries_ReturnsZeroForEveryCard()
    {
        var card = await SaveCardAsync();
        var otherCard = await SaveCardAsync();

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used.Should().BeEquivalentTo(new Dictionary<int, decimal> { [card.Id] = 0m, [otherCard.Id] = 0m });
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_RecurrentOutcome_CountsEveryUnpaidMonthUpToTheGivenOne()
    {
        var card = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 6);

        used[card.Id].Should().Be(300m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_PaidMonths_FreeTheLimit()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await _service.SetCreditCardBillStatusAsync(card.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);
        await _service.SetEntryStatusAsync(netflix.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 6);

        used[card.Id].Should().Be(100m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_PartialPayment_CountsOnlyWhatIsLeft()
    {
        var card = await SaveCardAsync();
        var market = await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);
        await _service.AddPaymentAsync(market.Id, 2026, 4, 40m, AprilTenth, string.Empty);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used[card.Id].Should().Be(60m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_PaidMoreThanPlanned_FreesTheWholeLimit()
    {
        var card = await SaveCardAsync();
        var market = await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);
        await _service.AddPaymentAsync(market.Id, 2026, 4, 150m, AprilTenth, string.Empty);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used[card.Id].Should().Be(0m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_Installments_CountsTheInstallmentsStillToCome()
    {
        var card = await SaveCardAsync();
        var phone = await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 5, paymentSourceId: card.Id);
        await _service.SetEntryStatusAsync(phone.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used[card.Id].Should().Be(400m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_InstallmentsStartingLater_AlreadyTakeUpTheLimit()
    {
        var card = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Installments, totalInstallments: 3, paymentSourceId: card.Id);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 3);

        used[card.Id].Should().Be(300m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_RecurrentAndOneTimeOfLaterMonths_DoNotCountYet()
    {
        var card = await SaveCardAsync();
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 3);

        used[card.Id].Should().Be(0m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_SkipsMonthsDeletedAndEndedEntries()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        await _service.DeleteEntryAsync(netflix.Id, 2026, 4, EntryDeleteScope.ThisMonth);
        await _service.DeleteEntryAsync(netflix.Id, 2026, 6, EntryDeleteScope.ThisAndFuture);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 8);

        used[card.Id].Should().Be(100m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_UsesTheMonthsOverriddenAmount()
    {
        var card = await SaveCardAsync();
        var netflix = await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);
        await _service.SaveMonthlyEntryAsync(new FinancialMonthlyEntry
        {
            FinancialEntryId = netflix.Id,
            Year = 2026,
            Month = 4,
            OverrideAmount = 70m
        });

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used[card.Id].Should().Be(70m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_IgnoresIncomesOtherSourcesAndOtherCards()
    {
        var card = await SaveCardAsync();
        var otherCard = await SaveCardAsync();
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _paymentSourceService.SaveAsync(account);
        var refund = await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);
        refund.EntryType = FinancialEntryType.Income;
        await _service.SaveEntryAsync(refund);
        await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: account.Id);
        await SaveTemplateAsync(RecurrenceType.OneTime);
        await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: otherCard.Id);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 4);

        used.Should().BeEquivalentTo(new Dictionary<int, decimal> { [card.Id] = 0m, [otherCard.Id] = 100m });
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_MonthRecordsOfOtherSources_DoNotCount()
    {
        var card = await SaveCardAsync();
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _paymentSourceService.SaveAsync(account);
        var netflix = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: card.Id);
        var rent = await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: account.Id);
        await _service.SetEntryStatusAsync(netflix.Id, 2026, 4, FinancialMonthlyEntryStatus.Paid);
        await _service.SetEntryStatusAsync(rent.Id, 2026, 5, FinancialMonthlyEntryStatus.Paid);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 5);

        used[card.Id].Should().Be(100m);
    }

    [Fact]
    public async Task GetUsedCreditLimitsAsync_NoCreditCards_ReturnsEmpty()
    {
        var account = new PaymentSource { Name = "Itaú", Type = PaymentSourceType.BankAccount };
        await _paymentSourceService.SaveAsync(account);
        await SaveTemplateAsync(RecurrenceType.Recurrent, paymentSourceId: account.Id);

        var used = await _service.GetUsedCreditLimitsAsync(2026, 5);

        used.Should().BeEmpty();
    }

    // --- Cached categories and payment sources ---

    [Fact]
    public async Task GetMergedEntries_CategoryRenamedAfterAMonthLoaded_ShowsTheNewName()
    {
        var category = new FinancialCategory { Name = "Moradia", Icon = "🏠", Color = "#1E88E5" };
        await _categoryService.SaveAsync(category);
        var rent = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(rent, [category.Id]);
        await _service.GetMergedEntriesForMonthAsync(2026, 4);

        await _categoryService.SaveAsync(new FinancialCategory { Id = category.Id, Name = "Casa", Icon = "🏠", Color = "#1E88E5" });
        var result = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        result.Single().Category!.Name.Should().Be("Casa");
    }

    [Fact]
    public async Task GetMergedEntries_CardAddedAfterAMonthLoaded_PutsItsEntriesOnTheBill()
    {
        await _service.GetMergedEntriesForMonthAsync(2026, 4);

        var card = await SaveCardAsync(billDueDay: 10);
        await SaveTemplateAsync(RecurrenceType.OneTime, paymentSourceId: card.Id);
        var result = await _service.GetMergedEntriesForMonthAsync(2026, 4);

        result.Single().IsOnCreditCardBill.Should().BeTrue();
    }

    // --- Indexes ---

    [Theory]
    [InlineData("SELECT * FROM FinancialMonthlyEntry WHERE Year = 2026 AND Month = 4", DatabaseContext.MonthIndex)]
    [InlineData("SELECT * FROM FinancialMonthlyEntry WHERE FinancialEntryId = 1", DatabaseContext.MonthlyEntryTemplateIndex)]
    [InlineData("SELECT * FROM FinancialPayment WHERE FinancialMonthlyEntryId = 1", DatabaseContext.PaymentMonthlyEntryIndex)]
    [InlineData("SELECT * FROM FinancialCategoryEntry WHERE FinancialEntryId = 1", DatabaseContext.CategoryEntryEntryIndex)]
    [InlineData("SELECT * FROM FinancialCategoryEntry WHERE FinancialCategoryId = 1", DatabaseContext.CategoryEntryCategoryIndex)]
    public async Task CreateIndexesAsync_FrequentLookups_UseAnIndex(string query, string expectedIndex)
    {
        var db = await _context.GetConnectionAsync();

        var plan = await db.QueryAsync<QueryPlanStep>($"EXPLAIN QUERY PLAN {query}");

        plan.Select(p => p.detail).Should().ContainMatch($"*USING INDEX {expectedIndex}*");
    }

    // Makes the given write fail, as a full disk or a killed app would.
    private async Task FailOnAsync(string triggerEvent)
    {
        var db = await _context.GetConnectionAsync();
        await db.ExecuteAsync($"CREATE TRIGGER FailWrite {triggerEvent} BEGIN SELECT RAISE(ABORT, 'write failed'); END");
    }

    private async Task<PaymentSource> SaveCardAsync(int? billDueDay = null, int? billPaymentSourceId = null)
    {
        var card = new PaymentSource
        {
            Name = "Nubank",
            Type = PaymentSourceType.CreditCard,
            BillDueDay = billDueDay,
            BillPaymentSourceId = billPaymentSourceId
        };
        await _paymentSourceService.SaveAsync(card);
        return card;
    }

    // --- SaveEntryAsync categories ---

    [Fact]
    public async Task SaveEntryAsync_NewCategoryIds_ReplacesTheEntrysCategories()
    {
        var (health, children, leisure) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id, children.Id]);

        await _service.SaveEntryAsync(template, [leisure.Id, health.Id]);

        (await _service.GetEntryCategoryIdsAsync(template.Id)).Should().Equal(leisure.Id, health.Id);
    }

    [Fact]
    public async Task SaveEntryAsync_NullCategoryIds_KeepsTheEntrysCategories()
    {
        var (health, children, _) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id, children.Id]);

        template.Amount = 250m;
        await _service.SaveEntryAsync(template);

        (await _service.GetEntryCategoryIdsAsync(template.Id)).Should().Equal(health.Id, children.Id);
    }

    [Fact]
    public async Task SaveEntryAsync_EmptyCategoryIds_LeavesTheEntryUncategorized()
    {
        var (health, _, _) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id]);

        await _service.SaveEntryAsync(template, []);

        (await _service.GetEntryCategoryIdsAsync(template.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteEntryAsync_AllMonths_RemovesItsCategoryLinks()
    {
        var (health, _, _) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id]);

        await _service.DeleteEntryAsync(template.Id, 2026, 4, EntryDeleteScope.All);

        var db = await _context.GetConnectionAsync();
        (await db.Table<FinancialCategoryEntry>().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task DeleteEntryAsync_ThisMonthOnly_KeepsItsCategories()
    {
        var (health, _, _) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id]);

        await _service.DeleteEntryAsync(template.Id, 2026, 4, EntryDeleteScope.ThisMonth);

        (await _service.GetEntryCategoryIdsAsync(template.Id)).Should().Equal(health.Id);
    }

    // --- GetCategoryReportAsync ---

    [Fact]
    public async Task GetCategoryReportAsync_EntryWithSeveralCategories_CountsInEachButOnceInTheMonthTotal()
    {
        var (health, children, _) = await SaveThreeCategoriesAsync();
        var pharmacy = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(pharmacy, [health.Id, children.Id]);
        var school = await SaveTemplateAsync(RecurrenceType.Recurrent);
        school.Amount = 300m;
        await _service.SaveEntryAsync(school, [children.Id]);

        var report = await _service.GetCategoryReportAsync(2026, 4);

        report.Totals.Select(t => (t.Category!.Name, t.Amount, t.EntryCount)).Should().Equal(
            ("Filhos", 400m, 2),
            ("Saúde", 100m, 1));
        report.TotalOutcomes.Should().Be(400m);
    }

    [Fact]
    public async Task GetCategoryReportAsync_EntryWithSeveralCategories_IsListedUnderEachLargestFirst()
    {
        var (health, children, _) = await SaveThreeCategoriesAsync();
        var pharmacy = await SaveTemplateAsync(RecurrenceType.Recurrent);
        pharmacy.Description = "Pharmacy";
        await _service.SaveEntryAsync(pharmacy, [health.Id, children.Id]);
        var school = await SaveTemplateAsync(RecurrenceType.Recurrent);
        school.Description = "School";
        school.Amount = 300m;
        await _service.SaveEntryAsync(school, [children.Id]);
        await SaveTemplateAsync(RecurrenceType.Recurrent);

        var report = await _service.GetCategoryReportAsync(2026, 4);

        report.Totals.Select(t => (t.Category?.Name, string.Join(", ", t.Entries.Select(e => e.Description)))).Should().Equal(
            ("Filhos", "School, Pharmacy"),
            ("Saúde", "Pharmacy"),
            (null, "Gym"));
    }

    [Fact]
    public async Task GetCategoryReportAsync_UncategorizedAndIncomes_GroupsThemApartWithIncomesFirst()
    {
        await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(new FinancialEntry
        {
            Description = "Salary",
            Amount = 5000m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = RecurrenceType.Recurrent,
            EntryType = FinancialEntryType.Income
        });

        var report = await _service.GetCategoryReportAsync(2026, 4);

        report.Totals.Should().Equal(
            new CategoryTotal(FinancialEntryType.Income, null, 5000m, 1),
            new CategoryTotal(FinancialEntryType.Outcome, null, 100m, 1));
        report.TotalIncomes.Should().Be(5000m);
        report.TotalOutcomes.Should().Be(100m);
    }

    [Fact]
    public async Task GetCategoryReportAsync_PaidAboveThePlan_CountsWhatWasPaid()
    {
        var (health, _, _) = await SaveThreeCategoriesAsync();
        var template = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(template, [health.Id]);
        await _service.SetPaidAmountAsync(template.Id, 2026, 4, 180m);

        var report = await _service.GetCategoryReportAsync(2026, 4);

        report.Totals.Single().Amount.Should().Be(180m);
    }

    // --- MigrateCategoryLinksAsync ---

    [Fact]
    public async Task MigrateCategoryLinksAsync_LegacyCategoryIdColumn_LinksEachEntryToItsCategory()
    {
        var (health, _, _) = await SaveThreeCategoriesAsync();
        var db = await _context.GetConnectionAsync();
        await db.ExecuteAsync("ALTER TABLE FinancialEntry ADD COLUMN CategoryId INTEGER");
        var withCategory = await SaveTemplateAsync(RecurrenceType.Recurrent);
        var withDeletedCategory = await SaveTemplateAsync(RecurrenceType.Recurrent);
        var uncategorized = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await db.ExecuteAsync("UPDATE FinancialEntry SET CategoryId = ? WHERE Id = ?", health.Id, withCategory.Id);
        await db.ExecuteAsync("UPDATE FinancialEntry SET CategoryId = 999 WHERE Id = ?", withDeletedCategory.Id);

        await DatabaseContext.MigrateCategoryLinksAsync(db);

        (await _service.GetEntryCategoryIdsAsync(withCategory.Id)).Should().Equal(health.Id);
        (await _service.GetEntryCategoryIdsAsync(withDeletedCategory.Id)).Should().BeEmpty();
        (await _service.GetEntryCategoryIdsAsync(uncategorized.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task MigrateCategoryLinksAsync_LegacyCategoryNameColumn_LinksByName()
    {
        var (_, children, _) = await SaveThreeCategoriesAsync();
        var db = await _context.GetConnectionAsync();
        await db.ExecuteAsync("ALTER TABLE FinancialEntry ADD COLUMN Category TEXT");
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await db.ExecuteAsync("UPDATE FinancialEntry SET Category = 'Filhos' WHERE Id = ?", entry.Id);

        await DatabaseContext.MigrateCategoryLinksAsync(db);

        (await _service.GetEntryCategoryIdsAsync(entry.Id)).Should().Equal(children.Id);
    }

    [Fact]
    public async Task MigrateCategoryLinksAsync_EntryAlreadyLinked_KeepsItsLinks()
    {
        var (health, children, _) = await SaveThreeCategoriesAsync();
        var db = await _context.GetConnectionAsync();
        await db.ExecuteAsync("ALTER TABLE FinancialEntry ADD COLUMN CategoryId INTEGER");
        var entry = await SaveTemplateAsync(RecurrenceType.Recurrent);
        await _service.SaveEntryAsync(entry, [children.Id]);
        await db.ExecuteAsync("UPDATE FinancialEntry SET CategoryId = ? WHERE Id = ?", health.Id, entry.Id);

        await DatabaseContext.MigrateCategoryLinksAsync(db);

        (await _service.GetEntryCategoryIdsAsync(entry.Id)).Should().Equal(children.Id);
    }

    private async Task<(FinancialCategory Health, FinancialCategory Children, FinancialCategory Leisure)> SaveThreeCategoriesAsync()
    {
        var health = new FinancialCategory { Name = "Saúde" };
        var children = new FinancialCategory { Name = "Filhos" };
        var leisure = new FinancialCategory { Name = "Lazer" };
        await _categoryService.SaveAsync(health);
        await _categoryService.SaveAsync(children);
        await _categoryService.SaveAsync(leisure);
        return (health, children, leisure);
    }

    private async Task<PaymentSource> SaveSourceAsync(string name, PaymentSourceType type = PaymentSourceType.BankAccount)
    {
        var source = new PaymentSource { Name = name, Type = type };
        await _paymentSourceService.SaveAsync(source);
        return source;
    }

    // The planned amount of the only entry in the month.
    private async Task<decimal> MonthAmountAsync(int year, int month) =>
        (await _service.GetMergedEntriesForMonthAsync(year, month)).Single().PlannedOrEffectiveAmount;

    private async Task<FinancialEntry> SaveTemplateAsync(RecurrenceType recurrence, int? totalInstallments = null, int? dueDay = null, int? paymentSourceId = null)
    {
        var entry = new FinancialEntry
        {
            Description = "Gym",
            Amount = 100m,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local),
            Recurrence = recurrence,
            TotalInstallments = totalInstallments,
            EntryType = FinancialEntryType.Outcome,
            DueDay = dueDay,
            PaymentSourceId = paymentSourceId
        };
        await _service.SaveEntryAsync(entry);
        return entry;
    }

    // Mirrors the columns of SQLite's EXPLAIN QUERY PLAN, whose names are lowercase.
    private sealed class QueryPlanStep
    {
        public string detail { get; set; } = string.Empty;
    }
}
