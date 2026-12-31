# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Tech Stack
- **Framework:** .NET 10 (MAUI)
- **Runtime:** Android 15 (API 35) - Galaxy A16 emulator (AVD `galaxy_a16_-_api_35`, 1080×2340) for manual tests and local E2E runs
- **Architecture:** MVVM (CommunityToolkit.Mvvm)
- **Database:** SQLite-net-pcl (Fluent mapping via CreateFlags)

## Build & Run
- Build: `dotnet build`
- Primary Target: `net10.0-android`
- Deploy to emulator: `dotnet build -t:Run -f net10.0-android`

## Testing
**Run all tests:** `dotnet test FinanceApp.Tests/FinanceApp.Tests.csproj`

**Run a single test:** `dotnet test FinanceApp.Tests/FinanceApp.Tests.csproj --filter "FullyQualifiedName~MethodName_Scenario_ExpectedResult"`

**Three-tier strategy:**
- **Service tests** (`FinanceApp.Tests/Services/`) — hit a real in-memory SQLite via `TestDatabaseContext`. No mocks.
- **ViewModel tests** (`FinanceApp.Tests/ViewModels/`) — mock `IFinanceService` with NSubstitute. No DB.
- **E2E tests** (`FinanceApp.UITests/`) — drive the real Android app and assert on UI and the on-device DB. See "E2E tests" below.

**Definition of done:** a feature or bug fix is not complete with unit tests alone. The logic (labels, formatting, totals, status/date rules, what a list shows) is covered by service and ViewModel tests. Any change that adds or alters user-visible behaviour (a new screen, popup, gesture, list or label reaction, or a new DB write triggered from the UI) must also add or update E2E tests, but **only for its main flows**: 1–2 tests per feature checking the wiring (the UI writes to the DB and the screen reacts), plus one per option the UI maps to a different code path (e.g. each delete scope). Don't add E2E tests for each rule or label variation, and extend an existing test with an `AssertionScope` when it already reaches the same screen state with the same setup. Then build the APK and run **only the E2E classes that matter** locally before reporting the work as done: the new or changed test classes, plus the existing classes covering screens the change touches (e.g. a new field on the entry page → `AddEntryTests`, `EditEntryTests`). **Don't run the full E2E suite locally**: the local emulator tends to crash on long runs. The full suite runs in CI (`E2E (Android)`) after each merge to `master`, and its smoke set on every PR. In the PR's Testing section, list which E2E classes ran locally and their pass counts. Pure service/ViewModel refactors with no UI impact only need unit tests.

**Reporting E2E progress:** while a local E2E run is in progress, keep the user posted on how many tests are left, e.g. "10/40 tests pending", updated every 10 minutes. Run `dotnet test` with `--logger "console;verbosity=normal"` so each finished test prints a `Passed`/`Failed` line that can be counted.

**Infrastructure:**
- `TestDatabaseContext` (`FinanceApp.Tests/Infrastructure/`) — implements `IDatabaseContext` using a GUID-named SQLite in-memory database (`file:{guid}?mode=memory&cache=shared`). The connection is opened once in the constructor and kept alive for the test lifetime.
- `FinanceApp.csproj` includes `net10.0` as an additional TFM alongside the MAUI platform targets so the test project can reference it. `OutputType` and `UseMaui` are conditional on non-`net10.0` builds.

**Isolation:** xUnit instantiates a new test class per test method. Each test declares `TestDatabaseContext` and `FinanceService` (or `NSubstitute` mocks) as constructor-injected fields, giving a fresh isolated environment per test with zero setup boilerplate.

**Naming convention:** `MethodName_Scenario_ExpectedResult` (e.g., `SaveEntryAsync_RecurrentEntry_AppearsFromStartDateOnwards`).

**Date normalization:** Always use `new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Local)` for `StartDate` in tests to match the `DateTimeKind.Local` comparisons inside `IsActiveForMonth`.

**Member ordering inside test classes:** private fields → constructor → `[Fact]` methods (grouped by the service method under test).

### E2E tests
`FinanceApp.UITests/` — Appium 2 + UiAutomator2 driving the Android app on an emulator (`emulator-5554` must be running). Not part of the default `dotnet test` above. Full setup in `FinanceApp.UITests/README.md`.

