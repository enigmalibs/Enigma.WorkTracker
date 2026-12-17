using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The form of the topic dialog; another project in <see cref="SelectedProject"/> moves the topic.</summary>
public sealed class TopicEditorViewModel : NamedEditorViewModel
{
    public IReadOnlyList<EditorOption<Guid>> Projects { get; private set => SetProperty(ref field, value); } = [];

    public EditorOption<Guid>? SelectedProject
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    public override bool IsValid => base.IsValid && SelectedProject is not null;

    /// <summary>
    /// Offers <paramref name="projects"/> (in their order) and selects <paramref name="projectId"/>, then copies
    /// <paramref name="existing"/> when a topic is edited. An archived project is offered only when it is the
    /// topic's project.
    /// </summary>
    public void Load(IReadOnlyList<Project> projects, Topic? existing, Guid projectId)
    {
        Projects =
        [
            .. projects
                .Where(project => !project.IsArchived || project.Id == projectId)
                .Select(project => new EditorOption<Guid>(project.Id, project.IsArchived ? $"{project.Name} (archived)" : project.Name)),
        ];
        SelectedProject = Projects.FirstOrDefault(option => option.Value == projectId);
        if (existing is not null)
        {
            LoadValues(existing.Name, existing.Description);
        }
    }

    /// <summary>The form's values; the service trims and validates them. Only valid forms are saved.</summary>
    public TopicDraft ToDraft(bool isArchived) => new()
    {
        ProjectId = SelectedProject?.Value ?? Guid.Empty,
        Name = Name,
        Description = DescriptionOrNull(),
        IsArchived = isArchived,
    };
}
