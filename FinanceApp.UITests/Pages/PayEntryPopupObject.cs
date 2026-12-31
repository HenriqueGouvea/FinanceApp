using System.Globalization;
using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;

namespace FinanceApp.UITests.Pages;

/// <summary>
/// The popup "Pagar"/"Receber" opens when it has something to ask: the actual amount of an estimated entry and/or the
/// account of an entry without one.
/// </summary>
public class PayEntryPopupObject
{
    private static readonly By AmountEntry = AppSession.AutomationId("PayEntryAmountEntry");
    private static readonly By SourcePicker = AppSession.AutomationId("PaymentSourceChoicePicker");
    private static readonly By ConfirmButton = AppSession.AutomationId("ConfirmPayEntryButton");
    private static readonly By CancelButton = AppSession.AutomationId("CancelPayEntryButton");

    private readonly AppSession _session;

    public PayEntryPopupObject(AppSession session)
    {
        _session = session;
    }

    public PayEntryPopupObject WaitUntilOpen()
    {
        _session.WaitForVisible(ConfirmButton);
        return this;
    }

    public bool AsksAmount => _session.IsVisible(AmountEntry);
    public bool AsksSource => _session.IsVisible(SourcePicker);
    public string AmountText => _session.WaitForVisible(AmountEntry).Text;
    public bool CanConfirm => _session.WaitForVisible(ConfirmButton).Enabled;

    /// <summary>
    /// Masked as currency: typed digits are read as cents.
    /// </summary>
    public PayEntryPopupObject EnterAmount(decimal amount)
    {
        var entry = _session.WaitForVisible(AmountEntry);
        entry.Clear();
        entry.SendKeys(decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AmountEntry, AppFormat.Money(amount));
        _session.CloseKeyboardWithDone();
        return this;
    }

    public PayEntryPopupObject SelectSource(string name)
    {
        PickSource(_session, name);
        return this;
    }

    public void Confirm()
    {
        _session.Tap(ConfirmButton);
        _session.WaitForGone(ConfirmButton);
    }

    public void Cancel()
    {
        _session.Tap(CancelButton);
        _session.WaitForGone(CancelButton);
    }

    internal static void PickSource(AppSession session, string name)
    {
        session.Tap(SourcePicker);
        session.Tap(AppSession.Text(name));
        session.WaitForText(SourcePicker, name);
    }
}
