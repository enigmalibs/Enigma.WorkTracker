using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>
/// The fields a project and a topic share: a name and a markdown description, validated as they are typed,
/// plus the error the service gave when it refused the last save.
/// </summary>
public abstract class NamedEditorViewModel : ObservableValidator, IDialogForm
{
    [Required(ErrorMessage = "The name is required.")]
    [MaxLength(DomainLimits.NameMaxLength, ErrorMessage = "The name must be at most {1:N0} characters.")]
    public string Name
    {
        get;
        set
        {
            if (SetProperty(ref field, value, true))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    } = string.Empty;

    [MaxLength(DomainLimits.DescriptionMaxLength, ErrorMessage = "The description must be at most {1:N0} characters.")]
    public string Description
    {
        get;
        set
        {
            if (SetProperty(ref field, value, true))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    } = string.Empty;

    /// <summary>Why the service refused the last save; shown above the fields when the dialog opens again.</summary>
    public string? Error
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    /// <summary>No validation error and a non-blank name.</summary>
    public virtual bool IsValid => !HasErrors && !string.IsNullOrWhiteSpace(Name);

    bool IDialogForm.CanSubmit => IsValid;

    /// <summary>Copies the stored values; an empty name is left unset so that a new form opens without an error.</summary>
    protected void LoadValues(string name, string? description)
    {
        if (name.Length > 0)
        {
            Name = name;
        }

        Description = description ?? string.Empty;
    }

    protected string? DescriptionOrNull() => string.IsNullOrWhiteSpace(Description) ? null : Description;
}
