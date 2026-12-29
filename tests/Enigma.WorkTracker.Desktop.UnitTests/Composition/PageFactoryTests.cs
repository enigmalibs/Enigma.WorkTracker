using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Composition;

/// <summary>
/// Over the application's own registrations. <see cref="HeadlessShell"/> validates them when it builds the
/// container: a missing service, or a constructor cycle, fails every headless test.
/// </summary>
[Collection<HeadlessCollection>]
public sealed class PageFactoryTests
{
    private readonly HeadlessSession _session;

    public PageFactoryTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task EveryPage_IsANewView_OverItsViewModel() => _session.RunAsync(
        async shell =>
        {
            IPageFactory pages = shell.Get<IPageFactory>();

            foreach (AppPage page in Enum.GetValues<AppPage>())
            {
                Control first = pages.Create(page);
                Control second = pages.Create(page);
                Assert.NotSame(first, second);
                Assert.NotNull(first.DataContext);
                Assert.Same(first.DataContext, second.DataContext);
            }

            Assert.IsType<TopicPageViewModel>(Assert.IsType<TopicPageView>(pages.CreateTopic()).DataContext);
            Assert.IsType<TaskEditorPageViewModel>(
                Assert.IsType<TaskEditorPageView>(await pages.CreateTaskEditorAsync(new TaskEditorRequest(shell.TopicId, null, EditorOrigin.Topic))).DataContext);
            Assert.IsType<FollowUpEditorPageViewModel>(
                Assert.IsType<FollowUpEditorPageView>(await pages.CreateFollowUpEditorAsync(new FollowUpEditorRequest(shell.TopicId, null))).DataContext);

            Assert.Null(await pages.CreateTaskEditorAsync(new TaskEditorRequest(shell.TopicId, Guid.NewGuid(), EditorOrigin.Topic)));
        },
        TestContext.Current.CancellationToken);
}
