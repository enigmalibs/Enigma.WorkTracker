using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Enigma.WorkTracker.Desktop.Views;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Desktop.Composition;

/// <summary>Registers the Desktop services, windows, pages and ViewModels.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>The six Enigma.Avalonia.Desktop services (the library ships no registration of its own).</summary>
        public IServiceCollection AddEnigmaServices()
        {
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IContentDialogService, ContentDialogService>();
            services.AddSingleton<IOverlayService, OverlayService>();
            services.AddSingleton<IInfoBarService, InfoBarService>();
            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<IFolderDialogService, FolderDialogService>();
            return services;
        }

        /// <summary>The window, the shell services, the pages (views transient, ViewModels singleton).</summary>
        public IServiceCollection AddWorkTrackerDesktop()
        {
            services.AddSingleton<MainWindow>();
            services.AddSingleton<MainWindowViewModel>();
            services.AddSingleton<TitleBarViewModel>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IAppRestarter, AppRestarter>();
            services.AddSingleton<IPathPicker, PathPicker>();
            services.AddSingleton<IUiDispatcher, UiDispatcher>();
            services.AddSingleton<UiTimerFactory>();
            services.AddSingleton<UiSettings>();
            services.AddSingleton<MessageBar>();
            services.AddSingleton<IUserFeedback, UserFeedback>();
            services.AddSingleton<UnhandledExceptionHandler>();
            services.AddSingleton<IPageFactory, PageFactory>();
            services.AddSingleton<IPageNavigator, PageNavigator>();
            services.AddSingleton<CurrentTopic>();
            services.AddSingleton<AssistantLauncher>();
            services.AddSingleton<StartupService>();
            services.AddSingleton<ReminderInvalidation>();
            services.AddSingleton<ReminderFeed>();
            services.AddSingleton<IDialogViewFactory, DialogViewFactory>();
            services.AddSingleton<IFormDialogService, FormDialogService>();
            services.AddSingleton<IWorkspaceEditor, WorkspaceEditor>();
            services.AddSingleton<IWorkspaceExchanger, WorkspaceExchanger>();
            services.AddSingleton<PageReloaderFactory>();
            services.AddSingleton<WorkspaceNodeCommands>();
            services.AddSingleton<WorkspaceExchangeViewModel>();
            services.AddTransient<TaskEditorViewModel>();
            services.AddTransient<FollowUpEditorViewModel>();
            services.AddSingleton<IAssistantAppContext, AssistantAppContext>();
            services.AddSingleton<IFolderLauncher, FolderLauncher>();
            services.AddSingleton<IAboutDialogService, AboutDialogService>();
            services.AddSingleton<AssistantTurnRunner>();
            services.AddSingleton<AssistantPanelViewModel>();

            services.AddTransient<DashboardPageView>();
            services.AddSingleton<DashboardPageViewModel>();
            services.AddTransient<ProjectsPageView>();
            services.AddSingleton<ProjectsPageViewModel>();
            services.AddTransient<TopicPageView>();
            services.AddSingleton<TopicPageViewModel>();
            services.AddTransient<TaskEditorPageView>();
            services.AddTransient<TaskEditorPageViewModel>();
            services.AddTransient<FollowUpEditorPageView>();
            services.AddTransient<FollowUpEditorPageViewModel>();
            services.AddSingleton<TopicPaneViewModel>();
            services.AddSingleton<TopicTasksViewModel>();
            services.AddSingleton<TopicTimelineViewModel>();
            services.AddSingleton<TopicLayoutViewModel>();
            services.AddTransient<SettingsPageView>();
            services.AddSingleton<SettingsPageViewModel>();

            // The window uses these two sections too.
            services.AddSingleton<AppearanceSettingsViewModel>();
            services.AddSingleton<ShellSettingsViewModel>();

            // The order of the cards on the Settings page.
            services.AddSingleton<ISettingsSection>(provider => provider.GetRequiredService<AppearanceSettingsViewModel>());
            services.AddSingleton<ISettingsSection>(provider => provider.GetRequiredService<ShellSettingsViewModel>());
            services.AddSingleton<ISettingsSection, StorageSettingsViewModel>();
            services.AddSingleton<ISettingsSection, ReminderSettingsViewModel>();
            services.AddSingleton<ISettingsSection, AssistantSettingsViewModel>();
            services.AddSingleton<ISettingsSection, AssistantSignInSettingsViewModel>();
            services.AddSingleton<ISettingsSection, AssistantFileAccessSettingsViewModel>();
            return services;
        }
    }
}
