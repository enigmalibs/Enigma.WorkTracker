using System;
using System.Threading.Tasks;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Views;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IUserFeedback"/> over the window's message bar, ContentDialog and Overlay hosts.</summary>
public sealed class UserFeedback : IUserFeedback
{
    private static readonly TimeSpan SuccessDuration = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan WarningDuration = TimeSpan.FromSeconds(8);

    private readonly MessageBar _messages;
    private readonly IContentDialogService _dialogs;
    private readonly IOverlayService _overlay;
    private readonly ILogger<UserFeedback> _logger;

    public UserFeedback(MessageBar messages, IContentDialogService dialogs, IOverlayService overlay, ILogger<UserFeedback> logger)
    {
        _messages = messages;
        _dialogs = dialogs;
        _overlay = overlay;
        _logger = logger;
    }

    public void Info(string message) => _messages.Show(null, message, InfoBarSeverity.Info, null);

    public void Success(string message) => _messages.Show(null, message, InfoBarSeverity.Success, SuccessDuration);

    public void Warning(string message) => _messages.Show("Warning", message, InfoBarSeverity.Warning, WarningDuration);

    public void Error(string message)
    {
        _logger.LogWarning("Error shown to the user: {Message}", message);
        ShowError(message);
    }

    public void Error(string headline, Exception exception, string? advice = null)
    {
        string message = FailureText.Describe(headline, exception, advice);
        _logger.LogError(exception, "Error shown to the user: {Message}", message);
        ShowError(message);
    }

    private void ShowError(string message) => _messages.Show("Error", message, InfoBarSeverity.Error, null);

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DialogResult result = await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = title;
            dialog.Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            dialog.PrimaryButtonText = confirmText;
            dialog.CloseButtonText = "Cancel";

            // The default button has the focus when the dialog opens. Most confirmations cannot be undone, and an
            // Enter still held down from the menu that asked must not answer them.
            dialog.DefaultButton = DefaultButton.Close;
        });
        return result == DialogResult.Primary;
    }

    public async Task<T> RunBusyAsync<T>(string message, Func<Task<T>> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        cancellationToken.ThrowIfCancellationRequested();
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
}
