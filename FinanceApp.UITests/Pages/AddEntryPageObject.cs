using System.Globalization;
using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace FinanceApp.UITests.Pages;

public class AddEntryPageObject
{
    private static readonly By Title = AppSession.AutomationId("EntryPageTitleLabel");
    private static readonly By BackButton = AppSession.AutomationId("BackButton");
    private static readonly By DescriptionEntry = AppSession.AutomationId("DescriptionEntry");
    private static readonly By EntryTypeToggle = AppSession.AutomationId("EntryTypeToggle");
    private static readonly By SelectIncomeButton = AppSession.AutomationId("SelectIncomeButton");
    private static readonly By SelectOutcomeButton = AppSession.AutomationId("SelectOutcomeButton");
    private const string RecurrencePickerId = "RecurrencePicker";
    private static readonly By RecurrencePicker = AppSession.AutomationId(RecurrencePickerId);
    private static readonly By InstallmentsEntry = AppSession.AutomationId("InstallmentsEntry");
    private static readonly By CurrentInstallmentEntry = AppSession.AutomationId("CurrentInstallmentEntry");
    private static readonly By CurrentInstallmentHint = AppSession.AutomationId("CurrentInstallmentHintLabel");
    private static readonly By AnnualInstallmentsEntry = AppSession.AutomationId("AnnualInstallmentsEntry");
    private static readonly By AmountEntry = AppSession.AutomationId("AmountEntry");
    private static readonly By InstallmentsTotal = AppSession.AutomationId("InstallmentsTotalLabel");
    private const string CategoryChipsId = "CategoryChips";
    private const string CategoryChipLabelId = "CategoryChipLabel";
    private const string DueDayPickerId = "DueDayPicker";
    private const string CreditCardBillDueHintId = "CreditCardBillDueHintLabel";
    private const string PaymentSourcePickerId = "PaymentSourcePicker";
    private const string PaymentSourcePickerLabelId = "PaymentSourcePickerLabel";
    private const string CreditCardChoiceHintId = "CreditCardChoiceHintLabel";
    private const string EstimatedSwitchId = "EstimatedSwitch";
    private const string PartialPaymentSwitchId = "PartialPaymentSwitch";
    private const string PaidAmountEntryId = "PaidAmountEntry";
    private const string PaidAmountLabelId = "PaidAmountLabel";
    private const string PaymentsHeaderId = "PaymentsHeaderLabel";
    private static readonly By PaymentRow = AppSession.AutomationId("PaymentRow");
    private static readonly By PaymentDate = AppSession.AutomationId("PaymentDateLabel");
    private static readonly By PaymentDescription = AppSession.AutomationId("PaymentDescriptionLabel");
    private static readonly By PaymentSource = AppSession.AutomationId("PaymentSourceLabel");
    private const string SettlementNoteId = "SettlementNoteLabel";
    private static readonly By PaymentAmount = AppSession.AutomationId("PaymentAmountLabel");
    private static readonly By DeletePaymentButton = AppSession.AutomationId("DeletePaymentButton");
    private const string SaveButtonId = "SaveEntryButton";
    private const string CancelButtonId = "CancelEntryButton";

    private readonly AppSession _session;

    public AddEntryPageObject(AppSession session)
    {
        _session = session;
    }

    public AddEntryPageObject WaitUntilOpen()
    {
        _session.WaitForVisible(DescriptionEntry);
        return this;
    }

    public bool IsOpen => _session.IsVisible(DescriptionEntry);

    public string TitleText => _session.WaitForVisible(Title).Text;

    public string DescriptionText => _session.WaitForVisible(DescriptionEntry).Text;

    /// <summary>
    /// Waits for the description field to take the focus, which the page requests once its navigation ends.
    /// </summary>
    public AddEntryPageObject WaitForDescriptionFocus()
    {
        _session.WaitFor(() => _session.WaitForVisible(DescriptionEntry).GetAttribute("focused") == "true",
            "the description field to be focused");
        return this;
    }

    public bool IsDescriptionFocusedWithKeyboard =>
        _session.Driver.IsKeyboardShown() && _session.WaitForVisible(DescriptionEntry).GetAttribute("focused") == "true";

    /// <summary>
    /// The height of a "?" button: the app's minimum touch target, which every button has.
    /// </summary>
    public int HelpButtonHeight => _session.WaitForVisible(AppSession.AutomationId("DescriptionHelpButton")).Size.Height;

