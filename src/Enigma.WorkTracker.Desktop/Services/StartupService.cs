using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Views;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Opens the storage behind a loading overlay once the main window is shown.</summary>
public sealed class StartupService
{
    private readonly IWorkTrackerStore _store;
    private readonly IOverlayService _overlay;
    private readonly IUserFeedback _feedback;
    private readonly IAppSettingsStore _settings;

    public StartupService(IWorkTrackerStore store, IOverlayService overlay, IUserFeedback feedback, IAppSettingsStore settings)
    {
        _store = store;
        _overlay = overlay;
        _feedback = feedback;
        _settings = settings;
    }

    /// <summary>
    /// Initialises the storage; <see langword="false"/> when the storage is unavailable (the error has been shown).
    /// Settings that could not be read are told last, so that nothing covers the message.
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken cancellationToken = default)
    {
        bool isOpen = await OpenStorageAsync(cancellationToken);
        if (_settings.LoadFailure is { } failure)
        {
            _feedback.Error($"{failure.Message} The default settings are in use, the default storage included. Restart the application to use yours again.");
        }

        return isOpen;
    }

    private async Task<bool> OpenStorageAsync(CancellationToken cancellationToken)
    {
        await _overlay.ShowAsync(new LoadingCard());
        try
        {
            await _store.InitializeAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"Storage unavailable: {exception.Message.TrimEnd('.')}. Check the Storage section of the settings.", exception);
            return false;
        }
        finally
        {
            await _overlay.HideAsync();
        }
    }
}
