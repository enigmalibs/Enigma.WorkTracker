using System;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// The one way ViewModels talk to the user: notifications in the window's InfoBar and confirmations in
/// its dialog. The InfoBar calls return at once; the bar stays up on its own.
/// </summary>
public interface IUserFeedback
{
    void Info(string message);

    /// <summary>A success notice that closes after 4 seconds.</summary>
    void Success(string message);

    /// <summary>A warning that closes after 8 seconds.</summary>
    void Warning(string message);

    /// <summary>An error that stays until dismissed; <paramref name="exception"/> is logged.</summary>
    void Error(string message, Exception? exception = null);

    /// <summary>Asks for a confirmation; <see langword="true"/> only when the confirm button was pressed.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText);
}
