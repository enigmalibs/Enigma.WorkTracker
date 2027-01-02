using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Composition;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Enigma.WorkTracker.Desktop;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        AppPaths paths = AppPaths.CreateDefault();
        paths.EnsureCreated();

        // A desktop app must not depend on the working directory, so config is read beside the executable.
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.Services.AddSerilog(configuration => configuration
#if DEBUG
            .MinimumLevel.Debug()
#else
            .MinimumLevel.Information()
#endif
            .WriteTo.File(
                Path.Combine(paths.LogsDirectory, "worktracker-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7));
        builder.Services.AddWorkTrackerCore(paths);
        builder.Services.AddWorkTrackerAssistant();
        builder.Services.AddEnigmaServices();
        builder.Services.AddWorkTrackerDesktop();

        IHost host = builder.Build();
        IServiceProvider services = host.Services;
        UnhandledExceptionHandler unhandled = services.GetRequiredService<UnhandledExceptionHandler>();
        unhandled.Attach();

        // Before the host starts: hosted services and the storage read the settings when it starts.
        IAppSettingsStore settings = services.GetRequiredService<IAppSettingsStore>();
        settings.Load();

        // Before the start too, so that it is in the log of a start that fails.
        ILogger<App> logger = services.GetRequiredService<ILogger<App>>();
        logger.LogStarting(settings.Current, paths);
        host.Start();
        logger.LogInformation("Enigma.WorkTracker started.");

        services.GetRequiredService<IThemeService>().Apply(settings.Current.Theme);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow mainWindow = services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = services.GetRequiredService<MainWindowViewModel>();

            // All five run before the window is handed over: a service whose host is still
            // unregistered throws the moment a page asks it for a dialog, an overlay or a picker.
            services.GetRequiredService<IContentDialogService>().RegisterHost(mainWindow.DialogHost);
            services.GetRequiredService<IOverlayService>().RegisterHost(mainWindow.OverlayHost);
            services.GetRequiredService<IInfoBarService>().RegisterHost(mainWindow.InfoBarHost);
            services.GetRequiredService<IFileDialogService>().SetStorageProvider(mainWindow.StorageProvider);
            services.GetRequiredService<IFolderDialogService>().SetStorageProvider(mainWindow.StorageProvider);

            services.GetRequiredService<IPageNavigator>().Initialize();
            mainWindow.Opened += OnMainWindowOpened;

            desktop.MainWindow = mainWindow;
            desktop.Exit += (_, _) =>
            {
                SaveTypedSettings(services, logger);

                // Process edge: no message pump remains, so blocking on the stop is acceptable here.
                host.StopAsync().GetAwaiter().GetResult();

                // Asynchronous disposal: the container then disposes the IWorkTrackerStore, which is
                // IAsyncDisposable only (a synchronous Dispose would throw on it).
                if (host is IAsyncDisposable asyncHost)
                {
                    asyncHost.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                else
                {
                    host.Dispose();
                }
            };
        }

        base.OnFrameworkInitializationCompleted();

        void OnMainWindowOpened(object? sender, EventArgs e)
        {
            // Once: Opened fires again when a minimised window is restored on some platforms.
            if (sender is Window window)
            {
                window.Opened -= OnMainWindowOpened;
            }

            unhandled.OnShellOpened();
            OpenStorageAsync(services).Observe(services.GetRequiredService<IUserFeedback>(), "The start could not be completed");
        }
    }

    // The window can be closed with a number just typed, or with the caret still in a path.
    private static void SaveTypedSettings(IServiceProvider services, ILogger<App> logger)
    {
        try
        {
            // On another thread: this one waits, so nothing could go on here after the write.
            Task.Run(services.GetRequiredService<SettingsPageViewModel>().CommitAsync).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The settings typed last could not be saved.");
        }
    }

    private static async Task OpenStorageAsync(IServiceProvider services)
    {
        bool ready = await services.GetRequiredService<StartupService>().RunAsync();
        services.GetRequiredService<IPageNavigator>().NavigateTo(ready ? AppPage.Dashboard : AppPage.Settings);
    }
}
