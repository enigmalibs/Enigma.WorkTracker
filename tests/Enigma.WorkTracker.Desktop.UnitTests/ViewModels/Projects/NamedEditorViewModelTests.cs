using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Projects;

/// <summary>The forms of the project and topic dialogs.</summary>
public sealed class NamedEditorViewModelTests
{
    [Fact]
    public void ANewForm_ShowsNoError_AndCannotBeSaved()
    {
        ProjectEditorViewModel form = new();
        form.Load(null);

        Assert.False(form.HasErrors);
        Assert.False(form.IsValid);
    }

    [Theory]
    [InlineData("ERP", true)]
    [InlineData("  ", false)]
    [InlineData("", false)]
    public void TheName_IsRequired(string name, bool expected)
    {
        ProjectEditorViewModel form = new() { Name = "before" };

        form.Name = name;

        Assert.Equal(expected, form.IsValid);
    }

    [Fact]
    public void TheLimits_AreTheServicesOwn()
    {
        ProjectEditorViewModel form = new() { Name = new string('n', 100), Description = new string('d', 20_000) };
        Assert.True(form.IsValid);

        form.Name += "n";
        Assert.False(form.IsValid);

        form.Name = "ok";
        form.Description += "d";
        Assert.False(form.IsValid);
    }

    [Fact]
    public void AChange_TellsTheDialogToCheckAgain()
    {
        ProjectEditorViewModel form = new();
        List<string?> changed = [];
        form.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        form.Name = "ERP";
        form.Error = "refused";

        Assert.Contains(nameof(form.IsValid), changed);
        Assert.Contains(nameof(form.HasError), changed);
        Assert.True(form.HasError);
    }

    [Fact]
    public void AProjectsDraft_HasTheFormsValues_AndNoBlankDescription()
    {
        ProjectEditorViewModel form = new();
        form.Load(Entities.Project("ERP") with { Description = "Notes" });
        Assert.Equal(new ProjectDraft { Name = "ERP", Description = "Notes", IsArchived = true }, form.ToDraft(isArchived: true));

        form.Description = "  ";
        Assert.Null(form.ToDraft(isArchived: false).Description);
    }

    [Fact]
    public void ATopicsForm_OffersActiveProjects_AndItsOwnArchivedOne()
    {
        Project active = Entities.Project("Alpha");
        Project archived = Entities.Project("Old", isArchived: true);
        Project otherArchived = Entities.Project("Older", isArchived: true);
        Topic topic = Entities.Topic(archived.Id, "Topic");
        TopicEditorViewModel form = new();

        form.Load([active, archived, otherArchived], topic, archived.Id);

        Assert.Equal(["Alpha", "Old (archived)"], form.Projects.Select(option => option.Label));
        Assert.Equal(archived.Id, form.SelectedProject?.Value);
        Assert.True(form.IsValid);
        Assert.Equal(new TopicDraft { ProjectId = archived.Id, Name = "Topic" }, form.ToDraft(isArchived: false));
    }

    [Fact]
    public void ATopic_NeedsAProject()
    {
        TopicEditorViewModel form = new() { Name = "Topic" };
        form.Load([], null, Guid.NewGuid());

        Assert.False(form.IsValid);
    }
}