**Run:**
1. Build the APK (required after any app change; Fast Deployment APKs can't be used): `dotnet build FinanceApp/FinanceApp.csproj -f net10.0-android -c Debug -p:EmbedAssembliesIntoApk=true -o artifacts/e2e-apk`
2. Run the relevant classes: `dotnet test FinanceApp.UITests/FinanceApp.UITests.csproj --logger "console;verbosity=normal" --filter "FullyQualifiedName~DeleteEntryTests|FullyQualifiedName~EditEntryTests"`. Each test takes ~20–30 s locally. The full suite (no filter) is for CI; see "Definition of done". Don't build anything else while it runs: a busy machine slows the emulator into timeouts.

**CI:** `e2e.yml` builds the APK once and runs `FinanceApp.UITests/run-e2e.sh` on emulators: the full suite split into 3 shards after each merge to `master` (classes are dealt to shards by test count), and only the smoke set (`[Trait("Smoke", "true")]`, ~13 critical journeys) on pull requests. Failed tests are rerun once; one that passes on the rerun shows up as a "Flaky E2E test" warning instead of failing the run. Tag a new test as smoke only if it is a critical journey not covered by the existing smoke tests.

**Structure:**
- `Tests/` — one class per feature area (`AddEntryTests`, `EditEntryTests`, `FieldHelpTests`, `DeleteEntryTests`, `EntryActionsMenuTests`, `EntryStatusTests`, `MonthSummaryTests`, `PartialPaymentTests`, `PayEntryTests`, `HoldHintTests`, `PartialPaymentFlagTests`, `PaymentRecordsTests`, `OverBudgetTests`, `EstimatedAmountTests`, `DueDateTests`, `MonthNavigationTests`, `TopBarTests`, `SectionToggleTests`, `AlternatingRowsTests`, `CategoryTests`, `ReportsTests`, `PaymentSourceTests`, `CreditCardBillTests`, `AppLockTests`, `SetupTests`, `SetupRerunTests`, `SettingsTests`, `DataManagementTests`). Each class derives from `E2ETestBase` (which skips the first-run setup wizard unless constructed with `skipSetup: false`) and must carry `[Collection(E2ECollection.Name)]` and `[Trait("Category", "E2E")]`. Data the test starts from (entries, payment sources, partial payments that "already exist") is seeded through the base constructor, `base(server, data => data.AddEntry(...))`, which writes it into the DB before the app starts (`SeedData`); creating it through the UI costs ~10 s per entry. Use the UI only for the behaviour under test. The "Segure um lançamento" card is off in tests unless the class passes `showHoldHint: true`.
- `Pages/` — page objects (`MainPageObject`, `AddEntryPageObject`, `CategoriesPageObject`, `ReportsPageObject`, `PaymentSourcesPageObject`, `MonthPickerPopupObject`, `PartialPaymentPopupObject`, `PayEntryPopupObject`, `FieldHelpPopupObject`, `SecurityPageObject`, `PinPageObject`, `SetupPageObject`, `SettingsPageObject`, `AboutPageObject`, `SystemFilePickerObject` for Android's file picker). Tests never call Appium directly; add a page object method instead. User-facing pt-BR texts the tests select by live in `AppLabels`.
- `Infrastructure/` — `AppSession` (driver, waits, gestures, diagnostics), `DeviceDatabase` + `TableRows` (DB assertions), `SeedData` (starting data written with plain SQL), `DeviceFiles` (reads files the app wrote, puts files in Downloads for the file picker), `AppFormat` (expected money/month/count strings and enum values).

**Rules:**
- Locate elements by `AutomationId` (Android `resource-id`). Any element a test interacts with or asserts on needs an `AutomationId` in XAML, named after its role (e.g. `OutcomeTotalLabel`, `SaveEntryButton`).
- Never hardcode formatted values: use `AppFormat.Money`, `AppFormat.MonthTitle`, `AppFormat.EntryCount`.
- Always wait (`WaitForVisible`, `WaitForText`, `WaitForGone`), never sleep. The month `CarouselView` keeps neighbour months in the tree, so only consider *displayed* elements.
- Assert both the UI reaction and the persisted state (`GetEntryRowsAsync`, `GetMonthlyEntryRowsAsync`, `GetCategoryRowsAsync`) when a flow writes to the DB. Row types in `TableRows.cs` mirror the tables and must be updated when the schema changes.
- The run shares one Appium session; before every test the app data is wiped and the app relaunched (empty DB, default categories seeded), so tests must not depend on each other. Creating a session per test was the main cost of the suite, so keep it shared.
- On a timeout, a screenshot + page source are saved to `FinanceApp.UITests/TestResults/diagnostics/`. Check them first when debugging.
- The emulator must use 3-button navigation (see `FinanceApp.UITests/README.md`): with gesture navigation (the Android 15 default) a scroll swipe near the bottom edge sends the app home mid-test.
- CI's emulator has a much smaller screen (320×640, mdpi) than the local one, so rows that fit locally can sit below the fold there. Tests must keep the rows they check on screen (e.g. collapse a credit card bill first), or read a list longer than the screen with `AppSession.TextsWhileScrollingDown`. To reproduce a CI-only failure, run `adb shell wm size 320x640` and `adb shell wm density 160` (`reset` restores them) and rerun the test.

## Git & Pull Request Workflow
- **Default branch:** `master` (there is no `dev` branch). Never commit directly to `master`. It is protected on GitHub: no force pushes or deletion, changes go through a pull request, and the `CI` check (`build-and-test`) must pass before merging. E2E isn't a required check: it is skipped on docs-only PRs, which would then never be mergeable.
- **Branches:** one branch per roadmap task, named `feature/<short-kebab-name>` (bug fixes: `fix/<short-kebab-name>`).
- **Versioning:** every pull request bumps the app version in `FinanceApp/FinanceApp.csproj`, docs-only ones included: add 1 to the last number of `ApplicationDisplayVersion` (`0.0.2` → `0.0.3`, the version users see) and 1 to `ApplicationVersion` (`2` → `3`, the Android `versionCode`, which Play and `adb install -r` need to grow). Versioning started at `0.0.1`; the first two numbers change only when the owner asks. Bump it in the PR's first commit. CI (`.github/scripts/check-version-bump.sh`, in `build-and-test`) fails a PR whose version isn't one above `master`'s; if `master` moves on while the PR is open (another PR merged), merge `master` into the branch and bump again. `release.yml` builds with the csproj's version, and its tag must be `v` + that version.
- **Finishing a task:** once the code is done and the required tests pass (see "Definition of done"), check the version was bumped (see "Versioning"), mark the task done in the roadmap (`ROADMAP.md`), commit, push the branch, and **open the pull request yourself** with the GitHub CLI. Don't leave it for the user. Use `gh pr create --base master --head <branch> --title "<title>" --body-file <file>`, with the body file in the scratchpad.
  - **Title:** imperative, describes the change (e.g. "Add entry deletion via long-press actions menu"), never the branch name.
  - **Body:** follow `.github/pull_request_template.md`: a Summary bullet list, the Version (e.g. "0.0.3 (3)"), Testing (which suites ran and their pass counts; new tests added), and the Roadmap item. End with the Claude Code attribution line.
  - If a PR for the branch already exists (`gh pr view`), push the new commits and update the description with `gh pr edit` instead of opening a second PR.
  - Report the PR URL to the user. Never merge PRs; the user reviews and merges.
- **CI:** `CI` (`main.yml`, build + unit tests) runs on every PR and push to `master`. `E2E (Android)` (`e2e.yml`) runs the smoke set on every PR (except docs-only ones) and the full suite, in 3 shards, on every push to `master` (i.e. after each merge) and on manual dispatch. `Code review (Claude)` (`code-review.yml`) reviews every non-draft PR with `.claude/agents/code-reviewer.md` and posts inline comments; it isn't a required check and is skipped until the owner adds the `CLAUDE_CODE_OAUTH_TOKEN` secret. After opening a PR, check its CI with `gh pr checks <number>`, and fix failures on the same branch. Read the review's comments too (`gh pr view <number> --comments`, `gh api repos/{owner}/{repo}/pulls/<number>/comments`) and fix the valid findings on the same branch; say in the PR which ones you left and why.
- **Reviewing before a PR:** the same `code-reviewer` agent can review the branch locally (`git diff master...HEAD`) before the PR is opened.
- **Release:** `Release (Android)` (`release.yml`) builds a signed AAB, with the csproj's version, on a `v*` tag and uploads it to Play's internal testing track (by hand, it only builds the AAB). The signing key and Play credentials are GitHub secrets. Never create tags or releases unless the user asks. Setup and steps in `RELEASING.md`.
- **Clean up merged branches:** GitHub deletes a PR's branch when it is merged (the repo's "Automatically delete head branches" setting), so only local branches need cleaning. When starting a new task (after `git checkout master && git pull`), delete every local branch whose PR is merged into `master`, then run `git fetch --prune`. PRs are squash-merged, so `git branch --merged` doesn't detect them. Use `gh pr list --state merged --base master --json headRefName,headRefOid`, and force-delete (`git branch -D`) a branch only when its local tip equals the merged PR's `headRefOid`. If they differ, the branch has unpushed work: keep it and tell the user. Never delete `master` or the current branch.
- If `gh` is missing or not authenticated (`gh auth status`), tell the user to run `winget install GitHub.cli` and/or `gh auth login`. Don't try to work around it.

## Project Structure
- **Data/:** `DatabaseContext.cs` — SQLite singleton connection + table creation via `GetConnectionAsync()`. `IDatabaseContext` is the interface used for DI and test substitution.
- **Models/:** Clean POCOs (no persistence attributes). `FinancialEntry` is the template/parent; `FinancialMonthlyEntry` is the physical override; `FinancialPayment` is one partial payment recorded against a `FinancialMonthlyEntry`; `FinancialCategoryEntry` links an entry to one of its categories (an entry can have several; `Position` 0 is the main one, shown as the row's icon); `CategoryReport` and `CategoryTotal` are the non-persisted read models of "Relatórios"; `MonthlyEntryProjection` is the non-persisted read model returned to ViewModels; `CreditCardBill` is the non-persisted read model grouping a month's outcomes paid with one credit card; `PaymentSourceSummary` is the non-persisted read model pairing a payment source with its used credit limit, shown in "Contas e cartões" and the flyout footer. `SetupLink` records which setup wizard row created an entry (by id), so running the wizard again opens with it and updates it.
- **Services/:** All DB access is mediated by `IFinanceService` / `FinanceService`. Business logic lives here, not in ViewModels.
- **ViewModels/:** UI state only. Depend on `IFinanceService` via constructor injection.
- **Views/:** XAML pages and `CommunityToolkit.Maui.Views.Popup` subclasses.
- **Controls/:** Reusable code-only UI controls (e.g. `SlideOutPanel`, the animated entry actions menu revealed by long press; `SwipePager`, the month summary pages switched by swiping or tapping dots. On Android `Platforms/Android/SwipePagerHandler.cs` keeps the month carousel from stealing its swipes).
- **Platforms/Android/Resources/xml/:** Android backup rules (`backup_rules.xml` up to Android 11, `data_extraction_rules.xml` from 12). They leave out SecureStorage's file, whose Keystore key can't be restored on another phone; its name contains the package id (`io.github.henriquegouvea.mensal`, final since it can't change after the first Play upload).
- **docs/:** the GitHub Pages site (Jekyll, served from `master`): the privacy policy (`/privacidade/`) and terms of use (`/termos/`) that Play and "Sobre o Mensal" (`AboutViewModel`) link to; keep their permalinks. Any change in what the app stores, sends or shows (ads, accounts, sync, analytics, a new permission) must update the policy, and its date, before it ships.
- **fastlane/:** the pt-BR Play Store listing (texts, icon, feature graphic, screenshots) and the HTML sources of the graphics; see `fastlane/README.md`. Keep the texts true to the app.
- **Field help:** every field of `AddEntryPage` has a "?" (`HelpButton` style, `AutomationId` `<EntryField>HelpButton`) that opens `FieldHelpPopup`. A new field needs a value in `EntryField`, its pt-BR text in `EntryFieldHelp` (plain words, everyday examples) and the button; keep the texts in step with what the field does.
- **Behaviors/:** Reusable `Behavior<T>` classes attached in XAML (e.g. `CurrencyMaskBehavior`, which turns an `Entry` into an "R$ 1.000,00" currency field; bind its `Value` instead of the entry's `Text`).
- **Converters/:** Format every displayed amount with `MoneyConverter` (never a raw `StringFormat`), so the app shows a single currency format. Value converters use a `static readonly Instance` singleton pattern (e.g., `EntryTypeToColorConverter.Instance`). They are not registered in DI — reference them directly in XAML via `{x:Static}`.
- **Brand:** the app is "Mensal" (tagline "Todas as contas, um só rumo."). Use the palette in `Resources/Styles/Colors.xaml` (`Primary` plum, `Secondary` lilac, `Accent` amber with `AccentText`, `Income` green, `Outcome` red; `PrimaryBrush` for `Brush` properties like `Stroke`) instead of hard-coded colors. The mark (calendar sheet with an R$ coin) lives in `Resources/AppIcon`, `Resources/Splash/splash.svg` and `Resources/Images/brand_logo.svg`; its "R$" is drawn with strokes, not text, so it renders the same on any build machine. `AppShell` is created by DI before `App` loads its resources, so `AppShell.xaml` must use `DynamicResource` for the palette (a `StaticResource` crashes on start).
- **UI theme ("Calendário", concept 1):** plum top bar on every page (set by the `Shell` style), `AppBackground` lilac-white pages, white rounded cards with a soft plum shadow, amber "+". Build screens from the shared styles in `Resources/Styles/Styles.xaml` instead of local colors and sizes: `Card` (sections, list rows, settings groups), `PopupCard` + `PopupTitle` (popups), `FieldCaption` (small caption above a field), `FieldColumn` (each field of a row of fields side by side, so they stay aligned when a caption wraps), `Hint`, `RowTitle`, `GroupHeader`, `SecondaryButton` (lilac "Cancelar" beside the default plum button), `TextButton`, `FabButton`, `Badge` + `BadgeLabel` ("±", "3/10"), and `SegmentedControl` + `SegmentOption` + `SegmentLabel` (every type choice, e.g. Despesa/Receita). Surface colors are `CardBackground`, `Ink`, `Muted`, `Line`, `LineStrong`, `Paid`, `Partial`, the section tints and `BillTint`/`BillAccent` (don't name a color like a style: a color and a style both keyed `Card` crashed the app). Android ignores `Shadow.Opacity`, so put the transparency in the shadow's brush color (`#1A3C145A`); implicit styles don't apply to `Shadow`. Text fields and pickers get their underline (lilac, plum when focused) from `Platforms/Android/InputUnderline.cs`. The app is light only (`App` sets `UserAppTheme = AppTheme.Light`).

## DI Registration
All registrations are in `MauiProgram.cs`:
- `IDatabaseContext` → Singleton (resolved by `DatabaseContext`)
- `IFinanceService`, `ICategoryService`, `IPaymentSourceService`, `IPreferencesService`, `ISecureStorageService`, `IAppLockService`, `IUserProfileService`, `ISetupService`, `IAlertService`, `IWriteGuard`, `IDataManagementService`, `TimeProvider`, `IFileSystem` (`FileSystem.Current`), `IMediaPicker` (`MediaPicker.Default`), `IShare` (`Share.Default`), `IFilePicker` (`FilePicker.Default`), `IAppInfo` (`AppInfo.Current`), `IBrowser` (`Browser.Default`), `ILauncher` (`Launcher.Default`) → Singleton
- `IBiometricService` → Singleton: `BiometricService` (AndroidX BiometricPrompt, in `Platforms/Android`) on Android, `UnavailableBiometricService` elsewhere
- `IRecentsPrivacyService` → Singleton: `RecentsPrivacyService` (in `Platforms/Android`; hides the app in the recent apps list while a PIN is on and "Ocultar conteúdo nos apps recentes" is set) on Android, `UnavailableRecentsPrivacyService` elsewhere
- `App` shows the setup wizard (`SetupPage`, modal, via `AppShell.ShowSetupAsync`) on the first run (`ISetupService.ShouldShowAsync`); otherwise it locks itself with `PinPage` (modal) on start when a PIN is set, and on resume after `AppLockService.LockTimeout` in the background. From the fifth wrong PIN in a row, `AppLockService` locks the keypad for 30 s, doubling each time up to an hour (counted in preferences, so killing the app doesn't reset it)
- `AppShell` → Singleton, injected into `App`. Its menu is "Início" (`MainPage`), "Categorias", "Contas e cartões", "Relatórios" (`ReportsPage`, the month's incomes and outcomes by category as a table, a pie or a column chart drawn by `CategoryChart`) and "Configurações" (`SettingsPage`, which edits the name and photo with `ProfileEditPopup`, pushes `SecurityPage`, reruns the setup wizard and, under "Seus dados", exports, imports or wipes the data with `DataManagementViewModel`; under "Sobre", it pushes `AboutPage`, with the version, the privacy policy and terms links, the contact e-mail and `OpenSourceNoticesPage`, which shows `Resources/Raw/open_source_notices.txt`). Its flyout header greets the user with their name and photo (`UserProfileViewModel`), and its flyout footer lists the payment source balances and the credit cards' available limits (`PaymentSourceBalancesViewModel`, reloaded each time the flyout opens)
- `IMessenger` → Singleton (`WeakReferenceMessenger.Default`), used to broadcast `CategoriesChangedMessage`, `PaymentSourcesChangedMessage`, `SetupCompletedMessage`, `ProfileChangedMessage` and `DataReplacedMessage` (after a wipe or an import) so `MainViewModel` (and every view showing payment sources) refreshes
- `MainViewModel`, `AddEntryViewModel`, `CategoriesViewModel`, `ReportsViewModel`, `CategoryEditViewModel`, `PaymentSourcesViewModel`, `PaymentSourceEditViewModel`, `PaymentSourceBalancesViewModel`, `MonthPickerViewModel`, `PartialPaymentViewModel`, `PayEntryViewModel`, `FieldHelpViewModel`, `PinViewModel`, `SecurityViewModel`, `SetupViewModel`, `UserProfileViewModel`, `ProfileEditViewModel`, `DataManagementViewModel`, `AboutViewModel`, `MainPage`, `AddEntryPage`, `CategoriesPage`, `ReportsPage`, `CategoryEditPopup`, `PaymentSourcesPage`, `PaymentSourceEditPopup`, `MonthPickerPopup`, `PartialPaymentPopup`, `PayEntryPopup`, `FieldHelpPopup`, `PinPage`, `SecurityPage`, `SetupPage`, `SettingsPage`, `ProfileEditPopup`, `AboutPage`, `OpenSourceNoticesPage` → Transient

Never manually instantiate services or ViewModels. If a new service or VM is added, register it in `MauiProgram.cs`.

## Data Flow Architecture
```
SQLite (FinanceDataV3.db3)
  └─ DatabaseContext (Singleton, lazy-init connection)
       └─ FinanceService (all queries via GetConnectionAsync())
            └─ MainViewModel / MonthViewModel (no direct DB access)
                 └─ MainPage / AddEntryPage (XAML binding only)
```

## Key Architectural Patterns

**Observable Properties:** Use `[ObservableProperty]` from CommunityToolkit.Mvvm. The backing field uses `camelCase` with NO `_` prefix (e.g., `[ObservableProperty] string title;` generates `Title`). The `_` prefix is reserved for non-observable private fields injected via constructor.

**Page/Popup → ViewModel Communication:** `AddEntryPage` receives `AddEntryViewModel` via DI. After a save, the ViewModel invokes a callback delegate (`SetSaveCallback`) that the parent ViewModel registered, so `MainViewModel` refreshes the active `MonthViewModel` without coupling Views to ViewModels.

**Popup and Page Resolution at Runtime:** Popups and pushed pages (e.g. `AddEntryPage`, opened with `Navigation.PushAsync`) are resolved from the DI container in code-behind via `Handler?.MauiContext?.Services.GetService<T>()`, not via constructor injection into the page. This is the required pattern because `MainPage` is Transient and the popup/page must be a fresh instance each open.

**Table Creation:** Use `CreateFlags.ImplicitPK | CreateFlags.AutoIncPK` in `DatabaseContext.GetConnectionAsync()` so domain models stay free of SQLite attributes.

**Async DB Access:** All DB operations are async. `GetConnectionAsync()` uses a lazy-init pattern — call it at the start of every service method.

**Multi-row writes:** A write that touches more than one row runs in one transaction (`FinanceService.InTransactionAsync`, or `RunInTransactionAsync` with the synchronous `SQLiteConnection` inside), so an app killed halfway leaves no half-made change.

**Cached categories and payment sources:** `CategoryService` and `PaymentSourceService` read their table once and keep the list (`GetAllAsync`) until one of their own writes; `FinanceService` reads them through these services, not from the DB. The list items are shared, so never change them (build a new object to save). Any other code that writes those tables (`SetupService`, `DataManagementService`) must call `ClearCache()` on the service after the write; the change messages aren't used for this because their recipients' order isn't guaranteed, so a view could reload before the cache is cleared. Indexes are created in `DatabaseContext.CreateIndexesAsync`.

**Failed writes:** Services never catch exceptions. A ViewModel runs every write the user triggers through `IWriteGuard.TryAsync`, the one place that logs the error (`ILogger`, with no provider in Release) and shows "Não foi possível salvar. Tente de novo."; when it returns false, the ViewModel stops (no save callback, no refresh). Never use `Console.WriteLine`.

**Backup format:** "Exportar dados" writes every table as a `DataBackup` (JSON, `BackupJsonContext`) and "Importar backup" restores it with the same ids (`DataManagementService`). A new table or column must be added to `DataBackup` too, and a change that older backups can't be read into needs a migration on import and a bump of `DataBackup.CurrentVersion` (newer backups are refused with "Atualize o app").

**Fixed Timeline:** The dashboard uses a fixed range of ±24 months from the current date, pre-populated during `InitializeAsync`. Do not use dynamic scroll extension (lazy loading of months) to maintain CarouselView stability.

## Coding Standards (SOLID & DRY)
- **Null Safety:** Initialize strings with `string.Empty` (e.g., `public string Name { get; set; } = string.Empty;`).
- **DI:** Always resolve dependencies via Constructor Injection. Avoid manual instantiation of services/VMs.
- **Comments:** Avoid comments for self-explanatory code. If complex logic requires explanation, **comment in English**.

## Naming Conventions
- **Private fields:** camelCase with `_` prefix (e.g., `_financeService`).
- **Observable Properties:** camelCase WITHOUT `_` prefix when using `[ObservableProperty]`.
- **Methods/Classes:** PascalCase.

## Persistence Strategy
- **Current:** All DB access via `IFinanceService` using the `DatabaseContext` Singleton.
- **Future-Proofing:** Keep Models clean of persistence logic to facilitate future separation between DTOs and Entities.
- **Fluent Mapping:** Use `CreateFlags.ImplicitPK | CreateFlags.AutoIncPK` in `CreateTableAsync` to maintain clean domain models.

## Business Logic & Vision
- **Monthly Perspective:** The app focuses on a monthly financial view.
- **Automated Distribution:** Incomes and outcomes (Installments or Recurrent) must be automatically distributed across months.
- **Entry Types:**
  - `OneTime`: Single occurrence.
  - `Installments`: Fixed number of payments spread over N months.
  - `Recurrent`: Monthly recurring entries without a fixed end date.
  - `Annual`: Falls in the same month(s) every year (IPVA, IPTU, licenciamento): `TotalInstallments` are the installments within each year, in consecutive months from `StartDate`'s month (one when null).
- **Payment source terminology (pt-BR UI):** a `PaymentSource` of type `CreditCard` is always shown as "Cartão de crédito", never just "Cartão": bank accounts come with a (debit) card too, so "Cartão" alone doesn't tell them apart. Bank accounts are "Conta" / "Conta bancária", meal vouchers "Vale".
- **Credit card bill:** a credit card has a bill due day (`PaymentSource.BillDueDay`) and the bank account that pays it (`BillPaymentSourceId`). Each month, the outcomes paid with the card are grouped under its bill (`CreditCardBill`, built in `MonthViewModel`), fall due on the bill's day instead of their own `DueDay`, and are paid together with "Pagar fatura" (`IFinanceService.SetCreditCardBillStatusAsync`). The bill never adds to the month's totals: its entries are already counted. Outcomes paid with a card are never estimated nor partially paid, so the entry page hides both switches for them. Account and voucher balances are only what the user types; a card's limit is typed too, but its available limit is computed: the limit minus what is unpaid on the card's outcomes up to the current month plus the installments still to come (`IFinanceService.GetUsedCreditLimitsAsync`).
- **Account used to pay:** an entry may have no payment source. "Pagar"/"Receber" then asks for one (`PayEntryPopup`, which also confirms the amount of an estimated entry), and so does each partial payment. It is stored on the month (`FinancialMonthlyEntry.PaymentSourceId`) or on the payment (`FinancialPayment.PaymentSourceId`), not on the entry, and is only a record: credit card bills and limits still use the entry's own source. A settled month's `PaidAmount`, when set, is its actual amount, even below the planned one.
- **Future Roadmap:** Transitioning to a distributed architecture (Web App + MAUI) consuming a centralized Web API. Logic must be decoupled from local storage to facilitate this migration.

## Domain Model Reference (Vision)
The system will evolve into a projection-based model:

- **FinancialEntry:** The "Template" or "Parent" entry. Can be Income or Outcome.
  - **Recurrence:** `OneTime`, `Installments` (fixed end date), or `Recurrent` (perpetual).
  - **Flexibility:** Supports various intervals (Monthly, Weekly, Biweekly or custom).
  - **Automated Projection:** The system projects `FinancialMonthlyEntry` instances based on the `FinancialEntry` rules (e.g., a 5th-of-the-month DueDate).
  - **PaymentSource:** Linked to `BankAccount` or `CreditCard`.

- **FinancialMonthlyEntry:** The "Instance" or "Occurrence".
  - Represents the actual state of a `FinancialEntry` in a specific `Month`.
  - **Status:** `Pending`, `Paid`, or `PartiallyPaid`.
  - **PartiallyPaid Logic:** For progressive expenses (e.g., Supermarket). Tracks accumulated spending against a `TotalAmount` throughout the month.
  - **Lazy Persistence:** Only persisted when the user modifies a specific month. Otherwise, it exists only as a virtual projection computed at runtime.

- **Month:** The Period Container.
  - Aggregates `FinancialMonthlyEntry` instances for a specific Year/Month.
  - Acts as the root for monthly reporting and dashboard views.

- **Categorization:** Dynamic mapping via `FinancialCategoryEntry`. Allows a `FinancialEntry` to belong to multiple categories for granular reporting.

- **Payment & Tracking:**
  - `FinancialEntryStatus`: Lifecycle of the parent (InProgress, Cancelled, Finished).
  - `FinancialMonthlyEntryStatus`: Immediate state of the month's obligation.

## Merge Logic (Projection Engine)
When loading a month, the service must merge two sources:
1. **Physical records:** `FinancialMonthlyEntry` rows in the DB for that period.
2. **Virtual projections:** `FinancialEntry` templates active in that period that have no corresponding physical instance.

A `FinancialEntry` template is "active" in a given month when:
- `OneTime`: `StartDate` falls within that month.
- `Installments`: month is between `StartDate` and `StartDate + TotalInstallments months`.
- `Recurrent`: month is on or after `StartDate` (no end date).
- `Annual`: month is on or after `StartDate` and `(months since StartDate) % 12 < TotalInstallments` (1 when null).
- For every type, when `EndDate` is set, the month must also be on or before `EndDate` (set by the "this and future months" delete scope).

The merge result is a unified list consumed by `MonthViewModel`. Only physical `FinancialMonthlyEntry` records represent user-confirmed state; virtual projections are computed on-the-fly and not written to the DB unless the user acts on them.
