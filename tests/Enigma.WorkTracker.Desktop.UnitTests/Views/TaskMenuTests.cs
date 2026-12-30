using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

[Collection<HeadlessCollection>]
public sealed class TaskMenuTests(HeadlessSession session)
{
    [Fact]
    public Task TheMenu_OffersEveryStatus_UnderItsLabel_ButTheTasksOwn() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.OpenTopic(shell.TopicId);
            TopicPageView page = await shell.FindAsync<TopicPageView>(view => Card(view) is not null);
            WorkCard? card = Card(page);
            Assert.NotNull(card?.ContextMenu);

            card.ContextMenu.Open(card);

            List<MenuItem> statuses = [.. card.ContextMenu.Items.OfType<MenuItem>().Where(item => item.Classes.Contains("status"))];
            Assert.Equal(Enum.GetValues<TaskItemStatus>().Select(DisplayText.Label), statuses.Select(item => item.Header as string));
            Assert.Equal(Enum.GetValues<TaskItemStatus>(), statuses.Select(item => item.CommandParameter).OfType<TaskItemStatus>());
            MenuItem own = Assert.Single(statuses, item => !item.IsEffectivelyEnabled);
            Assert.Equal(TaskItemStatus.Blocked, own.CommandParameter);
            card.ContextMenu.Close();
        },
        TestContext.Current.CancellationToken);

    private static WorkCard? Card(TopicPageView page)
        => page.GetVisualDescendants().OfType<WorkCard>().FirstOrDefault(card => card.DataContext is TaskRowViewModel { Title: "Blocked" });
}
