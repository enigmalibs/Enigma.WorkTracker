using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Exchange;

/// <summary>The Import and Export buttons of the Projects page.</summary>
public sealed class WorkspaceExchangeViewModel : ObservableObject
{
    private readonly IWorkspaceExchanger _exchanger;

    public WorkspaceExchangeViewModel(IWorkspaceExchanger exchanger)
    {
        ArgumentNullException.ThrowIfNull(exchanger);
        _exchanger = exchanger;
        ImportCommand = new AsyncRelayCommand(OnImportAsync);
        ExportCommand = new AsyncRelayCommand(exchanger.ExportAsync, () => CanExport);
    }

    /// <summary>Raised when an import may have changed the store.</summary>
    public event EventHandler? Imported;

    /// <summary>Whether there is something to export; the page says so after each load.</summary>
    public bool CanExport
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                ExportCommand.NotifyCanExecuteChanged();
            }
        }
    } = true;

    /// <summary>Imports projects, topics, tasks and follow-ups from a file; always enabled.</summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>Exports projects, topics, tasks and follow-ups to a file; disabled when there is no project.</summary>
    public AsyncRelayCommand ExportCommand { get; }

    private async Task OnImportAsync()
    {
        if (await _exchanger.ImportAsync())
        {
            Imported?.Invoke(this, EventArgs.Empty);
        }
    }
}
