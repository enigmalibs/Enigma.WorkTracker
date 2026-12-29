using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Views;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IUserFeedback"/> over the window's InfoBar, ContentDialog and Overlay hosts.</summary>
public sealed class UserFeedback : IUserFeedback
{
    private static readonly TimeSpan SuccessDuration = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan WarningDuration = TimeSpan.FromSeconds(8);

    private readonly IInfoBarService _infoBar;
    private readonly IContentDialogService _dialogs;
    private readonly IOverlayService _overlay;
    private readonly ILogger<UserFeedback> _logger;

    public UserFeedback(IInfoBarService infoBar, IContentDialogService dialogs, IOverlayService overlay, ILogger<UserFeedback> logger)
    {
        _infoBar = infoBar;
        _dialogs = dialogs;
        _overlay = overlay;
        _logger = logger;
    }

    public void Info(string message) => Show(null, message, InfoBarSeverity.Info, null);

    public void Success(string message) => Show(null, message, InfoBarSeverity.Success, SuccessDuration);

    public void Warning(string message) => Show("Warning", message, InfoBarSeverity.Warning, WarningDuration);

    public void Error(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            _logger.LogWarning("Error shown to the user: {Message}", message);
        }
        else
        {
            _logger.LogError(exception, "Error shown to the user: {Message}", message);
        }

        Show("Error", message, InfoBarSeverity.Error, null);
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        DialogResult result = await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = title;
            dialog.Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            dialog.PrimaryButtonText = confirmText;
            dialog.CloseButtonText = "Cancel";
            dialog.DefaultButton = DefaultButton.Primary;
        });
        return result == DialogResult.Primary;
    }

    public async Task<T> RunBusyAsync<T>(string message, Func<Task<T>> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        await _overlay.ShowAsync(new LoadingCard { Message = message });
        try
        {
            return await work();
        }
        finally
        {
            await _overlay.HideAsync();
        }
    }

    private void Show(string? title, string message, InfoBarSeverity severity, TimeSpan? duration)
    {
        // Callers may be on a worker thread (the assistant changes data from its own threads).
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Show(title, message, severity, duration));
            return;
        }

        void Configure(InfoBar bar)
        {
            bar.Title = title;
            bar.Message = message;
            bar.Severity = severity;
        }

        // Started, never awaited: the task completes only when the bar closes.
        Task shown = duration is { } period ? _infoBar.ShowAsync(period, Configure) : _infoBar.ShowAsync(Configure);
        shown.Observe(exception => _logger.LogError(exception, "A message could not be shown to the user."));
    }
}