    /// <summary>
    /// Taps the "?" of a field, named as in the app's EntryField (e.g. "Recurrence").
    /// </summary>
    public FieldHelpPopupObject OpenHelp(string field)
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap($"{field}HelpButton");
        return new FieldHelpPopupObject(_session).WaitUntilOpen();
    }

    public string AmountText => _session.WaitForVisible(AmountEntry).Text;

    public string RecurrenceText => _session.WaitForVisible(RecurrencePicker).Text;

    public bool IsAmountVisible => _session.IsVisible(AmountEntry);

    public bool IsInstallmentsVisible => _session.IsVisible(InstallmentsEntry);

    public bool IsRecurrenceEnabled => _session.WaitForVisible(RecurrencePicker).Enabled;

    public bool IsEntryTypeEnabled => _session.WaitForVisible(EntryTypeToggle).Enabled;

    public string InstallmentsTotalText => _session.WaitForVisible(InstallmentsTotal).Text;

    public AddEntryPageObject EnterDescription(string description)
    {
        Type(DescriptionEntry, description);
        return this;
    }

    public AddEntryPageObject SelectIncome()
    {
        _session.HideKeyboardIfShown();
        _session.Tap(SelectIncomeButton);
        _session.WaitForGone(SelectIncomeButton);
        return this;
    }

    /// <summary>
    /// The MAUI Picker renders as a native dialog on Android, so the option is located by its label.
    /// </summary>
    public AddEntryPageObject SelectRecurrence(string recurrenceLabel)
    {
        PickOption(RecurrencePickerId, recurrenceLabel);
        return this;
    }

    /// <summary>
    /// "Parcelas no ano" of an annual entry ("Todo ano").
    /// </summary>
    public AddEntryPageObject EnterAnnualInstallments(string installments)
    {
        Type(AnnualInstallmentsEntry, installments);
        return this;
    }

    public AddEntryPageObject EnterInstallments(string installments)
    {
        Type(InstallmentsEntry, installments);
        return this;
    }

    /// <summary>
    /// "Parcela atual" of a new purchase in installments: the one that falls in the month it is added in.
    /// </summary>
    public AddEntryPageObject EnterCurrentInstallment(string installment)
    {
        Type(CurrentInstallmentEntry, installment);
        return this;
    }

    public string CurrentInstallmentHintText => _session.WaitForVisible(CurrentInstallmentHint).Text;

    public bool IsCurrentInstallmentVisible => _session.IsVisible(CurrentInstallmentEntry);

    /// <summary>
    /// The amount field is masked as currency and reads typed digits as cents, so 1500 is typed as "150000".
    /// </summary>
    public AddEntryPageObject EnterAmount(decimal amount)
    {
        Type(AmountEntry, decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AmountEntry, AppFormat.Money(amount));
        return this;
    }

    /// <summary>
    /// Taps the amount field at its left edge, as a user would, and types the digits key by key where the cursor
    /// stands. Returns once the field shows <paramref name="amount"/>, or times out showing what was typed instead.
    /// </summary>
    public AddEntryPageObject TapAndTypeAmount(decimal amount)
    {
        _session.HideKeyboardIfShown();
        var entry = _session.WaitForVisible(AmountEntry);
        _session.TapNearStart(entry);
        _session.WaitFor(() => entry.GetAttribute("focused") == "true", "the amount field to be focused");
        _session.PressDigits(decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AmountEntry, AppFormat.Money(amount));
        _session.HideKeyboardIfShown();
        return this;
    }

    public bool IsEstimated => _session.ScrollTo(EstimatedSwitchId).GetAttribute("checked") == "true";

    public AddEntryPageObject SetEstimated(bool isEstimated)
    {
        _session.HideKeyboardIfShown();
        if (IsEstimated != isEstimated)
            _session.ScrollToAndTap(EstimatedSwitchId);
        _session.WaitFor(() => IsEstimated == isEstimated, $"the estimated switch to be {(isEstimated ? "on" : "off")}");
        return this;
    }

    public bool AllowsPartialPayment => _session.ScrollTo(PartialPaymentSwitchId).GetAttribute("checked") == "true";

    /// <summary>
    /// "Valor estimado" is hidden for outcomes paid with a credit card.
    /// </summary>
    public bool IsEstimatedSwitchVisible => _session.TryScrollTo(EstimatedSwitchId) is not null;

    /// <summary>
    /// "Pagamento parcial" is hidden for outcomes paid with a credit card.
    /// </summary>
    public bool IsPartialPaymentSwitchVisible => _session.TryScrollTo(PartialPaymentSwitchId) is not null;

    public AddEntryPageObject SetAllowsPartialPayment(bool allowsPartialPayment)
    {
        _session.HideKeyboardIfShown();
        if (AllowsPartialPayment != allowsPartialPayment)
            _session.ScrollToAndTap(PartialPaymentSwitchId);
        _session.WaitFor(() => AllowsPartialPayment == allowsPartialPayment,
            $"the partial payment switch to be {(allowsPartialPayment ? "on" : "off")}");
        return this;
    }

    /// <summary>
    /// The paid amount field only exists when editing and may sit below the fold, so the page is scrolled to look for it.
    /// </summary>
    public bool IsPaidAmountVisible
    {
        get
        {
            _session.HideKeyboardIfShown();
            return _session.TryScrollTo(PaidAmountEntryId) is not null;
        }
    }

    public string PaidAmountLabelText => _session.ScrollTo(PaidAmountLabelId).Text;

    public string PaidAmountText => _session.ScrollTo(PaidAmountEntryId).Text;

    /// <summary>
    /// Masked like the amount field: typed digits are read as cents.
    /// </summary>
    public AddEntryPageObject EnterPaidAmount(decimal amount)
    {
        _session.HideKeyboardIfShown();
        var entry = _session.ScrollTo(PaidAmountEntryId);
        entry.Clear();
        entry.SendKeys(decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AppSession.AutomationId(PaidAmountEntryId), AppFormat.Money(amount));
        _session.HideKeyboardIfShown();
        return this;
    }

    /// <summary>
    /// Header of the month's payments section, or null when it isn't shown.
    /// </summary>
    public string? PaymentsHeaderText => _session.TryScrollTo(PaymentsHeaderId)?.Text;

    /// <summary>
    /// The month's partial payments as shown: date, description (null when left empty) and amount.
    /// </summary>
    public IReadOnlyList<(string Date, string? Description, string Amount)> Payments
    {
        get
        {
            ScrollPaymentsIntoView();
            return _session.Driver.FindElements(PaymentRow)
                .Where(r => r.Displayed)
                .Select(r => (
                    r.FindElement(PaymentDate).Text,
                    r.FindElements(PaymentDescription).FirstOrDefault(d => d.Displayed)?.Text,
                    r.FindElement(PaymentAmount).Text))
                .ToList();
        }
    }

    /// <summary>
    /// The account each listed payment was made with, e.g. "🏦 Itaú" (null when not given).
    /// </summary>
    public IReadOnlyList<string?> PaymentSources
    {
        get
        {
            ScrollPaymentsIntoView();
            return _session.Driver.FindElements(PaymentRow)
                .Where(r => r.Displayed)
                .Select(r => r.FindElements(PaymentSource).FirstOrDefault(s => s.Displayed)?.Text)
                .ToList();
        }
    }

    /// <summary>
    /// The account the month was settled with, e.g. "Pago com 🏦 Itaú", or null when none was picked.
    /// </summary>
    public string? SettlementNoteText => _session.TryScrollTo(SettlementNoteId)?.Text;

    /// <summary>
    /// Taps the ✕ of the payment with that description and waits for it to leave the list (it is only deleted on save).
    /// </summary>
    public AddEntryPageObject DeletePayment(string description)
    {
        var count = Payments.Count;
        _session.Driver.FindElements(PaymentRow)
            .First(r => r.Displayed && r.FindElements(PaymentDescription).Any(d => d.Displayed && d.Text == description))
            .FindElement(DeletePaymentButton)
            .Click();
        _session.WaitFor(() => Payments.Count == count - 1, $"the payment \"{description}\" to leave the list");
        return this;
    }

    // The list sits between the section's header and the paid amount field, so showing both shows the whole list.
    private void ScrollPaymentsIntoView()
    {
        _session.TryScrollTo(PaymentsHeaderId);
        _session.TryScrollTo(PaidAmountEntryId);
    }

    public AddEntryPageObject ClearPaidAmount()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollTo(PaidAmountEntryId).Clear();
        _session.HideKeyboardIfShown();
        return this;
    }

    /// <summary>
    /// Taps the category's chip, picking it (or unpicking it when already picked). The first one picked is the main one.
    /// </summary>
    public AddEntryPageObject ToggleCategory(string categoryName)
    {
        // The chips wrap onto several rows, so on a small screen the one wanted can sit below the fold.
        _session.TryScrollToTextEnding(CategoryChipLabelId, $" {categoryName}");
        _session.Tap(CategoryChip(categoryName));
        return this;
    }

    /// <summary>
    /// With several categories picked, the line naming the main one, e.g. "Principal: 🩺 Saúde, a primeira escolhida...".
    /// </summary>
    public string MainCategoryHint => _session.ScrollTo("MainCategoryHintLabel").Text;

    // The chip reads "🩺 Saúde": its icon, then the name.
    private static By CategoryChip(string categoryName) =>
        AppSession.AutomationIdWithTextEnding(CategoryChipLabelId, $" {categoryName}");

    public AddEntryPageObject SelectPaymentSource(string sourceName)
    {
        PickOption(PaymentSourcePickerId, sourceName);
        return this;
    }

    public string PaymentSourceText => _session.ScrollTo(PaymentSourcePickerId).Text;

    /// <summary>
    /// "Pago com"/"Recebido em" only shows once there is an account, card or voucher to pick.
    /// </summary>
    public bool IsPaymentSourcePickerVisible => _session.TryScrollTo(PaymentSourcePickerId) is not null;

    public bool IsCreditCardChoiceHintVisible => _session.TryScrollTo(CreditCardChoiceHintId) is not null;

    /// <summary>
    /// The label above the payment source picker: "Pago com" for outcomes, "Recebido em" for incomes.
    /// </summary>
    public string PaymentSourceLabelText
    {
        get
        {
            _session.HideKeyboardIfShown();
            return _session.ScrollTo(PaymentSourcePickerLabelId).Text;
        }
    }

    public string DueDayText => _session.ScrollTo(DueDayPickerId).Text;

    public bool IsDueDayPickerVisible => _session.TryScrollTo(DueDayPickerId) is not null;

    /// <summary>
    /// Whether the "Pago com" picker comes before the "Vencimento" field, read with both on screen.
    /// </summary>
    public bool IsPaymentSourceAboveDueDate
    {
        get
        {
            var dueDate = _session.ScrollTo(DueDayPickerId).Location.Y;
            var paymentSource = _session.WaitForVisible(AppSession.AutomationId(PaymentSourcePickerId)).Location.Y;
            return paymentSource < dueDate;
        }
    }

    /// <summary>
    /// The line shown instead of the due day picker for an outcome paid with a credit card, or null when not shown.
    /// </summary>
    public string? CreditCardBillDueHintText => _session.TryScrollTo(CreditCardBillDueHintId)?.Text;

    /// <summary>
    /// Picks a due day (1–31), or <see cref="AppLabels.NoDueDay"/> when null. The options outgrow the dialog, so it is scrolled.
    /// </summary>
    public AddEntryPageObject SelectDueDay(int? day)
    {
        var label = day is { } d ? AppLabels.DueDay(d) : AppLabels.NoDueDay;

        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap(DueDayPickerId);
        _session.ScrollDialogListToAndTap(label);
        _session.WaitForText(AppSession.AutomationId(DueDayPickerId), label);
        return this;
    }

    public void Save()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap(SaveButtonId);
        _session.WaitForGone(AppSession.AutomationId(SaveButtonId));
    }

    /// <summary>
    /// Saves an edited repeating entry whose amount changed, picking the months the new amount applies to
    /// (e.g. <see cref="AppLabels.AmountThisMonth"/>) in the native action sheet.
    /// </summary>
    public void Save(string amountScopeOption)
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap(SaveButtonId);
        _session.Tap(AppSession.DialogOption(amountScopeOption));
        _session.WaitForGone(AppSession.AutomationId(SaveButtonId));
    }

    public void Cancel()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap(CancelButtonId);
        _session.WaitForGone(AppSession.AutomationId(CancelButtonId));
    }

    public bool IsBackButtonVisible => _session.IsVisible(BackButton);

    /// <summary>
    /// Scrolls the form down to its last row, the "Cancelar"/"Salvar" buttons.
    /// </summary>
    public AddEntryPageObject ScrollToEnd()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollTo(SaveButtonId);
        return this;
    }

    /// <summary>
    /// Leaves through the header's back button, which stays on screen however far the form is scrolled.
    /// </summary>
    public void GoBack()
    {
        _session.HideKeyboardIfShown();
        _session.Tap(BackButton);
        _session.WaitForGone(DescriptionEntry);
    }

    /// <summary>
    /// Leaves with the Android system back button.
    /// </summary>
    public void PressSystemBack()
    {
        _session.HideKeyboardIfShown();
        _session.PressBack();
        _session.WaitForGone(DescriptionEntry);
    }

    private void Type(By locator, string text)
    {
        var entry = _session.WaitForVisible(locator);
        entry.Clear();
        entry.SendKeys(text);
        _session.HideKeyboardIfShown();
    }

    private void PickOption(string pickerId, string optionLabel)
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap(pickerId);
        _session.Tap(AppSession.Text(optionLabel));
        _session.WaitForText(AppSession.AutomationId(pickerId), optionLabel);
    }
}
