using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Assistant;

public sealed class AssistantPanelViewModelTests : IDisposable
{
    private readonly TestWorkspace _data = new();
    private readonly ScriptedConversation _conversation = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly FakeAppSettingsStore _settings = new(new AppSettings { Assistant = new AssistantSettings { Authentication = AssistantAuthentication.Subscription } });
    private readonly AssistantPanelViewModel _panel;

    public AssistantPanelViewModelTests()
    {
        UiSettings settings = new(_settings, _dispatcher);
        AssistantTurnRunner turns = new(_conversation, new AssistantAppContext(new CurrentTopic(_data.Workspace)), settings, new RecordingFeedback());
        _panel = new AssistantPanelViewModel(turns, _conversation, settings, new UiTimerFactory(new ManualTimeProvider(), _dispatcher));
    }

    public void Dispose() => _data.Dispose();

    [Fact]
    public async Task ASuggestion_IsSentFromAnEmptyBox_AndSetAsideByTyping()
    {
        Assert.Equal((false, AssistantText.DefaultPlaceholder), (_panel.SendCommand.CanExecute(null), _panel.InputPlaceholder));

        _panel.Open(" What is late? ");
        Assert.Equal((true, true, "What is late?"), (_panel.IsOpen, _panel.SendCommand.CanExecute(null), _panel.InputPlaceholder));

        _panel.InputText = "Hel";
        Assert.Null(_panel.SuggestedPrompt);

        _panel.Open("What is late?");
        await _panel.SendCommand.ExecuteAsync(null);
        Assert.Equal(["What is late?"], _conversation.Sent.Select(sent => sent.Text));
        Assert.Null(_panel.SuggestedPrompt);
    }

    [Fact]
    public async Task ARunningTurn_CanOnlyBeStopped()
    {
        _conversation.NeverEnds = true;
        _panel.InputText = "Hello";

        Task turn = _panel.SendCommand.ExecuteAsync(null);
        _panel.InputText = "Another";
        Assert.Equal((true, false, true), (_panel.IsBusy, _panel.SendCommand.CanExecute(null), _panel.StopCommand.CanExecute(null)));

        _panel.StopCommand.Execute(null);
        await turn;
        Assert.Equal((false, true, false), (_panel.IsBusy, _panel.SendCommand.CanExecute(null), _panel.StopCommand.CanExecute(null)));
    }

    [Fact]
    public async Task AnOptionClicked_IsSentAsTheAnswer_AndClosesTheQuestion()
    {
        _conversation.Events.Add(new QuestionAsked("1", "Which one?", [new QuestionOption("First", null), new QuestionOption("Second", null)], MultiSelect: false));
        _panel.InputText = "Move it";
        await _panel.SendCommand.ExecuteAsync(null);
        QuestionViewModel question = Assert.IsType<QuestionViewModel>(_panel.Messages.Last().Question);
        Assert.Equal((AssistantText.AnswerPlaceholder, true), (_panel.InputPlaceholder, question.Options[1].ChooseCommand.CanExecute(null)));

        _conversation.Events.Clear();
        await question.Options[1].ChooseCommand.ExecuteAsync(null);

        Assert.Equal(["Move it", "Second"], _conversation.Sent.Select(sent => sent.Text));
        Assert.Equal((false, false, true), (question.IsOpen, question.Options[0].IsChosen, question.Options[1].IsChosen));
        Assert.Equal(AssistantText.DefaultPlaceholder, _panel.InputPlaceholder);
    }

    [Fact]
    public async Task ANewConversation_StopsTheTurn_AndStartsOver()
    {
        _conversation.Events.Add(new SessionInitialized("session", "opus", "none", []));
        _conversation.NeverEnds = true;
        _panel.InputText = "Hello";
        Task turn = _panel.SendCommand.ExecuteAsync(null);
        Assert.Equal("opus", _panel.StatusText);

        await _panel.NewConversationCommand.ExecuteAsync(null);

        Assert.True(turn.IsCompletedSuccessfully);
        Assert.Equal((true, false, 1), (_panel.IsEmpty, _panel.IsBusy, _conversation.Resets));
        Assert.Equal(AssistantText.SubscriptionStatus, _panel.StatusText);
    }

    [Fact]
    public async Task AnotherAccountInSettings_ForgetsWhatTheLastAnswerSaid()
    {
        _conversation.Events.Add(new SessionInitialized("session", "opus", "none", []));
        _panel.InputText = "Hello";
        await _panel.SendCommand.ExecuteAsync(null);

        await SaveAsync(settings => settings with { FileAccess = AssistantFileAccess.AppDirectory });
        Assert.Equal(("opus", true), (_panel.StatusText, _panel.HasFileAccessBadge));

        await SaveAsync(settings => settings with { Authentication = AssistantAuthentication.ApiKey });
        Assert.Equal(AssistantText.NoApiKeyStatus, _panel.StatusText);
    }

    private async Task SaveAsync(Func<AssistantSettings, AssistantSettings> change)
    {
        await _settings.SaveAsync(_settings.Current with { Assistant = change(_settings.Current.Assistant) }, TestContext.Current.CancellationToken);
        _dispatcher.Run();
    }
}
