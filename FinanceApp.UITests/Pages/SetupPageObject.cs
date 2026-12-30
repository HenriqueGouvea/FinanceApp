using System.Globalization;
using FinanceApp.UITests.Infrastructure;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace FinanceApp.UITests.Pages;

/// <summary>
/// The setup wizard shown on the first run and from the menu's "Refazer configuração inicial".
/// </summary>
public class SetupPageObject
{
    private const string SalaryEntryId = "SetupSalaryEntry";
    private const string SalaryDayPickerId = "SetupSalaryDayPicker";

    private static readonly By StepLabel = AppSession.AutomationId("SetupStepLabel");
    private static readonly By SkipButton = AppSession.AutomationId("SetupSkipButton");
    private static readonly By BackButton = AppSession.AutomationId("SetupBackButton");
    private static readonly By NextButton = AppSession.AutomationId("SetupNextButton");
    private static readonly By WelcomeStep = AppSession.AutomationId("SetupWelcomeStep");
    private static readonly By WelcomeTitle = AppSession.AutomationId("SetupWelcomeTitleLabel");
    private static readonly By Tagline = AppSession.AutomationId("SetupTaglineLabel");
    private static readonly By AvatarInitial = AppSession.AutomationId("SetupAvatarInitialLabel");
    private static readonly By SourceBalanceEntry = AppSession.AutomationId("SetupSourceBalanceEntry");
    private static readonly By SourceBalanceCaption = AppSession.AutomationId("SetupSourceBalanceCaption");
    private static readonly By SourceName = AppSession.AutomationId("SetupSourceNameLabel");
    private static readonly By CardName = AppSession.AutomationId("SetupCardNameLabel");
    private static readonly By CardDetail = AppSession.AutomationId("SetupCardDetailLabel");
    private static readonly By PurchaseDescription = AppSession.AutomationId("SetupPurchaseDescriptionLabel");
    private static readonly By SummaryTitle = AppSession.AutomationId("SetupSummaryTitleLabel");
    private static readonly By SummaryRow = AppSession.AutomationId("SetupSummaryRow");
    private static readonly By SummaryDescription = AppSession.AutomationId("SetupSummaryDescriptionLabel");
    private static readonly By SummaryDetail = AppSession.AutomationId("SetupSummaryDetailLabel");
    private static readonly By SummaryAmount = AppSession.AutomationId("SetupSummaryAmountLabel");

    private readonly AppSession _session;

    public SetupPageObject(AppSession session)
    {
        _session = session;
    }

    /// <summary>
    /// On the first run the wizard is the first screen of a cold start, so it gets the same time to show up as the entries page.
    /// </summary>
    public SetupPageObject WaitUntilLoaded()
    {
        _session.WaitForVisible(StepLabel, TimeSpan.FromSeconds(60));
        return this;
    }

    /// <summary>
    /// "Passo 1 de 5", see <see cref="AppFormat.SetupStep"/>.
    /// </summary>
    public string StepText => _session.WaitForVisible(StepLabel).Text;

    public SetupPageObject WaitForStep(int step)
    {
        _session.WaitForText(StepLabel, AppFormat.SetupStep(step));
        return this;
    }

    public string SkipButtonText => _session.WaitForVisible(SkipButton).Text;

    public bool IsBackVisible => _session.IsVisible(BackButton);

    public bool IsWelcomeStepVisible => _session.IsVisible(WelcomeStep);

    public string WelcomeTitleText => _session.WaitForVisible(WelcomeTitle).Text;

    public string TaglineText => _session.WaitForVisible(Tagline).Text;

    public string NextButtonText => _session.WaitForVisible(NextButton).Text;

    public SetupPageObject Next()
    {
        var step = CurrentStep;
        _session.HideKeyboardIfShown();
        _session.Tap(NextButton);
        return WaitForStep(step + 1);
    }

    public SetupPageObject Back()
    {
        var step = CurrentStep;
        _session.HideKeyboardIfShown();
        _session.Tap(BackButton);
        return WaitForStep(step - 1);
    }

    /// <summary>
    /// Android's back button, which goes to the previous step.
    /// </summary>
    public SetupPageObject PressBack()
    {
        var step = CurrentStep;
        _session.HideKeyboardIfShown();
        _session.PressBack();
        return WaitForStep(step - 1);
    }

