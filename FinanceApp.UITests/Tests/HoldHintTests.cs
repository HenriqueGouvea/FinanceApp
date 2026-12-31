using FinanceApp.UITests.Infrastructure;
using FluentAssertions;

namespace FinanceApp.UITests.Tests;

/// <summary>
/// The card that teaches the long press. When it leaves is covered by the MainViewModel tests.
/// </summary>
[Collection(E2ECollection.Name)]
[Trait("Category", "E2E")]
public sealed class HoldHintTests : E2ETestBase
{
    public HoldHintTests(AppiumServerFixture server) : base(server, data => data.AddEntry("Internet E2E", 120m), showHoldHint: true)
    {
    }

    [Fact]
    public void HoldEntry_HintShown_LeavesForGood()
    {
        MainPage.WaitFor(() => MainPage.IsHoldHintVisible);
        var rowTop = MainPage.EntryTop("Internet E2E");

        MainPage.RevealActions("Internet E2E");
        MainPage.TapSummaryBar();
        MainPage.WaitForActionsHidden();
        MainPage.WaitFor(() => !MainPage.IsHoldHintVisible);
        // The list takes the card's place instead of leaving a gap.
        MainPage.WaitFor(() => MainPage.EntryTop("Internet E2E") < rowTop);

        Session.Relaunch();
        MainPage.WaitUntilLoaded().WaitForEntry("Internet E2E");
        MainPage.IsHoldHintVisible.Should().BeFalse();
    }
}
