using System;
using System.Threading.Tasks;
using System.Threading;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// The one way ViewModels talk to the user: notifications in the window's InfoBar, confirmations in its
/// dialog and a busy card in its overlay. The InfoBar calls return at once; the bar stays up on its own.
/// </summary>
public interface IUserFeedback
{
    void Info(string message);

    /// <summary>A success notice that closes after 4 seconds.</summary>
    void Success(string message);

    /// <summary>A warning that closes after 8 seconds.</summary>
    void Warning(string message);

    /// <summary>An error that stays until dismissed.</summary>
    void Error(string message);

    /// <summary>
    /// The same for a failure: <paramref name="headline"/> says what did not work, without a final period, and the
    /// reason follows when the application wrote it. The exception is logged.
    /// </summary>
    /// <param name="advice">A last sentence: what the user can do about it.</param>
    void Error(string headline, Exception exception, string? advice = null);

    /// <summary>
    /// Asks for a confirmation; <see langword="true"/> only when the confirm button was pressed. The dialog opens with
    /// the focus on Cancel. Once open, it waits for the user: a cancellation only keeps it from opening.
    /// </summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText, CancellationToken cancellationToken = default);

    /// <summary>Runs <paramref name="work"/> behind a card showing <paramref name="message"/> over the whole window.</summary>
    Task<T> RunBusyAsync<T>(string message, Func<Task<T>> work, CancellationToken cancellationToken = default);
}
