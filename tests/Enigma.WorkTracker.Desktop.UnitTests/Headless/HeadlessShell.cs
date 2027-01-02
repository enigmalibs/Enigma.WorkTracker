using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Composition;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Headless;

/// <summary>
/// The application's window over its own container and a temporary home that holds one project with one topic.
/// Only Claude Code is replaced: no process is started.
/// </summary>
public sealed class HeadlessShell : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly string _home;
    private readonly CancellationToken _cancellationToken;

    private HeadlessShell(ServiceProvider services, string home, CancellationToken cancellationToken)
    {
        _services = services;
        _home = home;
        _cancellationToken = cancellationToken;
        Window = services.GetRequiredService<MainWindow>();
    }

    public MainWindow Window { get; }

    public IPageNavigator Navigator => Get<IPageNavigator>();

    /// <summary>The topic every test finds: two tasks and two follow-ups.</summary>
    public Guid TopicId { get; private set; }

    public T Get<T>()
        where T : notnull
        => _services.GetRequiredService<T>();

    /// <summary>Opens the window as <c>App</c> does, with the storage ready.</summary>
    public static async Task<HeadlessShell> OpenAsync(CancellationToken cancellationToken)
    {
        string home = Path.Combine(Path.GetTempPath(), "worktracker-headless-" + Guid.NewGuid().ToString("N"));
        AppPaths paths = new(home);
        paths.EnsureCreated();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddWorkTrackerCore(paths);
        services.AddWorkTrackerAssistant();
        services.AddEnigmaServices();
        services.AddWorkTrackerDesktop();
        services.AddSingleton<IClaudeCliStatusService, NoClaudeCode>();

        HeadlessShell shell = new(services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }), home, cancellationToken);
        await shell.StartAsync();
        return shell;
    }

    /// <summary>The control of type <typeparamref name="T"/> shown in the window, once <paramref name="ready"/> accepts it.</summary>
    public async Task<T> FindAsync<T>(Func<T, bool>? ready = null)
        where T : Control
    {
        T? found = null;
        await WaitAsync(() => (found = Window.GetVisualDescendants().OfType<T>().FirstOrDefault(control => ready?.Invoke(control) ?? true)) is not null, typeof(T).Name);
        Assert.NotNull(found);
        return found;
    }

    /// <summary>Lets the window work until <paramref name="condition"/> holds; fails after five seconds.</summary>
    public async Task WaitAsync(Func<bool> condition, string what)
    {
        for (int attempt = 0; attempt < 500; attempt++)
        {
            Window.UpdateLayout();
            if (condition())
            {
                return;
            }

            await Task.Delay(10, _cancellationToken);
        }

        Assert.Fail($"Not shown after five seconds: {what}.");
    }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await _services.DisposeAsync();
        Directory.Delete(_home, recursive: true);
    }

    private async Task StartAsync()
    {
        Get<IAppSettingsStore>().Load();
        await Get<IWorkTrackerStore>().InitializeAsync(_cancellationToken);
        await SeedAsync();

        Window.DataContext = Get<MainWindowViewModel>();
        Get<IContentDialogService>().RegisterHost(Window.DialogHost);
        Get<IOverlayService>().RegisterHost(Window.OverlayHost);
        Get<IInfoBarService>().RegisterHost(Window.InfoBarHost);
        Get<IFileDialogService>().SetStorageProvider(Window.StorageProvider);
        Get<IFolderDialogService>().SetStorageProvider(Window.StorageProvider);
        Navigator.Initialize();
        Window.Width = 1280;
        Window.Height = 800;
        Window.Show();
    }

    private async Task SeedAsync()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        Project project = await Get<IProjectService>().CreateAsync(new ProjectDraft { Name = "ERP", Description = "**Bold**" }, _cancellationToken);
        Topic topic = await Get<ITopicService>().CreateAsync(new TopicDraft { ProjectId = project.Id, Name = "Invoices", Description = "Notes" }, _cancellationToken);
        TopicId = topic.Id;

        ITaskService tasks = Get<ITaskService>();
        await tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Late", DueDate = today.AddDays(-3), Priority = TaskPriority.Urgent, Tags = ["money"], Requester = "Accounting" }, _cancellationToken);
        await tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Blocked", Status = TaskItemStatus.Blocked, Description = "Why" }, _cancellationToken);

        IFollowUpService followUps = Get<IFollowUpService>();
        await followUps.CreateAsync(new FollowUpDraft { TopicId = topic.Id, Title = "Call", OccurredAt = DateTime.Today, Description = "- one\n- two" }, _cancellationToken);
        await followUps.CreateAsync(new FollowUpDraft { TopicId = topic.Id, Title = "Visit", OccurredAt = DateTime.Today.AddDays(-40), Precision = FollowUpDatePrecision.Approximate }, _cancellationToken);
    }

    private sealed class NoClaudeCode : IClaudeCliStatusService
    {
        public Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new ClaudeCliStatus(false, null, null, AssistantAuthentication.ApiKey, false, null, null, null, null));
    }
}
