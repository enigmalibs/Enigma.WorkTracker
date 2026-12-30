using System;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class TopicOptionsTests
{
    private readonly Project _active = Entities.Project("Alpha");
    private readonly Project _archived = Entities.Project("Old", isArchived: true);
    private readonly Topic _open;
    private readonly Topic _closed;
    private readonly Topic _ofArchived;
    private readonly WorkspaceOverview _overview;

    public TopicOptionsTests()
    {
        _open = Entities.Topic(_active.Id, "Open");
        _closed = Entities.Topic(_active.Id, "Closed", isArchived: true);
        _ofArchived = Entities.Topic(_archived.Id, "Topic");
        _overview = new WorkspaceOverview(
        [
            new ProjectOverview(_active, [new TopicOverview(_open, 0, 0, 0), new TopicOverview(_closed, 0, 0, 0)]),
            new ProjectOverview(_archived, [new TopicOverview(_ofArchived, 0, 0, 0)]),
        ]);
    }

    private string[] LabelsFor(Guid current) => [.. TopicOptions.Build(_overview, current).Select(option => option.ToString())];

    [Fact]
    public void ActiveTopicsOnly() => Assert.Equal(["Alpha › Open"], LabelsFor(_open.Id));

    [Fact]
    public void TheCurrentTopic_IsOffered_EvenArchived()
    {
        Assert.Equal(["Alpha › Open", "Alpha › Closed (archived)"], LabelsFor(_closed.Id));
        Assert.Equal(["Alpha › Open", "Old › Topic (archived)"], LabelsFor(_ofArchived.Id));
    }
}
