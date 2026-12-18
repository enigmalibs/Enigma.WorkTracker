using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Shows the About dialog, so that no ViewModel has to know how it is built.</summary>
public interface IAboutDialogService
{
    /// <summary>Shows the dialog; the task completes when the user has closed it. It asks nothing, so returns nothing.</summary>
    Task ShowAsync();
}