    /// <summary>
    /// Taps "Pular" on the first run, which skips the wizard for good without creating anything.
    /// </summary>
    public MainPageObject Skip()
    {
        TapSkip();
        return new MainPageObject(_session).WaitUntilLoaded();
    }

    /// <summary>
    /// Taps "Fechar" on a wizard opened from the settings, which returns there without creating anything.
    /// </summary>
    public SettingsPageObject Close()
    {
        TapSkip();
        return new SettingsPageObject(_session).WaitUntilLoaded();
    }

    private void TapSkip()
    {
        _session.HideKeyboardIfShown();
        _session.Tap(SkipButton);
        _session.WaitForGone(StepLabel);
    }

    /// <summary>
    /// Taps "Começar" on the summary, which creates everything and closes the wizard.
    /// </summary>
    public MainPageObject Finish()
    {
        _session.Tap(NextButton);
        _session.WaitForGone(StepLabel);
        return new MainPageObject(_session).WaitUntilLoaded();
    }

    // --- 1. Welcome ---

    public string NameText => _session.ScrollTo("SetupNameEntry").Text;

    public string AvatarInitialText => _session.WaitForVisible(AvatarInitial).Text;

    public SetupPageObject EnterName(string name)
    {
        var entry = _session.ScrollTo("SetupNameEntry");
        entry.Clear();
        entry.SendKeys(name);
        _session.HideKeyboardIfShown();
        return this;
    }

    // --- 2. Accounts and vouchers ---

    /// <summary>
    /// Fills the form with the source's name, type (<see cref="AppFormat.BankAccount"/> or <see cref="AppFormat.MealVoucher"/>)
    /// and balance, then taps "Adicionar". Credit cards have a step of their own, see <see cref="AddCard"/>.
    /// </summary>
    public SetupPageObject AddSource(string name, int type, decimal balance)
    {
        var count = SourceNames.Count;

        TypeSourceName(name);

        _session.ScrollToAndTap(type == AppFormat.MealVoucher ? "SetupSourceMealVoucherTypeButton" : "SetupSourceBankAccountTypeButton");
        _session.WaitForText(SourceBalanceCaption, AppLabels.Balance);

        TypeAmount(_session.ScrollTo("SetupSourceBalanceEntry"), SourceBalanceEntry, balance);

        _session.ScrollToAndTap("SetupAddSourceButton");
        _session.WaitFor(() => SourceNames.Count == count + 1, $"\"{name}\" to be added");
        return this;
    }

    /// <summary>
    /// Types the new source's name without tapping "Adicionar".
    /// </summary>
    public SetupPageObject TypeSourceName(string name)
    {
        var nameEntry = _session.ScrollTo("SetupSourceNameEntry");
        nameEntry.Clear();
        nameEntry.SendKeys(name);
        _session.HideKeyboardIfShown();
        return this;
    }

    public IReadOnlyList<string> SourceNames => _session.VisibleTexts(SourceName);

    // --- 3. Credit cards ---

    /// <summary>
    /// Fills the card form with its name, limit and bill due day, then taps "Adicionar cartão de crédito". The bill is
    /// paid by the account already picked (the first account added).
    /// </summary>
    public SetupPageObject AddCard(string name, decimal limit, int billDueDay)
    {
        var count = CardNames.Count;

        var nameEntry = _session.ScrollTo("SetupCardNameEntry");
        nameEntry.Clear();
        nameEntry.SendKeys(name);
        _session.HideKeyboardIfShown();

        TypeAmount(_session.ScrollTo("SetupCardLimitEntry"), AppSession.AutomationId("SetupCardLimitEntry"), limit);
        SelectDay("SetupCardBillDueDayPicker", billDueDay);

        _session.ScrollToAndTap("SetupAddCardButton");
        _session.WaitFor(() => CardNames.Count == count + 1, $"\"{name}\" to be added");
        return this;
    }

    public IReadOnlyList<string> CardNames => ScrolledTexts("SetupCardNameLabel", CardName);

