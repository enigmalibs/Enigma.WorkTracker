using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class AssistantAppContextTests : IDisposable
{
    private readonly TestWorkspace _data = new();

    public void Dispose() => _data.Dispose();

    [Fact]
    public async Task TheTopicIsNamed_OnlyWhileItsPageIsShown()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        Guid project = (await _data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, ct)).Id;
        Guid topic = (await _data.Topics.CreateAsync(new TopicDraft { ProjectId = project, Name = "Invoices" }, ct)).Id;
        CurrentTopic current = new(_data.Workspace);
        AssistantAppContext context = new(current);
        Assert.Null(context.Describe());

        current.IsShown = true;
        Assert.True(current.Open(topic));
        Assert.Null(context.Describe());

        await current.FindAsync(ct);
        Assert.Equal($"Open in the app: project \"ERP\" (id {project:D}) › topic \"Invoices\" (id {topic:D})", context.Describe());

        current.IsShown = false;
        Assert.Null(context.Describe());

        current.IsShown = true;
        await _data.Topics.DeleteAsync(topic, ct);
        Assert.Null(await current.FindAsync(ct));
        Assert.Null(context.Describe());
    }
}
