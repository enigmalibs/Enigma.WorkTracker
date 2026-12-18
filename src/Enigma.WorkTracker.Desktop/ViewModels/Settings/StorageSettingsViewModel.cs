using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>One entry of the provider list, with the connection-string example shown as a watermark.</summary>
public sealed record StorageProviderOption(StorageProviderKind Kind, string Label, string Watermark)
{
    public override string ToString() => Label;
}

/// <summary>
/// The Storage section of the Settings page: choose, test and apply a storage for the next start. The saved
/// connection string never travels back to the view: the box holds only what the user types.
/// </summary>
public sealed class StorageSettingsViewModel : ObservableObject
{
    private const string EnterConnectionString = "Enter a connection string.";

    private readonly StorageSwitchService _storage;
    private readonly IFolderDialogService _folders;
    private readonly IFileDialogService _files;
    private readonly IUserFeedback _feedback;

    public StorageSettingsViewModel(StorageSwitchService storage, IFolderDialogService folders, IFileDialogService files, IUserFeedback feedback)
    {
        _storage = storage;
        _folders = folders;
        _files = files;
        _feedback = feedback;

        BrowseJsonDirectoryCommand = new AsyncRelayCommand(OnBrowseJsonDirectoryAsync);
        BrowseSqliteFileCommand = new AsyncRelayCommand(OnBrowseSqliteFileAsync);
        TestCommand = new AsyncRelayCommand(OnTestAsync, CanRun);
        ApplyCommand = new AsyncRelayCommand(OnApplyAsync, CanRun);

        StorageSettings saved = storage.Current;
        SelectedProvider = Providers.FirstOrDefault(option => option.Kind == saved.Provider) ?? Providers[0];
        JsonDirectory = saved.JsonDirectory ?? string.Empty;
        CurrentDescription = $"In use: {storage.DescribeCurrent()}";
    }

    public IReadOnlyList<StorageProviderOption> Providers { get; } =
    [
        new(StorageProviderKind.Json, "JSON files", string.Empty),
        new(StorageProviderKind.Sqlite, "SQLite", WorkTrackerStoreFactory.DefaultSqliteConnectionString),
        new(StorageProviderKind.PostgreSql, "PostgreSQL", "Host=localhost;Database=worktracker;Username=me;Password=…"),
        new(StorageProviderKind.SqlServer, "SQL Server", "Server=localhost;Database=worktracker;Trusted_Connection=True;TrustServerCertificate=True"),
        new(StorageProviderKind.MySql, "MySQL / MariaDB", "Server=localhost;Database=worktracker;User ID=me;Password=…"),
    ];

    public StorageProviderOption SelectedProvider
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsJson));
                OnPropertyChanged(nameof(IsDatabase));
                OnPropertyChanged(nameof(IsSqlite));
                OnPropertyChanged(nameof(ConnectionStringCaption));
            }
        }
    }

    public bool IsJson => SelectedProvider.Kind == StorageProviderKind.Json;

    public bool IsDatabase => !IsJson;

    public bool IsSqlite => SelectedProvider.Kind == StorageProviderKind.Sqlite;

    public string JsonDirectory { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Typed in clear; never pre-filled with the saved value.</summary>
    public string ConnectionString { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>What an empty box means for the selected provider.</summary>
    public string ConnectionStringCaption => SelectedProvider.Kind switch
    {
        _ when IsSavedProvider => "Leave empty to keep the saved connection string.",
        StorageProviderKind.Sqlite => "Leave empty to use worktracker.db in the application's data folder.",
        _ => "The database must exist. WorkTracker creates its tables.",
    };

    public bool ShowsUnencryptedWarning => !_storage.SecretsAreEncrypted;

    public string CurrentDescription { get; }

    public bool CopyData { get; set => SetProperty(ref field, value); } = true;

    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                TestCommand.NotifyCanExecuteChanged();
                ApplyCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public AsyncRelayCommand BrowseJsonDirectoryCommand { get; }

    public AsyncRelayCommand BrowseSqliteFileCommand { get; }

    public AsyncRelayCommand TestCommand { get; }

    public AsyncRelayCommand ApplyCommand { get; }

    // The saved connection string belongs to the saved provider, so only that provider may reuse it.
    private bool IsSavedProvider => SelectedProvider.Kind == _storage.Current.Provider;

    private bool CanRun() => !IsBusy;

    /// <summary>The candidate settings, or <see langword="null"/> when a server engine needs a connection string first.</summary>
    private StorageSettings? BuildCandidate()
    {
        StorageSettings saved = _storage.Current;
        string? connectionString = ConnectionString;
        if (IsDatabase && string.IsNullOrWhiteSpace(connectionString))
        {
            if (IsSavedProvider)
            {
                connectionString = saved.ConnectionString;
            }
            else if (!IsSqlite)
            {
                return null;
            }
        }

        return saved with
        {
            Provider = SelectedProvider.Kind,
            JsonDirectory = JsonDirectory,
            ConnectionString = connectionString,
        };
    }

    private async Task OnBrowseJsonDirectoryAsync()
    {
        IEnumerable<string> folders = await _folders.ShowOpenFolderDialogAsync(title: "Choose the data folder");
        if (folders.FirstOrDefault() is { } folder)
        {
            JsonDirectory = folder;
        }
    }

    private async Task OnBrowseSqliteFileAsync()
    {
        string? path = await _files.ShowSaveFileDialogAsync(
            title: "Choose the SQLite database",
            suggestedFileName: "worktracker",
            defaultExtension: "db",
            showOverwritePrompt: false,
            fileTypeChoices: [new FilePickerFileType("SQLite database") { Patterns = ["*.db"] }]);
        if (path is not null)
        {
            ConnectionString = $"Data Source={path}";
        }
    }

    private async Task OnTestAsync()
    {
        if (BuildCandidate() is not { } candidate)
        {
            _feedback.Warning(EnterConnectionString);
            return;
        }

        IsBusy = true;
        try
        {
            await _storage.TestAsync(candidate);
            _feedback.Success("The storage is reachable.");
        }
        catch (Exception exception)
        {
            _feedback.Error($"The storage test failed: {exception.Message}", exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnApplyAsync()
    {
        if (BuildCandidate() is not { } candidate)
        {
            _feedback.Warning(EnterConnectionString);
            return;
        }

        IsBusy = true;
        try
        {
            await _storage.ApplyAsync(candidate, CopyData);
        }
        catch (Exception exception)
        {
            _feedback.Error($"The storage could not be changed: {exception.Message}", exception);
            return;
        }
        finally
        {
            IsBusy = false;
        }

        ConnectionString = string.Empty;
        OnPropertyChanged(nameof(ConnectionStringCaption));
        if (await _feedback.ConfirmAsync("Storage changed", $"Restart {ProductInformation.DisplayName} to use the new storage.", "Restart now"))
        {
            try
            {
                AppRestart.Restart();
            }
            catch (Exception exception)
            {
                _feedback.Error($"{ProductInformation.DisplayName} could not restart itself: {exception.Message}", exception);
            }
        }
    }
}