    /// <summary>
    /// "Vence dia 10 · Débito em Nubank" for each card added.
    /// </summary>
    public IReadOnlyList<string> CardDetails => ScrolledTexts("SetupCardDetailLabel", CardDetail);

    /// <summary>
    /// Adds a purchase in installments to the card picked (the first one added): <paramref name="current"/> of
    /// <paramref name="total"/> falls this month.
    /// </summary>
    public SetupPageObject AddInstallmentPurchase(string description, decimal installmentAmount, int current, int total)
    {
        var count = PurchaseDescriptions.Count;

        var descriptionEntry = _session.ScrollTo("SetupPurchaseDescriptionEntry");
        descriptionEntry.Clear();
        descriptionEntry.SendKeys(description);
        _session.HideKeyboardIfShown();

        _session.ScrollToAndTap("SetupPurchaseInstallmentsButton");
        TypeNumber("SetupPurchaseCurrentInstallmentEntry", current);
        TypeNumber("SetupPurchaseTotalInstallmentsEntry", total);
        TypeAmount(_session.ScrollTo("SetupPurchaseAmountEntry"), AppSession.AutomationId("SetupPurchaseAmountEntry"), installmentAmount);

        _session.ScrollToAndTap("SetupAddPurchaseButton");
        _session.WaitFor(() => PurchaseDescriptions.Count == count + 1, $"\"{description}\" to be added");
        return this;
    }

    public IReadOnlyList<string> PurchaseDescriptions => ScrolledTexts("SetupPurchaseDescriptionLabel", PurchaseDescription);

    // --- 4. Income ---

    public SetupPageObject EnterSalary(decimal amount)
    {
        TypeAmount(_session.ScrollTo(SalaryEntryId), AppSession.AutomationId(SalaryEntryId), amount);
        return this;
    }

    /// <summary>
    /// The bottom edges of the payment's amount and day fields, which sit side by side.
    /// </summary>
    public (int Amount, int Day) SalaryFieldBottoms
    {
        get
        {
            _session.HideKeyboardIfShown();
            _session.ScrollTo(SalaryEntryId);
            var day = _session.WaitForVisible(AppSession.AutomationId(SalaryDayPickerId));
            var salary = _session.WaitForVisible(AppSession.AutomationId(SalaryEntryId));
            return (salary.Location.Y + salary.Size.Height, day.Location.Y + day.Size.Height);
        }
    }

    public SetupPageObject SelectSalaryDay(int day) => SelectDay(SalaryDayPickerId, day);

    /// <summary>
    /// Turns on "Recebo o salário em duas partes" and fills the advance ("vale"), which keeps its default day.
    /// </summary>
    public SetupPageObject SplitSalary(decimal advance)
    {
        _session.ScrollToAndTap("SetupSalarySplitSwitch");
        TypeAmount(_session.ScrollTo("SetupAdvanceEntry"), AppSession.AutomationId("SetupAdvanceEntry"), advance);
        return this;
    }

    /// <summary>
    /// "Total no mês": the payment plus the advance.
    /// </summary>
    public string MonthlySalaryText => _session.ScrollTo("SetupMonthlySalaryLabel").Text;

    // --- 5. House expenses and 6. other expenses ---

    /// <summary>
    /// Ticks the expense and fills its monthly amount and, when given, its due day.
    /// </summary>
    public SetupPageObject SelectExpense(string description, decimal amount, int? dueDay = null)
    {
        ToggleExpense(description);
        if (!IsExpenseChecked(description))
            throw new InvalidOperationException($"\"{description}\" was already selected.");

        EnterExpenseAmount(description, amount);

        if (dueDay is { } day)
        {
            var picker = ExpenseRowElement(description, "SetupExpenseDueDayPicker");
            _session.Tap(picker);
            _session.ScrollDialogListToAndTap(AppLabels.DueDay(day));
            _session.WaitForText(picker, AppLabels.DueDay(day));
        }

        return this;
    }

    /// <summary>
    /// Fills the amount of an expense already ticked.
    /// </summary>
    public SetupPageObject EnterExpenseAmount(string description, decimal amount)
    {
        // Ticking the row reveals its amount and due day fields, which may open below the fold.
        var amountEntry = ExpenseRowElement(description, "SetupExpenseAmountEntry");
        ScrollAboveFooter(amountEntry, $"the amount of \"{description}\"");
        TypeAmount(_session.WaitForVisible(amountEntry), amountEntry, amount);
        return this;
    }

