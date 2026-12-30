using System.Threading;
using System.Threading.Tasks;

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
