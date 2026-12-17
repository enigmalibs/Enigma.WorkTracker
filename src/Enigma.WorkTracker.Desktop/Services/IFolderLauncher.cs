namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Opens a folder in the system's file manager.</summary>
public interface IFolderLauncher
{
    /// <summary>Creates <paramref name="path"/> when it is missing, then opens it.</summary>
    void Open(string path);
}
