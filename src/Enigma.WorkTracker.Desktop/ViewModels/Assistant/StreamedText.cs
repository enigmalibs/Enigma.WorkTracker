using System;
using System.Text;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// The text of an answer while it arrives. The message shows the first words at once and then what came in a few times
/// per second: showing every word copies and lays out the whole answer each time.
/// </summary>
public sealed class StreamedText : IDisposable
{
    /// <summary>The time between two updates of the message.</summary>
    internal static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(200);

    private readonly ChatMessageViewModel _message;
    private readonly StringBuilder _written = new();
    private readonly UiTimer _update;
    private bool _isUpdateDue;

    public StreamedText(ChatMessageViewModel message, UiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(timers);
        _message = message;
        _update = timers.Create(Publish);
    }

    public void Append(string text)
    {
        _written.Append(text);
        if (!_message.HasText)
        {
            Publish();
        }
        else if (!_isUpdateDue)
        {
            _isUpdateDue = true;
            _update.StartOnce(Interval);
        }
    }

    /// <summary>Shows <paramref name="text"/> at once, in place of what arrived.</summary>
    public void Replace(string text)
    {
        _written.Clear().Append(text);
        Publish();
    }

    /// <summary>Shows what is still held back; nothing follows.</summary>
    public void Dispose()
    {
        _update.Dispose();
        Publish();
    }

    private void Publish()
    {
        _isUpdateDue = false;
        _message.Text = _written.ToString();
    }
}
