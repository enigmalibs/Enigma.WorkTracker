using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

/// <summary>What the two editor pages share, run on each of them over the real services.</summary>
public abstract class EditorPageTests<TPage, TForm, TItem> : IAsyncLifetime
    where TPage : EditorPageViewModel<TForm, TItem>
    where TForm : class, IEditorForm
    where TItem : class
{
    private readonly string _noun;

    protected EditorPageTests(string noun) => _noun = noun;

    protected TestWorkspace Data { get; } = new();

    protected RecordingFeedback Feedback { get; } = new();

    protected FakePageNavigator Navigator { get; } = new();

    protected Guid TopicId { get; private set; }

    public async ValueTask InitializeAsync()
    {
        Project project = await Data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, TestContext.Current.CancellationToken);
        TopicId = (await Data.Topics.CreateAsync(new TopicDraft { ProjectId = project.Id, Name = "Invoices" }, TestContext.Current.CancellationToken)).Id;
    }

    public ValueTask DisposeAsync()
    {
        Data.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ANewItem_IsCreated_AndThePageReturnsWithoutAsking()
    {
        TPage page = CreatePage();
        Assert.True(await LoadAsync(page, null));
        Assert.Equal(($"New {_noun}", "Create", false), (page.PageTitle, page.SaveText, page.IsExisting));
        Assert.False(page.SaveCommand.CanExecute(null));
        Assert.False(page.DeleteCommand.CanExecute(null));

        SetTitle(page.Form, "Call them");
        Assert.True(page.SaveCommand.CanExecute(null));
        await page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["Call them"], await TitlesAsync());
        Assert.Equal(["Return:Topic"], Navigator.Visited);
        Assert.True(await page.OnDisappearingAsync());
        Assert.Empty(Feedback.Confirmations);
    }

    [Fact]
    public async Task AnExistingItem_IsUpdated()
    {
        TPage page = CreatePage();
        Assert.True(await LoadAsync(page, await AddAsync("Before")));
        Assert.Equal(($"Edit {_noun}", "Save", true), (page.PageTitle, page.SaveText, page.IsExisting));

        SetTitle(page.Form, "After");
        await page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["After"], await TitlesAsync());
        Assert.Equal(["Return:Topic"], Navigator.Visited);
    }

    [Fact]
    public async Task AMissingItem_IsNotOpened()
    {
        Assert.False(await LoadAsync(CreatePage(), Guid.NewGuid()));
        Assert.Equal([("Error", $"The {_noun} no longer exists.")], Feedback.Shown);
    }

    [Fact]
    public async Task LeavingAfterAnEdit_Asks_AndOnlyThen()
    {
        TPage page = CreatePage();
        await LoadAsync(page, await AddAsync("Before"));
        Assert.True(await page.OnDisappearingAsync());
        Assert.Empty(Feedback.Confirmations);

        SetTitle(page.Form, "After");
        Assert.False(await page.OnDisappearingAsync());
        Feedback.Confirms = true;
        Assert.True(await page.OnDisappearingAsync());
        Assert.Equal(["Discard changes", "Discard changes"], Feedback.Confirmations);
        Assert.Equal(["Before"], await TitlesAsync());
    }

    [Fact]
    public async Task ARefusedSave_KeepsTheForm_AndShowsWhy()
    {
        TPage page = CreatePage();
        await LoadAsync(page, null);
        SetTitle(page.Form, "Call them");
        await Data.Topics.DeleteAsync(TopicId, TestContext.Current.CancellationToken);

        await page.SaveCommand.ExecuteAsync(null);

        Assert.Equal("The topic does not exist.", page.Form.Error);
        Assert.Empty(Navigator.Visited);
        Assert.Empty(Feedback.Shown);
        Assert.False(await page.OnDisappearingAsync());
    }

    [Fact]
    public async Task ASaveOrADeleteThatFails_IsShown_AndThePageStays()
    {
        TPage page = CreatePage();
        Guid id = await AddAsync("Before");
        await LoadAsync(page, id);
        SetTitle(page.Form, "After");
        await RemoveAsync(id);
        Feedback.Confirms = true;

        await page.SaveCommand.ExecuteAsync(null);
        await page.DeleteCommand.ExecuteAsync(null);

        Assert.Collection(
            Feedback.Shown,
            shown => Assert.StartsWith($"The {_noun} could not be saved: ", shown.Message, StringComparison.Ordinal),
            shown => Assert.StartsWith($"The {_noun} could not be deleted: ", shown.Message, StringComparison.Ordinal));
        Assert.Empty(Navigator.Visited);
    }

    [Fact]
    public async Task ADelete_IsConfirmedFirst()
    {
        TPage page = CreatePage();
        await LoadAsync(page, await AddAsync("Before"));

        await page.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["Before"], await TitlesAsync());
        Assert.Empty(Navigator.Visited);

        Feedback.Confirms = true;
        await page.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(await TitlesAsync());
        Assert.Equal([$"Delete {_noun}", $"Delete {_noun}"], Feedback.Confirmations);
        Assert.Equal(["Return:Topic"], Navigator.Visited);
    }

    protected abstract TPage CreatePage();

    protected abstract Task<bool> LoadAsync(TPage page, Guid? id);

    protected abstract void SetTitle(TForm form, string title);

    protected abstract Task<Guid> AddAsync(string title);

    protected abstract Task RemoveAsync(Guid id);

    protected abstract Task<IReadOnlyList<string>> TitlesAsync();
}
