using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Shows messages in the window's InfoBar, from any thread and without waiting for them to close.</summary>
public sealed class MessageBar
{
    private readonly IInfoBarService _infoBar;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<MessageBar> _logger;

    public MessageBar(IInfoBarService infoBar, IUiDispatcher dispatcher, ILogger<MessageBar> logger)
    {
        _infoBar = infoBar;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <summary>Shows a message; it stays until the user closes it when <paramref name="duration"/> is <see langword="null"/>.</summary>
    public void Show(string? title, string message, InfoBarSeverity severity, TimeSpan? duration)
    {
        // Callers may be on a worker thread (the assistant changes data from its own threads).
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.Post(() => Show(title, message, severity, duration));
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
