using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The follow-up editor page; it returns to the topic page.</summary>
public sealed class FollowUpEditorPageViewModel : EditorPageViewModel<FollowUpEditorViewModel, FollowUp>
{
    private readonly IFollowUpService _followUps;

    public FollowUpEditorPageViewModel(FollowUpEditorViewModel form, IFollowUpService followUps, IPageNavigator navigator, IUserFeedback feedback)
        : base(form, "follow-up", navigator, feedback)
        => _followUps = followUps;

    /// <summary>
    /// Loads the follow-up, or starts a new one, before the page is shown. Reports why and returns
    /// <see langword="false"/> when the follow-up cannot be opened. Never navigates.
    /// </summary>
    public Task<bool> LoadAsync(FollowUpEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return LoadAsync(request.TopicId, request.FollowUpId, EditorOrigin.Topic, cancellationToken);
    }

    protected override Task<FollowUp?> GetAsync(Guid id, CancellationToken cancellationToken) => _followUps.GetAsync(id, cancellationToken);

    protected override Task InitializeFormAsync(FollowUp? existing, Guid topicId, CancellationToken cancellationToken)
        => Form.InitializeAsync(existing, topicId, cancellationToken);

    protected override string TitleOf(FollowUp item) => item.Title;

    protected override Task CreateAsync() => _followUps.CreateAsync(Form.ToDraft());

    protected override Task UpdateAsync(Guid id) => _followUps.UpdateAsync(id, Form.ToDraft());

    protected override Task DeleteAsync(Guid id) => _followUps.DeleteAsync(id);
}
