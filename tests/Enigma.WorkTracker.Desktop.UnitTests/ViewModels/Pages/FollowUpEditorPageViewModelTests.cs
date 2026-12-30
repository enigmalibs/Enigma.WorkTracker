using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class FollowUpEditorPageViewModelTests : EditorPageTests<FollowUpEditorPageViewModel, FollowUpEditorViewModel, FollowUp>
{
    public FollowUpEditorPageViewModelTests()
        : base("follow-up")
    {
    }

    protected override FollowUpEditorPageViewModel CreatePage() => new(new FollowUpEditorViewModel(Data.Workspace, Data.Time), Data.FollowUps, Navigator, Feedback);

    protected override Task<bool> LoadAsync(FollowUpEditorPageViewModel page, Guid? id)
        => page.LoadAsync(new FollowUpEditorRequest(TopicId, id), TestContext.Current.CancellationToken);

    protected override void SetTitle(FollowUpEditorViewModel form, string title) => form.Title = title;

    protected override async Task<Guid> AddAsync(string title)
        => (await Data.FollowUps.CreateAsync(new FollowUpDraft { TopicId = TopicId, Title = title, OccurredAt = new DateTime(2026, 12, 1) }, TestContext.Current.CancellationToken)).Id;

    protected override Task RemoveAsync(Guid id) => Data.FollowUps.DeleteAsync(id, TestContext.Current.CancellationToken);

    protected override async Task<IReadOnlyList<string>> TitlesAsync()
        => [.. (await Data.FollowUps.GetAllAsync(cancellationToken: TestContext.Current.CancellationToken)).Select(item => item.Title)];
}
