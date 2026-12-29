using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The rows a node is ordered among: the projects, or the topics of one project.</summary>
/// <param name="All">Every sibling in stored order, the hidden (archived) ones included.</param>
/// <param name="Shown">The siblings the page lists, in the same order.</param>
public sealed record WorkspaceSiblings(IReadOnlyList<Guid> All, IReadOnlyList<Guid> Shown);
