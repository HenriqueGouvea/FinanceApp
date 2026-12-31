using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;

namespace FinanceApp.UITests.Pages;

/// <summary>
/// The popup a field's "?" button opens on the entry page.
/// </summary>
public class FieldHelpPopupObject
{
    private static readonly By Title = AppSession.AutomationId("FieldHelpTitleLabel");
    private const string ItemTitleId = "FieldHelpItemTitleLabel";
    private const string TipId = "FieldHelpTipLabel";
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
    /// Whether an option is explained, scrolling the text to it: it can outgrow a small screen.
    /// </summary>
    public bool Explains(string option) => _session.TryScrollToTextEnding(ItemTitleId, option) is not null;

    /// <summary>
    /// The tip, the last thing in the popup, scrolled into view.
    /// </summary>
    public string TipText => _session.ScrollTo(TipId).Text;

    /// <summary>
    /// The height of the part of "Entendi" on screen: less than the button's own when the popup's edge cuts it.
    /// </summary>
    public int CloseButtonVisibleHeight => _session.WaitForVisible(CloseButton).Size.Height;

    public void Close()
    {
        _session.Tap(CloseButton);
        _session.WaitForGone(CloseButton);
    }
}
