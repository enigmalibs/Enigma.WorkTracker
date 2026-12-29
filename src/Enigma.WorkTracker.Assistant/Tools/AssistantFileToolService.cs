using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>The file operations of the assistant, which work only while file access is on.</summary>
public interface IAssistantFileToolService
{
    /// <summary>
    /// Prints an HTML file to a PDF file. A relative path is taken from the files folder. In app-folder mode
    /// both files must be inside the home folder, and the PDF outside WorkTracker's data, logs and assistant folders.
    /// </summary>
    Task<SavedFileDto> SavePdfAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IAssistantFileToolService"/>
/// <remarks>The file access level is read at every call, so a change in Settings applies at once.</remarks>
public sealed class AssistantFileToolService : IAssistantFileToolService
{
    public const string DisabledMessage = "File access is turned off. Tell the user that they can allow it in Settings › Assistant file access, then ask again.";

    private static readonly string[] ProtectedFolders = ["data", "logs", "assistant"];

    private readonly IAppSettingsStore _settings;
    private readonly IAppPaths _paths;
    private readonly IHtmlToPdfConverter _converter;

    public AssistantFileToolService(IAppSettingsStore settings, IAppPaths paths, IHtmlToPdfConverter converter)
    {
        _settings = settings;
        _paths = paths;
        _converter = converter;
    }

    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public async Task<SavedFileDto> SavePdfAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default)
    {
        AssistantFileAccess access = _settings.Current.Assistant.FileAccess;
        if (access == AssistantFileAccess.None)
        {
            throw new AssistantToolException(DisabledMessage);
        }

        string html = Resolve(htmlPath, nameof(htmlPath));
        string pdf = Resolve(pdfPath, nameof(pdfPath));
        if (!HasExtension(html, ".html") && !HasExtension(html, ".htm"))
        {
            throw new AssistantToolException("htmlPath must be an .html or .htm file.");
        }

        if (!HasExtension(pdf, ".pdf"))
        {
            throw new AssistantToolException("pdfPath must end with .pdf.");
        }

        if (access == AssistantFileAccess.AppDirectory)
        {
            EnsureInsideTheHomeFolder(html, pdf);
        }

        if (!File.Exists(html))
        {
            throw new AssistantToolException($"The HTML file {html} does not exist. Write it first.");
        }

        if (Path.GetDirectoryName(pdf) is not { } folder)
        {
            throw new AssistantToolException("pdfPath must name a file inside a folder.");
        }

        Directory.CreateDirectory(folder);
        await _converter.ConvertAsync(html, pdf, cancellationToken).ConfigureAwait(false);
        return new SavedFileDto(pdf, new FileInfo(pdf).Length);
    }

    private string Resolve(string path, string name)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new AssistantToolException($"{name} is required.");
        }

        try
        {
            string trimmed = path.Trim().Trim('"');
            return Path.GetFullPath(Path.IsPathRooted(trimmed) ? trimmed : Path.Combine(_paths.FilesDirectory, trimmed));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new AssistantToolException($"{name} is not a valid path: {exception.Message}", exception);
        }
    }

    private void EnsureInsideTheHomeFolder(string html, string pdf)
    {
        string root = _paths.RootDirectory;
        if (!IsUnder(html, root) || !IsUnder(pdf, root))
        {
            throw new AssistantToolException($"File access is limited to the Enigma Work Tracker folder: both files must be inside {root}. Save them in {_paths.FilesDirectory}.");
        }

        bool isProtected = (string.Equals(Path.GetDirectoryName(pdf), Path.TrimEndingDirectorySeparator(root), PathComparison)
                && Path.GetFileName(pdf).StartsWith("settings.json", PathComparison))
            || Array.Exists(ProtectedFolders, folder => IsUnder(pdf, Path.Combine(root, folder)));
        if (isProtected)
        {
            throw new AssistantToolException($"The PDF cannot be saved in WorkTracker's data, logs or assistant folders. Save it in {_paths.FilesDirectory}.");
        }
    }

    private static bool IsUnder(string path, string directory)
        => path.StartsWith(Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar, PathComparison);

    private static bool HasExtension(string path, string extension) => Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase);
}
