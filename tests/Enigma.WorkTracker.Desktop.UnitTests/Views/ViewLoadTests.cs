using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.Views;
using Enigma.WorkTracker.Desktop.Views.Assistant;
using Enigma.WorkTracker.Desktop.Views.Dialogs;
using Enigma.WorkTracker.Desktop.Views.Exchange;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Enigma.WorkTracker.Desktop.Views.Projects;
using Enigma.WorkTracker.Desktop.Views.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>Every view loads in the application's window: resources, styles, templates and bindings resolve.</summary>
[Collection<HeadlessCollection>]
public sealed class ViewLoadTests(HeadlessSession session)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static bool Shows(Control root, string text)
        => root.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text?.Contains(text, StringComparison.Ordinal) == true && block.IsEffectivelyVisible);

    [Fact]
    public Task Dashboard() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Dashboard);
            await shell.FindAsync<DashboardPageView>(page => Shows(page, "Late"));
        },
        Ct);

    [Fact]
    public Task Projects() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Projects);
            await shell.FindAsync<ProjectsPageView>(page => Shows(page, "ERP"));
        },
        Ct);

    [Fact]
    public Task Topic() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.OpenTopic(shell.TopicId);
            await shell.FindAsync<TopicPageView>(page => Shows(page, "Late") && Shows(page, "Call"));
        },
        Ct);

    [Fact]
    public Task TaskEditor() => session.RunAsync(
        async shell =>
        {
            await shell.Navigator.OpenTaskEditorAsync(new TaskEditorRequest(shell.TopicId, null, EditorOrigin.Topic));
            await shell.FindAsync<TaskEditorPageView>(page => Shows(page, "ERP › Invoices"));
        },
        Ct);

    [Fact]
    public Task FollowUpEditor() => session.RunAsync(
        async shell =>
        {
            await shell.Navigator.OpenFollowUpEditorAsync(new FollowUpEditorRequest(shell.TopicId, null));
            await shell.FindAsync<FollowUpEditorPageView>(page => Shows(page, "ERP › Invoices"));
        },
        Ct);

    [Fact]
    public Task Settings() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Settings);
            await shell.FindAsync<SettingsPageView>();
            await shell.FindAsync<AppearanceSettingsView>();
            await shell.FindAsync<ShellSettingsView>();
            await shell.FindAsync<StorageSettingsView>();
            await shell.FindAsync<ReminderSettingsView>();
            await shell.FindAsync<AssistantSettingsView>();
            await shell.FindAsync<AssistantSignInSettingsView>();
            await shell.FindAsync<AssistantFileAccessSettingsView>();
        },
        Ct);

    [Fact]
    public Task AssistantPanel() => session.RunAsync(
        async shell =>
        {
            AssistantPanelViewModel panel = shell.Get<AssistantPanelViewModel>();
            panel.Open();
            ChatMessageViewModel answer = new(ChatRole.Assistant, "**Done.**")
            {
                Question = new QuestionViewModel(
                    new QuestionAsked("tool", "Which one?", [new QuestionOption("First", "The first"), new QuestionOption("Second", null)], MultiSelect: true),
                    (_, _) => Task.CompletedTask,
                    () => true),
            };
            answer.Activities.Add(new ToolActivityViewModel("1", "list_projects"));
            answer.Activities.Add(new ToolActivityViewModel("2", "get_topic"));
            answer.Activities[1].Complete(isError: true);
            panel.Messages.Add(new ChatMessageViewModel(ChatRole.User, "Hello"));
            panel.Messages.Add(answer);
            panel.Messages.Add(new ChatMessageViewModel(ChatRole.Assistant, "Still writing") { IsStreaming = true });
            panel.Messages.Add(new ChatMessageViewModel(ChatRole.Notice, "Stopped."));

            await shell.FindAsync<AssistantPanelView>(
                view => Shows(view, "Hello") && Shows(view, "Which one?") && Shows(view, "The first") && Shows(view, "Reading your projects…") && Shows(view, "Still writing") && Shows(view, "Stopped."));
        },
        Ct);

    [Fact]
    public Task ProjectDialog() => session.RunAsync(shell => ShowsInADialogAsync<ProjectEditorView>(shell, () => shell.Get<IWorkspaceEditor>().CreateProjectAsync(Ct)), Ct);

    [Fact]
    public Task TopicDialog() => session.RunAsync(shell => ShowsInADialogAsync<TopicEditorView>(shell, () => shell.Get<IWorkspaceEditor>().EditTopicAsync(shell.TopicId)), Ct);

    [Fact]
    public Task ExportDialog() => session.RunAsync(shell => ShowsInADialogAsync<ExchangeDialogView>(shell, () => shell.Get<IWorkspaceExchanger>().ExportAsync(Ct)), Ct);

    [Fact]
    public Task AboutDialog() => session.RunAsync(shell => ShowsInADialogAsync<AboutView>(shell, () => shell.Get<IAboutDialogService>().ShowAsync(Ct)), Ct);

    [Fact]
    public Task BusyCard() => session.RunAsync(
        async shell =>
        {
            TaskCompletionSource<bool> work = new();
            Task<bool> busy = shell.Get<IUserFeedback>().RunBusyAsync("Importing…", () => work.Task);
            await shell.FindAsync<LoadingCard>(card => Shows(card, "Importing…"));
            work.SetResult(true);
            Assert.True(await busy);
        },
        Ct);

    /// <summary>A view added without a test here would not be loaded by any.</summary>
    [Fact]
    public void EveryView_IsCovered()
    {
        Type[] covered =
        [
            typeof(MainWindow), typeof(LoadingCard), typeof(MarkdownView), typeof(AssistantPanelView), typeof(AboutView), typeof(ExchangeDialogView),
            typeof(DashboardPageView), typeof(ProjectsPageView), typeof(TopicPageView), typeof(TaskEditorPageView), typeof(FollowUpEditorPageView), typeof(EditorHeaderView), typeof(SettingsPageView),
            typeof(ProjectEditorView), typeof(TopicEditorView), typeof(NamedEditorView),
            typeof(AppearanceSettingsView), typeof(ShellSettingsView), typeof(StorageSettingsView), typeof(ReminderSettingsView), typeof(AssistantSettingsView), typeof(AssistantSignInSettingsView), typeof(AssistantFileAccessSettingsView),
        ];

        Type[] views = [.. typeof(MainWindow).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(UserControl)) || type.IsSubclassOf(typeof(Window)))];

        Assert.Empty(views.Except(covered).Select(view => view.Name));
    }

    /// <summary>Opens a dialog, waits for its view, then cancels it.</summary>
    private static async Task ShowsInADialogAsync<TView>(HeadlessShell shell, Func<Task> open)
        where TView : Control
    {
        Task dialog = open();
        await shell.FindAsync<TView>();
        await shell.Get<IContentDialogService>().HideAsync();
        await dialog;
    }
}
