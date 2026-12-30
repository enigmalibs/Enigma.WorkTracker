using System;
using System.IO;

namespace Enigma.WorkTracker.Core;

/// <summary>
/// Files and folders that only the current user may open. Outside Windows this sets their mode, 0600 for a file
/// and 0700 for a folder, whatever the process's umask allows to others. On Windows it changes nothing: the
/// user's profile already restricts them.
/// </summary>
public static class OwnerOnly
{
    private const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode DirectoryMode = FileMode | UnixFileMode.UserExecute;

    /// <summary>Opens a new, empty file for asynchronous writing, in place of any file at <paramref name="path"/>.</summary>
    public static FileStream CreateFile(string path)
    {
        // The mode counts only when the file is created, so an older file must not be reused.
        File.Delete(path);
        FileStreamOptions options = new()
        {
            Mode = System.IO.FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
        };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = FileMode;
        }

        return new FileStream(path, options);
    }

    /// <summary>Creates the folder, and any missing parent, when it does not exist; an existing one keeps its mode.</summary>
    public static void CreateDirectory(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(path);
        }
        else
        {
            Directory.CreateDirectory(path, DirectoryMode);
        }
    }

    /// <summary>Takes the access of everyone else away from an existing file.</summary>
    /// <exception cref="IOException">The file system refused.</exception>
    /// <exception cref="UnauthorizedAccessException">The file belongs to someone else.</exception>
    public static void RestrictFile(string path) => Restrict(path, FileMode);

    /// <summary>Takes the access of everyone else away from an existing folder.</summary>
    /// <inheritdoc cref="RestrictFile" path="/exception"/>
    public static void RestrictDirectory(string path) => Restrict(path, DirectoryMode);

    private static void Restrict(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(path) != mode)
        {
            File.SetUnixFileMode(path, mode);
        }
    }
}
