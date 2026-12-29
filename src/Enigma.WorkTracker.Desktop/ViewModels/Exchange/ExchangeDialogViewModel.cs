using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Exchange;

/// <summary>The export or import dialog: the checkbox tree, a summary of the selection, and the last refusal.</summary>
public sealed class ExchangeDialogViewModel : ObservableObject, IDialogForm
{
    public ExchangeDialogViewModel(ExchangeTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        Tree = tree;
        Roots = [.. tree.Roots.Select(root => new ExchangeNodeViewModel(root, null, OnSelectionChanged))];
        SelectAllCommand = new RelayCommand(() => SetAll(true));
        SelectNoneCommand = new RelayCommand(() => SetAll(false));
    }

    public ExchangeTree Tree { get; }

    public IReadOnlyList<ExchangeNodeViewModel> Roots { get; }

    /// <summary>"Selected: 1 project, 2 topics and 9 tasks — 3 already exist and will be updated".</summary>
    public string Summary
    {
        get
        {
            string summary = $"Selected: {ExchangeText.Describe(Tree.CountSelected())}";
            int existing = Tree.CountSelectedExisting().Total;
            return existing switch
            {
                0 => summary,
                1 => summary + " — 1 already exists and will be updated",
                _ => summary + $" — {existing} already exist and will be updated",
            };
        }
    }

    /// <summary>At least one item is selected.</summary>
    public bool HasSelection => Tree.CountSelected().Total > 0;

    bool IDialogForm.CanSubmit => HasSelection;

    /// <summary>Why the last attempt was refused; shown above the tree when the dialog opens again.</summary>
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

    public RelayCommand SelectAllCommand { get; }

    public RelayCommand SelectNoneCommand { get; }

    private void SetAll(bool isChecked)
    {
        Tree.SetAll(isChecked);
        foreach (ExchangeNodeViewModel root in Roots)
        {
            root.Refresh();
        }

        OnSelectionChanged();
    }

    private void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasSelection));
    }
}
