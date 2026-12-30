using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// A card of the Settings page. The page shows the registered sections, in the order they are registered, each
/// through the data template its view gives it: a new section needs a registration and a template.
/// </summary>
public interface ISettingsSection
{
    /// <summary>Saves what was typed and is not saved yet; most sections save every change at once.</summary>
    Task CommitAsync() => Task.CompletedTask;
}
