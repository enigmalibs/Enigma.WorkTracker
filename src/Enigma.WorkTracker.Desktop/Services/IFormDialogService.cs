using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Shows a form in the window's dialog until it is accepted or dismissed.</summary>
public interface IFormDialogService
{
    /// <summary>
    /// Shows <paramref name="form"/> in <paramref name="view"/> and calls <paramref name="submit"/> on the primary
    /// button. The form comes back, its values kept, when that returns false, or throws a
    /// <see cref="DomainValidationException"/>, whose errors it then shows; any other exception goes to the caller.
    /// Returns whether the form was accepted.
    /// </summary>
    Task<bool> ShowAsync(IDialogForm form, Control view, string title, string submitText, Func<Task<bool>> submit);
}
