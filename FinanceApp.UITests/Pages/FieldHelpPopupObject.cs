using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;

namespace FinanceApp.UITests.Pages;

/// <summary>
/// The popup a field's "?" button opens on the entry page.
/// </summary>
public class FieldHelpPopupObject
{
    private static readonly By Title = AppSession.AutomationId("FieldHelpTitleLabel");
    private static readonly By ItemTitle = AppSession.AutomationId("FieldHelpItemTitleLabel");
    private static readonly By CloseButton = AppSession.AutomationId("CloseFieldHelpButton");

    private readonly AppSession _session;

    public FieldHelpPopupObject(AppSession session)
    {
        _session = session;
    }

    public FieldHelpPopupObject WaitUntilOpen()
    {
        _session.WaitForVisible(CloseButton);
        return this;
    }

    public string TitleText => _session.WaitForVisible(Title).Text;

    /// <summary>
    /// The options explained, read while scrolling since they can outgrow a small screen.
    /// </summary>
    public IReadOnlyList<string> ItemTitles => _session.TextsWhileScrollingDown(ItemTitle);

    public void Close()
    {
        _session.Tap(CloseButton);
        _session.WaitForGone(CloseButton);
    }
}
