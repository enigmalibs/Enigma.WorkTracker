using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The form of the project dialog.</summary>
public sealed class ProjectEditorViewModel : NamedEditorViewModel
{
    /// <summary>Copies <paramref name="existing"/>, or leaves the form empty for a new project.</summary>
    public void Load(Project? existing)
    {
        if (existing is not null)
        {
            LoadValues(existing.Name, existing.Description);
        }
    }

    /// <summary>The form's values; the service trims and validates them.</summary>
    public ProjectDraft ToDraft(bool isArchived) => new()
    {
        Name = Name,
        Description = DescriptionOrNull(),
        IsArchived = isArchived,
    };
}
