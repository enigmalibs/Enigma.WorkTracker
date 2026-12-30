using System;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.ViewModels.Tasks;

/// <summary>What a task row asks its list to do.</summary>
public sealed record TaskRowActions(
    Func<Guid, Task> Edit,
    Func<Guid, TaskItemStatus, Task> SetStatus,
    Func<TaskRowViewModel, Task> Delete);
