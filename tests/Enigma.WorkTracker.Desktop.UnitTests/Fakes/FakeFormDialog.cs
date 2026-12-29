using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IFormDialogService"/> whose user presses the primary button <see cref="Presses"/> times at most, then dismisses the form.</summary>
public sealed class FakeFormDialog : IFormDialogService
{
    public int Presses { get; set; } = 1;

    /// <summary>The titles of the dialogs shown.</summary>
    public List<string> Titles { get; } = [];

    /// <summary>The last form shown.</summary>
    public IDialogForm? Form { get; private set; }

    /// <summary>What the user does in a form before pressing the button.</summary>
    public Action<IDialogForm>? Fill { get; set; }

    public async Task<bool> ShowAsync(IDialogForm form, string title, string submitText, Func<Task<bool>> submit, CancellationToken cancellationToken = default)
    {
        Titles.Add(title);
        Form = form;
        for (int press = 0; press < Presses; press++)
        {
            Fill?.Invoke(form);
            try
            {
                if (await submit())
                {
                    return true;
                }
            }
            catch (DomainValidationException exception)
            {
                form.Error = exception.Message;
            }
        }

        return false;
    }
}
