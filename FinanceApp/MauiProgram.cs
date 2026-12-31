using FinanceApp.Data;
using FinanceApp.Controls;
using FinanceApp.Services;
using FinanceApp.ViewModels;
using FinanceApp.Views;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using CommunityToolkit.Mvvm.Messaging;

namespace FinanceApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        AppCulture.Apply();

        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            })
            .ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                handlers.AddHandler<SwipePager, SwipePagerHandler>();
#endif
            });
#if ANDROID
        InputUnderline.Apply();
#endif
#if DEBUG
        builder.Logging.AddDebug();
#endif
        builder.Services.AddSingleton<IDatabaseContext, DatabaseContext>();
        builder.Services.AddSingleton<IFinanceService, FinanceService>();
        builder.Services.AddSingleton<IPreferencesService, PreferencesService>();
        builder.Services.AddSingleton<ICategoryService, CategoryService>();
        builder.Services.AddSingleton<IPaymentSourceService, PaymentSourceService>();
        builder.Services.AddSingleton<ISecureStorageService, SecureStorageService>();
        builder.Services.AddSingleton<IAppLockService, AppLockService>();
        builder.Services.AddSingleton<IUserProfileService, UserProfileService>();
        builder.Services.AddSingleton<ISetupService, SetupService>();
        builder.Services.AddSingleton<IAlertService, AlertService>();
        builder.Services.AddSingleton<IWriteGuard, WriteGuard>();
        builder.Services.AddSingleton<IDataManagementService, DataManagementService>();
        builder.Services.AddSingleton(FileSystem.Current);
        builder.Services.AddSingleton(MediaPicker.Default);
        builder.Services.AddSingleton(Share.Default);
        builder.Services.AddSingleton(FilePicker.Default);
        builder.Services.AddSingleton(AppInfo.Current);
        builder.Services.AddSingleton(Browser.Default);
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton(TimeProvider.System);
#if ANDROID
        builder.Services.AddSingleton<IBiometricService, BiometricService>();
        builder.Services.AddSingleton<IRecentsPrivacyService, RecentsPrivacyService>();
#else
        builder.Services.AddSingleton<IBiometricService, UnavailableBiometricService>();
        builder.Services.AddSingleton<IRecentsPrivacyService, UnavailableRecentsPrivacyService>();
#endif
        builder.Services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<AddEntryViewModel>();
        builder.Services.AddTransient<CategoriesViewModel>();
        builder.Services.AddTransient<ReportsViewModel>();
        builder.Services.AddTransient<CategoryEditViewModel>();
        builder.Services.AddTransient<MonthPickerViewModel>();
        builder.Services.AddTransient<PartialPaymentViewModel>();
        builder.Services.AddTransient<PayEntryViewModel>();
        builder.Services.AddTransient<FieldHelpViewModel>();
        builder.Services.AddTransient<PaymentSourcesViewModel>();
        builder.Services.AddTransient<PaymentSourceEditViewModel>();
        builder.Services.AddTransient<PaymentSourceBalancesViewModel>();
        builder.Services.AddTransient<PinViewModel>();
        builder.Services.AddTransient<SecurityViewModel>();
        builder.Services.AddTransient<SetupViewModel>();
        builder.Services.AddTransient<UserProfileViewModel>();
        builder.Services.AddTransient<ProfileEditViewModel>();
        builder.Services.AddTransient<DataManagementViewModel>();
        builder.Services.AddTransient<AboutViewModel>();

        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<AddEntryPage>();
        builder.Services.AddTransient<CategoriesPage>();
        builder.Services.AddTransient<ReportsPage>();
        builder.Services.AddTransient<CategoryEditPopup>();
        builder.Services.AddTransient<MonthPickerPopup>();
        builder.Services.AddTransient<PartialPaymentPopup>();
        builder.Services.AddTransient<PayEntryPopup>();
        builder.Services.AddTransient<FieldHelpPopup>();
        builder.Services.AddTransient<PaymentSourcesPage>();
        builder.Services.AddTransient<PaymentSourceEditPopup>();
        builder.Services.AddTransient<PinPage>();
        builder.Services.AddTransient<SecurityPage>();
        builder.Services.AddTransient<SetupPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<ProfileEditPopup>();
        builder.Services.AddTransient<AboutPage>();
        builder.Services.AddTransient<OpenSourceNoticesPage>();

        return builder.Build();
    }
}