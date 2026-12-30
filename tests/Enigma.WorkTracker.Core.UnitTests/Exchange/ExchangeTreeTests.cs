using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

public sealed class ExchangeTreeTests
{
    private readonly WorkspaceData _sample = SampleWorkspace.Create();

    // The sample: ERP → Migration (1 task, 2 follow-ups), Training (1 task, 1 follow-up); Legacy → Archive (1 task).
    private ExchangeProjectNode Erp(ExchangeTree tree) => tree.Roots[0];

    private ExchangeTopicNode Migration(ExchangeTree tree) => Topic(tree, 0);

    private ExchangeTopicNode Training(ExchangeTree tree) => Topic(tree, 1);

    private ExchangeTopicNode Topic(ExchangeTree tree, int index) => Assert.IsType<ExchangeTopicNode>(Erp(tree).Children[index]);

    [Fact]
    public void Build_HasTheShape_ProjectTopicGroupItem()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        Assert.Equal(["ERP", "Legacy"], tree.Roots.Select(n => n.Project.Name));
        Assert.Equal(["Migration", "Training"], Erp(tree).Children.Cast<ExchangeTopicNode>().Select(n => n.Topic.Name));
        Assert.Collection(Migration(tree).Children, n => Assert.IsType<ExchangeTaskGroupNode>(n), n => Assert.IsType<ExchangeFollowUpGroupNode>(n));
        Assert.Equal(["Write the report"], Migration(tree).Children[0].Children.Cast<ExchangeTaskNode>().Select(n => n.TaskItem.Title));
        Assert.Equal(["Call", "Mail"], Migration(tree).Children[1].Children.Cast<ExchangeFollowUpNode>().Select(n => n.FollowUp.Title));
        Assert.Same(Migration(tree), Migration(tree).Children[0].Parent);
        Assert.Null(Erp(tree).Parent);
    }

    [Fact]
    public void Build_LeavesOutAnEmptyGroup()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        ExchangeNode archive = Assert.Single(tree.Roots[1].Children);
        Assert.IsType<ExchangeTaskGroupNode>(Assert.Single(archive.Children));
    }

    [Fact]
    public void Build_ListsArchivedProjectsAndTopics()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        Assert.True(tree.Roots[1].Project.IsArchived);
        Assert.True(Training(tree).Topic.IsArchived);
    }

    [Fact]
    public void Build_OrdersTasks_OpenFirst_ThenByTitle_AndFollowUps_NewestFirst()
    {
        Guid migration = _sample.Topics[0].Id;
        TaskItem alpha = _sample.Tasks[0] with { Id = Guid.NewGuid(), Title = "Alpha", Status = TaskItemStatus.Cancelled };
        TaskItem beta = _sample.Tasks[0] with { Id = Guid.NewGuid(), Title = "beta", Status = TaskItemStatus.Todo };
        TaskItem gamma = _sample.Tasks[0] with { Id = Guid.NewGuid(), Title = "Gamma", Status = TaskItemStatus.Waiting };
        FollowUp sameDayLater = _sample.FollowUps[1] with { Id = Guid.NewGuid(), Title = "Same day, created later", CreatedAt = _sample.FollowUps[1].CreatedAt.AddHours(1) };
        WorkspaceData data = _sample with
        {
            Tasks = [.. _sample.Tasks, gamma, alpha, beta],
            FollowUps = [.. _sample.FollowUps, sameDayLater],
        };

        ExchangeTree tree = ExchangeTree.Build(data);

        ExchangeTopicNode topic = Erp(tree).Children.Cast<ExchangeTopicNode>().Single(n => n.Topic.Id == migration);
        Assert.Equal(["beta", "Gamma", "Alpha", "Write the report"], topic.Children[0].Children.Cast<ExchangeTaskNode>().Select(n => n.TaskItem.Title));
        Assert.Equal(["Call", "Same day, created later", "Mail"], topic.Children[1].Children.Cast<ExchangeFollowUpNode>().Select(n => n.FollowUp.Title));
    }

    [Fact]
    public void Build_LeavesOutItemsWhoseParentIsMissing()
    {
        WorkspaceData data = _sample with
        {
            Topics = [.. _sample.Topics, _sample.Topics[0] with { Id = Guid.NewGuid(), ProjectId = Guid.NewGuid(), Name = "Orphan" }],
            Tasks = [.. _sample.Tasks, _sample.Tasks[0] with { Id = Guid.NewGuid(), TopicId = Guid.NewGuid() }],
        };

        ExchangeTree tree = ExchangeTree.Build(data);

        Assert.Equal(_sample.Count, tree.CountSelected().Total);
    }

    [Fact]
    public void Build_MarksTheExistingIds()
    {
        HashSet<Guid> existing = [_sample.Projects[0].Id, _sample.Tasks[0].Id];

        ExchangeTree tree = ExchangeTree.Build(_sample, existing);

        Assert.True(Erp(tree).Exists);
        Assert.False(tree.Roots[1].Exists);
        Assert.False(Migration(tree).Exists);
        Assert.False(Migration(tree).Children[0].Exists);
        Assert.True(Migration(tree).Children[0].Children[0].Exists);
    }

    [Fact]
    public void AtFirst_EverythingIsChecked_AndSelected()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        Assert.All(AllNodes(tree), n => Assert.True(n.CheckState));
        AssertSelected(_sample, tree);
    }

    [Fact]
    public void UncheckingAProject_UnchecksEverythingUnderIt()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        Erp(tree).SetChecked(false);

        Assert.All(Descendants(Erp(tree)).Prepend(Erp(tree)), n => Assert.False(n.CheckState));
        WorkspaceData selected = tree.Selected();
        Assert.Equal([_sample.Projects[1]], selected.Projects);
        Assert.Equal([_sample.Topics[2]], selected.Topics);
        Assert.Equal([_sample.Tasks[2]], selected.Tasks);
        Assert.Empty(selected.FollowUps);
    }

    [Fact]
    public void UncheckingOneTask_ShowsADashAbove_AndKeepsTheParentsSelected()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        ExchangeNode tasks = Migration(tree).Children[0];

        tasks.Children[0].SetChecked(false);

        Assert.False(tasks.Children[0].CheckState);
        Assert.False(tasks.CheckState);
        Assert.Null(Migration(tree).CheckState);
        Assert.Null(Erp(tree).CheckState);
        Assert.True(Migration(tree).Children[1].CheckState);
        WorkspaceData selected = tree.Selected();
        Assert.Contains(_sample.Topics[0], selected.Topics);
        Assert.Contains(_sample.Projects[0], selected.Projects);
        Assert.DoesNotContain(_sample.Tasks[0], selected.Tasks);
    }

    [Fact]
    public void UncheckingEveryItemOfATopic_KeepsTheTopic_WithoutItsItems()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        ExchangeNode topic = Migration(tree);

        foreach (ExchangeNode item in topic.Children.SelectMany(g => g.Children).ToList())
        {
            item.SetChecked(false);
        }

        Assert.All(topic.Children, g => Assert.False(g.CheckState));
        Assert.Null(topic.CheckState);
        WorkspaceData selected = tree.Selected();
        Assert.Contains(_sample.Topics[0], selected.Topics);
        Assert.DoesNotContain(selected.Tasks, t => t.TopicId == _sample.Topics[0].Id);
        Assert.DoesNotContain(selected.FollowUps, f => f.TopicId == _sample.Topics[0].Id);
    }

    [Fact]
    public void UncheckingAGroup_UnchecksItsChildren_AndLeavesTheOtherGroup()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        ExchangeNode tasks = Migration(tree).Children[0];
        ExchangeNode timeline = Migration(tree).Children[1];

        timeline.SetChecked(false);

        Assert.All(timeline.Children.Prepend(timeline), n => Assert.False(n.CheckState));
        Assert.All(tasks.Children.Prepend(tasks), n => Assert.True(n.CheckState));
        Assert.Null(Migration(tree).CheckState);
    }

    [Fact]
    public void CheckingATask_UnderAnUncheckedProject_SelectsItsTopicAndProject_Only()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        Erp(tree).SetChecked(false);

        Migration(tree).Children[0].Children[0].SetChecked(true);

        WorkspaceData selected = tree.Selected();
        Assert.Equal([_sample.Projects[0], _sample.Projects[1]], selected.Projects);
        Assert.Equal([_sample.Topics[0], _sample.Topics[2]], selected.Topics);
        Assert.Equal([_sample.Tasks[0].Id, _sample.Tasks[2].Id], selected.Tasks.Select(t => t.Id));
        Assert.Empty(selected.FollowUps);
        Assert.Null(Erp(tree).CheckState);
        Assert.Null(Migration(tree).CheckState);
        Assert.True(Migration(tree).Children[0].CheckState);
        Assert.False(Migration(tree).Children[1].CheckState);
        Assert.False(Training(tree).CheckState);
    }

    [Fact]
    public void CheckingAnUncheckedProject_ChecksEverythingUnderIt()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        Erp(tree).SetChecked(false);

        Erp(tree).SetChecked(true);

        Assert.All(Descendants(Erp(tree)).Prepend(Erp(tree)), n => Assert.True(n.CheckState));
        AssertSelected(_sample, tree);
    }

    [Fact]
    public void SetAll_SelectsNothing_OrEverything()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);

        tree.SetAll(false);
        Assert.Equal(0, tree.Selected().Count);
        Assert.All(AllNodes(tree), n => Assert.False(n.CheckState));

        tree.SetAll(true);
        AssertSelected(_sample, tree);
    }

    [Fact]
    public void Counts_FollowTheSelection_AndTheExistingIds()
    {
        HashSet<Guid> existing = [_sample.Projects[0].Id, _sample.Topics[0].Id, _sample.Tasks[0].Id, _sample.FollowUps[0].Id, _sample.FollowUps[2].Id];
        ExchangeTree tree = ExchangeTree.Build(_sample, existing);
        ExchangeTree plain = ExchangeTree.Build(_sample);

        Assert.Equal(new ExchangeCounts(2, 3, 3, 3), tree.CountSelected());
        Assert.Equal(new ExchangeCounts(1, 1, 1, 2), tree.CountSelectedExisting());
        Assert.Equal(default, plain.CountSelectedExisting());

        Training(tree).SetChecked(false);
        tree.Roots[1].SetChecked(false);

        Assert.Equal(new ExchangeCounts(1, 1, 1, 2), tree.CountSelected());
        Assert.Equal(new ExchangeCounts(1, 1, 1, 1), tree.CountSelectedExisting());
    }

    [Fact]
    public void Selected_IsAlwaysClosed()
    {
        ExchangeTree tree = ExchangeTree.Build(_sample);
        List<ExchangeNode> nodes = [.. AllNodes(tree)];
        Random random = new(1234);

        for (int i = 0; i < 200; i++)
        {
            nodes[random.Next(nodes.Count)].SetChecked(random.Next(2) == 0);

            Assert.Empty(ExchangeValidator.Validate(tree.Selected()));
        }
    }

    private static void AssertSelected(WorkspaceData expected, ExchangeTree tree)
    {
        WorkspaceData selected = tree.Selected();
        Assert.Equal(expected.Projects.Select(p => p.Id).Order(), selected.Projects.Select(p => p.Id).Order());
        Assert.Equal(expected.Topics.Select(t => t.Id).Order(), selected.Topics.Select(t => t.Id).Order());
        Assert.Equal(expected.Tasks.Select(t => t.Id).Order(), selected.Tasks.Select(t => t.Id).Order());
        Assert.Equal(expected.FollowUps.Select(f => f.Id).Order(), selected.FollowUps.Select(f => f.Id).Order());
    }

    private static IEnumerable<ExchangeNode> AllNodes(ExchangeTree tree) => tree.Roots.SelectMany(r => Descendants(r).Prepend(r));

    private static IEnumerable<ExchangeNode> Descendants(ExchangeNode node) => node.Children.SelectMany(c => Descendants(c).Prepend(c));
}
