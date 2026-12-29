using System;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

/// <summary>What a follow-up card asks its timeline to do.</summary>
public sealed record FollowUpCardActions(Func<Guid, Task> Edit, Func<FollowUpCardViewModel, Task> Delete);