    /// <summary>
    /// Types what a ticked child activity is ("Piano"), which then names its row and its entry.
    /// </summary>
    public SetupPageObject NameExpense(string description, string name)
    {
        var descriptionEntry = ExpenseRowElement(description, "SetupExpenseDescriptionEntry");
        ScrollAboveFooter(descriptionEntry, $"the description of \"{description}\"");
        var entry = _session.WaitForVisible(descriptionEntry);
        entry.Clear();
        entry.SendKeys(name);
        _session.HideKeyboardIfShown();
        _session.WaitForVisible(ExpenseRowElement(name, "SetupExpenseNameLabel"));
        return this;
    }

    /// <summary>
    /// Taps "+ Adicionar outra atividade", which adds one more ticked "Cursos e atividades" row.
    /// </summary>
    public SetupPageObject AddActivity()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap("SetupAddActivityButton");
        ScrollToText(AppLabels.SetupActivityDescription);
        return this;
    }

    /// <summary>
    /// "Você já incluiu "Seguro" nas compras do cartão." under a ticked expense like a card purchase, or null.
    /// </summary>
    public string? ExpensePurchaseHint(string description) => DisplayedIn(ExpenseRow(description), "SetupExpensePurchaseHint")?.Text;

    private void ScrollAboveFooter(By locator, string what)
    {
        var footerTop = _session.WaitForVisible(NextButton).Location.Y;
        _session.ScrollDownUntil(() => IsAboveFooter(locator, footerTop), $"{what} to be on screen");
    }

    /// <summary>
    /// Taps the expense's row, which ticks or unticks it.
    /// </summary>
    public SetupPageObject ToggleExpense(string description)
    {
        _session.HideKeyboardIfShown();
        ScrollToText(description);
        var wasChecked = IsExpenseChecked(description);
        _session.Tap(ExpenseRowElement(description, "SetupExpenseNameLabel"));
        _session.WaitFor(() => IsExpenseChecked(description) != wasChecked, $"\"{description}\" to be toggled");
        return this;
    }

    public bool IsExpenseChecked(string description) =>
        _session.WaitForVisible(ExpenseRowElement(description, "SetupExpenseCheckBox")).GetAttribute("checked") == "true";

    // A selected row can be taller than the scroll view on a small screen (CI's 320×640), and its name, which finds
    // it, scrolls off the top before its bottom shows. So the row is found while its name is on screen, and the
    // fields below are looked up inside that element. It is scrolled slowly: a fling would skip past the field.
    private IWebElement ExpenseRow(string description)
    {
        _session.HideKeyboardIfShown();
        ScrollToText(description);
        return _session.WaitForVisible(
            By.XPath($"//*[@resource-id='{E2ESettings.AppPackage}:id/SetupExpenseRow'][.//*[@text='{description}']]"));
    }

    private static IWebElement? DisplayedIn(IWebElement row, string automationId) =>
        row.FindElements(AppSession.AutomationId(automationId)).FirstOrDefault(e => e.Displayed);

    private IWebElement ShowSourcePicker(string description)
    {
        var row = ExpenseRow(description);
        _session.ScrollDownUntil(() => DisplayedIn(row, "SetupExpenseSourcePicker") is { } picker && IsBottomOnScreen(picker),
            $"the \"Pago com\" of \"{description}\" to be on screen", maxScrolls: 10, slowly: true);
        return DisplayedIn(row, "SetupExpenseSourcePicker")!;
    }

    /// <summary>
    /// Which of "Valor estimado" and "Pagamento parcial" the selected expense offers. They are the last items of the
    /// row, so its bottom is scrolled on screen first, and an option missing from the screen is one the row doesn't have.
    /// </summary>
    public (bool Estimated, bool PartialPayment) ExpenseOptions(string description)
    {
        var row = ExpenseRow(description);
        _session.ScrollDownUntil(() => IsBottomOnScreen(row), $"the bottom of the row of \"{description}\" to be on screen",
            maxScrolls: 10, slowly: true);
        return (DisplayedIn(row, "SetupExpenseEstimatedOption") is not null,
                DisplayedIn(row, "SetupExpensePartialPaymentOption") is not null);
    }

    /// <summary>
    /// Picks how the ticked car insurance is paid: once a year or in <paramref name="installments"/> a year, from
    /// <paramref name="firstMonth"/>.
    /// </summary>
    public SetupPageObject PayCarInsuranceYearly(int installments, int firstMonth)
    {
        _session.HideKeyboardIfShown();
        SelectOption("SetupCarInsurancePaymentPicker", AppLabels.YearlyPayment(installments));
        SelectOption("SetupCarInsuranceMonthPicker", AppLabels.MonthName(firstMonth));
        return this;
    }

    /// <summary>
    /// The account or credit card the selected expense's "Pago com" shows.
    /// </summary>
    public string ExpenseSource(string description) => ShowSourcePicker(description).Text;

    /// <summary>
    /// Picks the account or credit card that pays the selected expense ("Pago com" in its row).
    /// </summary>
    public SetupPageObject SelectExpenseSource(string description, string sourceName)
    {
        var picker = ShowSourcePicker(description);
        _session.Tap(picker);
        _session.ScrollDialogListToAndTap(sourceName);
        _session.WaitFor(() => picker.Text == sourceName, $"the \"Pago com\" of \"{description}\" to show \"{sourceName}\"");
        return this;
    }

    /// <summary>
    /// Answers "Você tem filhos?" with "Sim", which shows the school expenses.
    /// </summary>
    public SetupPageObject SelectHasChildren()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap("SetupHasChildrenButton");
        // The revealed expenses open below the fold.
        ScrollToText("Mensalidade escolar");
        return this;
    }

    /// <summary>
    /// Answers "Você tem carro?" with "Sim", which shows the car expenses.
    /// </summary>
    public SetupPageObject SelectHasCar()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap("SetupHasCarButton");
        ScrollToText("Combustível");
        return this;
    }

    /// <summary>
    /// Answers "Você tem casa própria?" with "Sim", which shows the home form.
    /// </summary>
    public SetupPageObject SelectHasOwnHome()
    {
        _session.HideKeyboardIfShown();
        _session.ScrollToAndTap("SetupHasOwnHomeButton");
        _session.ScrollTo("SetupHomeNameEntry");
        return this;
    }

    /// <summary>
    /// Adds a home with its IPTU (the amount of each installment), which keeps its default first month (February),
    /// and, when given, its financing in installments (<paramref name="currentInstallment"/> falls this month).
    /// </summary>
    public SetupPageObject AddHome(string name, decimal iptu, int iptuInstallments,
        decimal financing = 0, int? currentInstallment = null, int? totalInstallments = null)
    {
        var count = ScrolledTexts("SetupHomeNameLabel", AppSession.AutomationId("SetupHomeNameLabel")).Count;
        TypeText("SetupHomeNameEntry", name);
        if (financing > 0)
            TypeAmount(_session.ScrollTo("SetupHomeFinancingEntry"), AppSession.AutomationId("SetupHomeFinancingEntry"), financing);
        if (currentInstallment is { } current)
            TypeNumber("SetupHomeFinancingCurrentInstallmentEntry", current);
        if (totalInstallments is { } total)
            TypeNumber("SetupHomeFinancingTotalInstallmentsEntry", total);
        TypeAmount(_session.ScrollTo("SetupHomeIptuEntry"), AppSession.AutomationId("SetupHomeIptuEntry"), iptu);
        SelectOption("SetupHomeIptuInstallmentsPicker", AppLabels.AnnualInstallments(iptuInstallments));
        _session.ScrollToAndTap("SetupAddHomeButton");
        _session.WaitFor(() => ScrolledTexts("SetupHomeNameLabel", AppSession.AutomationId("SetupHomeNameLabel")).Count == count + 1,
            $"\"{name}\" to be added");
        return this;
    }

    /// <summary>
    /// Adds a car with its IPVA (the amount of each installment, from January) and its licensing fee (in July), the
    /// default months.
    /// </summary>
    public SetupPageObject AddCar(string name, decimal ipva, int ipvaInstallments, decimal licensing)
    {
        var count = ScrolledTexts("SetupCarNameLabel", AppSession.AutomationId("SetupCarNameLabel")).Count;
        TypeText("SetupCarNameEntry", name);
        TypeAmount(_session.ScrollTo("SetupCarIpvaEntry"), AppSession.AutomationId("SetupCarIpvaEntry"), ipva);
        SelectOption("SetupCarIpvaInstallmentsPicker", AppLabels.AnnualInstallments(ipvaInstallments));
        TypeAmount(_session.ScrollTo("SetupCarLicensingEntry"), AppSession.AutomationId("SetupCarLicensingEntry"), licensing);
        _session.ScrollToAndTap("SetupAddCarButton");
        _session.WaitFor(() => ScrolledTexts("SetupCarNameLabel", AppSession.AutomationId("SetupCarNameLabel")).Count == count + 1,
            $"\"{name}\" to be added");
        return this;
    }

    /// <summary>
    /// "IPTU todo ano, fevereiro a novembro (10x)" for each home added.
    /// </summary>
    public IReadOnlyList<string> HomeDetails => ScrolledTexts("SetupHomeDetailLabel", AppSession.AutomationId("SetupHomeDetailLabel"));

    public IReadOnlyList<string> CarDetails => ScrolledTexts("SetupCarDetailLabel", AppSession.AutomationId("SetupCarDetailLabel"));

    private void TypeText(string automationId, string text)
    {
        var entry = _session.ScrollTo(automationId);
        entry.Clear();
        entry.SendKeys(text);
        _session.HideKeyboardIfShown();
    }

    private void SelectOption(string pickerId, string label)
    {
        _session.ScrollToAndTap(pickerId);
        _session.ScrollDialogListToAndTap(label);
        _session.WaitForText(AppSession.AutomationId(pickerId), label);
    }

    // --- Skipping ---

    /// <summary>
    /// Taps "Pular esta etapa", which discards what was filled in on the step and moves on.
    /// </summary>
    public SetupPageObject SkipStep()
    {
        var step = CurrentStep;
        _session.HideKeyboardIfShown();
        _session.Tap(AppSession.AutomationId("SetupSkipStepButton"));
        return WaitForStep(step + 1);
    }

    /// <summary>
    /// "Tudo é opcional...", shown on every step but the summary.
    /// </summary>
    public bool IsOptionalHintVisible => _session.IsVisible(AppSession.AutomationId("SetupOptionalHint"));

    /// <summary>
    /// "Etapas puladas: Contas e vales, Renda" on the summary, see <see cref="AppLabels.SetupSkippedSteps"/>.
    /// </summary>
    public string SkippedStepsText => _session.ScrollTo("SetupSkippedStepsLabel").Text;

    /// <summary>
    /// Run again: "Serão removidos: "Internet"", the entries an earlier run created whose rows were unticked.
    /// </summary>
    public string RemovedEntriesText => _session.ScrollTo("SetupRemovedEntriesLabel").Text;

    /// <summary>
    /// Run again: the accounts and vouchers that already exist, listed above the form.
    /// </summary>
    public IReadOnlyList<string> ExistingSourceNames => _session.VisibleTexts(AppSession.AutomationId("SetupExistingSourceNameLabel"));

    /// <summary>
    /// The salary field's text (e.g. "R$ 5.000,00"), filled in when the wizard runs again.
    /// </summary>
    public string SalaryText => _session.ScrollTo(SalaryEntryId).Text;

    /// <summary>
    /// Taps "Começar" when unticked rows remove entries an earlier run created, and picks from which months.
    /// </summary>
    public MainPageObject FinishRemoving(string monthsOption)
    {
        _session.Tap(NextButton);
        _session.Tap(AppSession.DialogOption(monthsOption));
        _session.WaitForGone(StepLabel);
        return new MainPageObject(_session).WaitUntilLoaded();
    }

    // --- 7. Summary ---

    public string SummaryTitleText => _session.WaitForVisible(SummaryTitle).Text;

    /// <summary>
    /// The entries listed on the summary: description, detail (e.g. "Todo mês · dia 5 · Nubank") and amount. The list
    /// can be longer than CI's 320×640 screen, so it is read while scrolling down, which leaves the page at its bottom.
    /// </summary>
    public IReadOnlyList<(string Description, string Detail, string Amount)> SummaryRows =>
        [.. _session.ItemsWhileScrollingDown(SummaryRow, ReadSummaryRow).Select(r => (r.Description, r.Detail, r.Amount))];

    private sealed record SummaryRowTexts(string Description, string Detail, string Amount);

    // A row cut by the bottom of the screen may be missing its labels until a scroll brings it in.
    private static SummaryRowTexts? ReadSummaryRow(IWebElement row) =>
        row.FindElements(SummaryDescription).FirstOrDefault() is { } description
        && row.FindElements(SummaryDetail).FirstOrDefault() is { } detail
        && row.FindElements(SummaryAmount).FirstOrDefault() is { } amount
            ? new SummaryRowTexts(description.Text, detail.Text, amount.Text)
            : null;

    public string SummaryIncomeText => _session.ScrollTo("SetupSummaryIncomeLabel").Text;
    public string SummaryOutcomeText => _session.ScrollTo("SetupSummaryOutcomeLabel").Text;
    public string SummaryBalanceText => _session.ScrollTo("SetupSummaryBalanceLabel").Text;

    public bool IsRecurrenceGuideVisible => _session.TryScrollTo("SetupRecurrenceGuide") is not null;

    /// <summary>
    /// Masked as currency like every amount field: typed digits are read as cents.
    /// </summary>
    private void TypeAmount(IWebElement entry, By locator, decimal amount)
    {
        entry.Clear();
        entry.SendKeys(decimal.ToInt64(amount * 100).ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(locator, AppFormat.Money(amount));
        _session.HideKeyboardIfShown();
    }

    // The card and purchase lists sit above their forms, so they scroll out of sight while a form is filled.
    private IReadOnlyList<string> ScrolledTexts(string automationId, By locator)
    {
        _session.TryScrollTo(automationId);
        return _session.VisibleTexts(locator);
    }

    private void TypeNumber(string automationId, int value)
    {
        var entry = _session.ScrollTo(automationId);
        entry.Clear();
        entry.SendKeys(value.ToString(CultureInfo.InvariantCulture));
        _session.WaitForText(AppSession.AutomationId(automationId), value.ToString(CultureInfo.InvariantCulture));
        _session.HideKeyboardIfShown();
    }

    private SetupPageObject SelectDay(string pickerId, int day)
    {
        _session.ScrollToAndTap(pickerId);
        _session.ScrollDialogListToAndTap(AppLabels.DueDay(day));
        _session.WaitForText(AppSession.AutomationId(pickerId), AppLabels.DueDay(day));
        return this;
    }

    // A partly hidden element reports its bounds clipped to the scroll view, so its bottom edge then sits on the
    // scroll view's: only one ending above it shows its bottom. Its top may be scrolled off: on a small screen (CI's
    // 320×640) a row with "Pago com" and both options is taller than the scroll view.
    private bool IsBottomOnScreen(IWebElement element)
    {
        var scrollView = _session.Driver.FindElements(By.XPath("//android.widget.ScrollView[@scrollable='true']")).First(e => e.Displayed);
        var bottom = scrollView.Location.Y + scrollView.Size.Height;
        return element.Displayed && element.Location.Y + element.Size.Height < bottom;
    }

    private bool IsAboveFooter(By locator, int footerTop) =>
        _session.Driver.FindElements(locator).Any(e => e.Displayed && e.Location.Y + e.Size.Height <= footerTop);

    private int CurrentStep => int.Parse(StepText.Split(' ')[1], CultureInfo.InvariantCulture);

    private void ScrollToText(string text) =>
        _session.WaitForVisible(MobileBy.AndroidUIAutomator(
            $"new UiScrollable(new UiSelector().scrollable(true).packageName(\"{E2ESettings.AppPackage}\")).scrollIntoView(new UiSelector().text(\"{text}\"))"));

    private static By ExpenseRowElement(string description, string automationId) =>
        By.XPath($"//*[@resource-id='{E2ESettings.AppPackage}:id/SetupExpenseRow'][.//*[@text='{description}']]" +
                 $"//*[@resource-id='{E2ESettings.AppPackage}:id/{automationId}']");
}
