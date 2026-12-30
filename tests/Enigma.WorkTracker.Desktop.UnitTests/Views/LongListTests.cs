using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Enigma.WorkTracker.Desktop.Views.Assistant;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The task list, the timeline and the chat build only what is in view, and still scroll as a whole list does.</summary>
[Collection<HeadlessCollection>]
public sealed class LongListTests(HeadlessSession session)
{
    private const int Many = 500;

    [Fact]
    public Task ATopicWithManyItems_BuildsOnlyThoseInView() => session.RunAsync(
        async shell =>
        {
            TopicPageView page = await OpenLongTopicAsync(shell);

            Assert.InRange(Cards<WorkCard>(page).Count, 5, 60);
            Assert.InRange(Cards<SettingsCardExpander>(page).Count, 5, 60);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task TheTimeline_ScrollsToItsLastFollowUp() => session.RunAsync(
        async shell =>
        {
            TopicPageView page = await OpenLongTopicAsync(shell);
            ScrollViewer scroll = Scroll(page, "TimelineScroll");

            await shell.WaitAsync(
                () =>
                {
                    scroll.ScrollToEnd();
                    page.UpdateLayout();
                    return Cards<SettingsCardExpander>(page).Any(card => TitleOf(card) == "F0" && IsInView(card, scroll));
                },
                "the oldest follow-up");
            Assert.InRange(Cards<SettingsCardExpander>(page).Count, 5, 60);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task ACard_ExpandedInTheMiddle_StaysWhereItIs() => session.RunAsync(
        async shell =>
        {
            TopicPageView page = await OpenLongTopicAsync(shell);
            ScrollViewer scroll = Scroll(page, "TimelineScroll");
            scroll.Offset = new Vector(0, 5000);
            page.UpdateLayout();
            SettingsCardExpander card = Cards<SettingsCardExpander>(page).First(candidate => IsInView(candidate, scroll));
            FollowUpCardViewModel followUp = Assert.IsType<FollowUpCardViewModel>(card.DataContext);
            double top = TopOf(card, scroll);

            followUp.IsExpanded = true;
            await Task.Delay(400, TestContext.Current.CancellationToken);
            page.UpdateLayout();

            // The panel may have given the follow-up another card.
            SettingsCardExpander expanded = Assert.Single(Cards<SettingsCardExpander>(page), candidate => candidate.IsExpanded);
            Assert.Same(followUp, expanded.DataContext);
            Assert.InRange(TopOf(expanded, scroll), top - 1, top + 1);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task Tab_GoesFromCardToCard_PastTheEdgeOfTheView() => session.RunAsync(
        async shell =>
        {
            TopicPageView page = await OpenLongTopicAsync(shell);
            Cards<WorkCard>(page)[0].Focus();
            List<string?> visited = [];

            for (int i = 0; i < 40; i++)
            {
                visited.Add((shell.Window.FocusManager?.GetFocusedElement() as Control)?.DataContext is TaskRowViewModel task ? task.Title : null);
                shell.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                page.UpdateLayout();
            }

            Assert.Equal(Enumerable.Range(0, 40).Select(i => $"T{i:000}"), visited);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task TheChat_EndsAtItsLastLine_WhileAnAnswerGrows() => session.RunAsync(
        async shell =>
        {
            AssistantPanelViewModel panel = shell.Get<AssistantPanelViewModel>();
            panel.Open();
            for (int i = 0; i < Many; i++)
            {
                // Heights that vary, so that the height of what is out of view is never guessed right.
                panel.Messages.Add(new ChatMessageViewModel(i % 2 == 0 ? ChatRole.User : ChatRole.Assistant, string.Join('\n', Enumerable.Repeat($"Line of {i}", 1 + (i * 7 % 23)))));
            }

            AssistantPanelView view = await shell.FindAsync<AssistantPanelView>();
            ScrollViewer scroll = Scroll(view, "MessagesScroller");
            await shell.WaitAsync(() => EndsWith(view, scroll, panel.Messages[^1]), "the last message");
            Assert.InRange(view.GetVisualDescendants().OfType<ContentPresenter>().Count(presenter => presenter.DataContext is ChatMessageViewModel && presenter.Content is ChatMessageViewModel), 1, 60);

            ChatMessageViewModel answer = new(ChatRole.Assistant) { IsStreaming = true };
            panel.Messages.Add(answer);
            for (int i = 0; i < 60; i++)
            {
                answer.Text += $"More of the answer, line {i}\n";
                await shell.WaitAsync(() => EndsWith(view, scroll, answer), $"the end of the answer after line {i}");
            }
        },
        TestContext.Current.CancellationToken);

    private static async Task<TopicPageView> OpenLongTopicAsync(HeadlessShell shell)
    {
        Project project = Entities.Project("Long");
        Topic topic = Entities.Topic(project.Id, "History");
        await shell.Get<IWorkTrackerStore>().InsertAllAsync(
            new WorkspaceData(
                [project],
                [topic],
                [.. Enumerable.Range(0, Many).Select(i => Entities.Task(topic.Id, $"T{i:000}"))],
                [.. Enumerable.Range(0, Many).Select(i => Entities.FollowUp(topic.Id, $"F{i}", new DateTime(2020, 1, 1).AddDays(i)) with { Description = $"Notes of {i}\n\n- one\n- two" })]),
            TestContext.Current.CancellationToken);
        shell.Navigator.OpenTopic(topic.Id);
        return await shell.FindAsync<TopicPageView>(page => Cards<WorkCard>(page).Count > 0 && Cards<SettingsCardExpander>(page).Count > 0);
    }

    private static List<T> Cards<T>(Control root)
        where T : Control
        => [.. root.GetVisualDescendants().OfType<T>().Where(card => card.IsEffectivelyVisible && card.DataContext is TaskRowViewModel or FollowUpCardViewModel)];

    private static ScrollViewer Scroll(Control root, string name) => root.GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.Name == name);

    private static string? TitleOf(Control card) => (card.DataContext as FollowUpCardViewModel)?.Title;

    private static double TopOf(Control control, ScrollViewer scroll) => control.TranslatePoint(default, scroll)?.Y ?? double.NaN;

    private static bool IsInView(Control control, ScrollViewer scroll)
        => TopOf(control, scroll) >= -1 && TopOf(control, scroll) + control.Bounds.Height <= scroll.Bounds.Height + 12;

    /// <summary>Whether the list is scrolled to the bottom of <paramref name="message"/>, and nothing is under it.</summary>
    private static bool EndsWith(Control view, ScrollViewer scroll, ChatMessageViewModel message)
        => view.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(presenter => ReferenceEquals(presenter.Content, message)) is { } last
            && Math.Abs(TopOf(last, scroll) + last.Bounds.Height - scroll.Viewport.Height) < 1;
}
