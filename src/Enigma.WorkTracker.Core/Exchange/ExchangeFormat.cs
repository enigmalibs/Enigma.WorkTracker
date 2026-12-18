using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>The export file: one JSON document holding projects, topics, tasks and follow-ups.</summary>
public static class ExchangeFormat
{
    /// <summary>The value of the file's <c>format</c> property, which marks it as an export of this application.</summary>
    public const string FormatName = "enigma-work-tracker";

    /// <summary>The format version this build writes, and the newest one it reads.</summary>
    public const int CurrentFormatVersion = 1;

    /// <summary>The file extension of an export, without the dot.</summary>
    public const string FileExtension = "json";

    /// <summary>The largest file an import reads: far beyond any real workspace, short of exhausting memory.</summary>
    internal const long MaxFileBytes = 256L * 1024 * 1024;

    /// <summary>
    /// The JSON store's conventions (camelCase, indented, enums by name), with accented letters left readable.
    /// </summary>
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };
}
