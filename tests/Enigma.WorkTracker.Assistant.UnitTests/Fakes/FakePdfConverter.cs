using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An <see cref="IHtmlToPdfConverter"/> that writes a small fake PDF and records each call.</summary>
public sealed class FakePdfConverter : IHtmlToPdfConverter
{
    public const string Content = "%PDF-1.7 fake";

    public List<(string Html, string Pdf)> Calls { get; } = [];

    public Task ConvertAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default)
    {
        Calls.Add((htmlPath, pdfPath));
        return File.WriteAllTextAsync(pdfPath, Content, cancellationToken);
    }
}
