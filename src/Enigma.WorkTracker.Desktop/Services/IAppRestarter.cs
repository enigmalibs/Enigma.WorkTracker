namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Restarts the application.</summary>
public interface IAppRestarter
{
    /// <summary>
    /// Starts a new instance, which waits for this one to end, and closes the application. Throws when the new
    /// instance could not be started: this one then goes on.
    /// </summary>
    void Restart();
}
