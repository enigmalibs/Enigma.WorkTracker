using System;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>
/// Opens the assistant panel from any page, without the page knowing the panel: the shell, which shows both,
/// answers <see cref="Requested"/>.
/// </summary>
public sealed class AssistantLauncher
{
    /// <summary>Raised with the prompt to suggest.</summary>
    public event EventHandler<string>? Requested;

    /// <summary>
    /// Opens the assistant panel beside the current page, with <paramref name="suggestedPrompt"/> as its input box's
    /// placeholder: Enter sends it, typing replaces it.
    /// </summary>
    public void Open(string suggestedPrompt) => Requested?.Invoke(this, suggestedPrompt);
}
