using System.Collections.Generic;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>The export file as serialized: an envelope and four flat lists of the domain records.</summary>
internal sealed class ExchangeDocument
{
    /// <summary>Gets or sets <see cref="ExchangeFormat.FormatName"/> in a valid file.</summary>
    public string? Format { get; set; }

    public int FormatVersion { get; set; }

    /// <summary>Gets or sets the version of the application that wrote the file; informative only.</summary>
    public string? AppVersion { get; set; }

    public List<Project>? Projects { get; set; }

    public List<Topic>? Topics { get; set; }

    public List<TaskItem>? Tasks { get; set; }

    public List<FollowUp>? FollowUps { get; set; }
}
