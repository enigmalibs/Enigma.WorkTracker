using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>Turns an HTML file into a PDF file.</summary>
public interface IHtmlToPdfConverter
{
    /// <summary>
    /// Prints <paramref name="htmlPath"/> to <paramref name="pdfPath"/>, replacing it. Both are full paths and
    /// the PDF's folder exists. A problem to tell the user is an <see cref="AssistantToolException"/>.
    /// </summary>
    Task ConvertAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default);
}
