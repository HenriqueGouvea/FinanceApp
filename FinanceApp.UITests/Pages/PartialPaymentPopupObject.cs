using System.Globalization;
using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;

namespace FinanceApp.UITests.Pages;

/// <summary>
/// The "Pagar parcial" / "Receber parcial" popup opened from the entry actions menu.
/// </summary>
public class PartialPaymentPopupObject
{
    private static readonly By Title = AppSession.AutomationId("PartialPaymentTitleLabel");
    private static readonly By Description = AppSession.AutomationId("PartialPaymentDescriptionLabel");
    private static readonly By Progress = AppSession.AutomationId("PartialPaymentProgressLabel");
    private static readonly By NewTotal = AppSession.AutomationId("PartialPaymentNewTotalLabel");
    private static readonly By AmountEntry = AppSession.AutomationId("PartialPaymentAmountEntry");
    private static readonly By OverBudget = AppSession.AutomationId("PartialPaymentOverBudgetLabel");
    private const string PaymentDescriptionEntryId = "PartialPaymentDescriptionEntry";
    private const string SaveButtonId = "SavePartialPaymentButton";
    private const string CancelButtonId = "CancelPartialPaymentButton";

    private readonly AppSession _session;

    public PartialPaymentPopupObject(AppSession session)
    {
        _session = session;
    }

    /// <summary>
    /// The popup focuses the amount on open, which brings the keyboard up a moment later. It is closed here with
    /// "Done": hiding it later, while it is still coming up, can press Back and dismiss the popup.
    /// </summary>
    public PartialPaymentPopupObject WaitUntilOpen()
    {
        _session.WaitForVisible(AmountEntry);
        _session.CloseKeyboardWithDoneOnceShown();
        return this;
    }

    public string TitleText => _session.WaitForVisible(Title).Text;
    public string DescriptionText => _session.WaitForVisible(Description).Text;
    public string ProgressText => _session.WaitForVisible(Progress).Text;
    public string NewTotalText => _session.WaitForVisible(NewTotal).Text;
    /// <summary>
    /// The "▲ R$ 50,00 acima do previsto" warning under the new total, or null while within the planned amount.
    /// </summary>
    public string? OverBudgetText => _session.Driver.FindElements(OverBudget).FirstOrDefault(e => e.Displayed)?.Text;

    public PartialPaymentPopupObject EnterPaymentDescription(string description)
    {
        var entry = _session.ScrollTo(PaymentDescriptionEntryId);
        entry.Clear();
        entry.SendKeys(description);
        _session.WaitForText(AppSession.AutomationId(PaymentDescriptionEntryId), description);
        _session.CloseKeyboardWithDone();
        return this;
    }

    /// <summary>
    /// Masked as currency: typed digits are read as cents.
    /// </summary>
    public PartialPaymentPopupObject EnterAmount(decimal amount)
    {
        var entry = _session.WaitForVisible(AmountEntry);
        entry.Clear();
        entry.SendKeys(decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AmountEntry, AppFormat.Money(amount));
        _session.CloseKeyboardWithDone();
        return this;
    }

    /// <summary>
    /// Picks the account, card or voucher this payment was made with.
    /// </summary>
    public PartialPaymentPopupObject SelectSource(string name)
    {
        _session.CloseKeyboardWithDone();
        PayEntryPopupObject.PickSource(_session, name);
        return this;
    }

    public void Save()
    {
        _session.CloseKeyboardWithDone();
        _session.ScrollToAndTap(SaveButtonId);
        _session.WaitForGone(AppSession.AutomationId(SaveButtonId));
    }

    public void Cancel()
    {
        _session.CloseKeyboardWithDone();
        _session.ScrollToAndTap(CancelButtonId);
        _session.WaitForGone(AppSession.AutomationId(CancelButtonId));
    }
}
