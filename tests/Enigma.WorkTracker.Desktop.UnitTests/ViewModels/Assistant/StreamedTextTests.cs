using System;
using System.Linq;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Assistant;

public sealed class StreamedTextTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly ChatMessageViewModel _message = new(ChatRole.Assistant) { IsStreaming = true };
    private readonly StreamedText _text;
    private int _updates;

    public StreamedTextTests()
    {
        _text = new StreamedText(_message, new UiTimerFactory(_time, _dispatcher));
        _message.PropertyChanged += (_, e) => _updates += e.PropertyName == nameof(ChatMessageViewModel.Text) ? 1 : 0;
    }

    [Fact]
    public void AThousandWords_InASecond_UpdateTheMessageAFewTimes_AndNoneIsLost()
    {
        string[] words = [.. Enumerable.Range(0, 1000).Select(i => $"word{i} ")];
        foreach (string word in words)
        {
            _text.Append(word);
            Pass(TimeSpan.FromMilliseconds(1));
        }

        _text.Dispose();

        Assert.Equal(string.Concat(words), _message.Text);
        Assert.InRange(_updates, 2, 7);
    }

    [Fact]
    public void TheFirstWords_ShowAtOnce_AndTheNextOnesWithoutWaitingForMore()
    {
        _text.Append("Two");
        Assert.Equal("Two", _message.Text);

        _text.Append(" tasks");
        Assert.Equal("Two", _message.Text);

        Pass(StreamedText.Interval);
        Assert.Equal(("Two tasks", 2, 0), (_message.Text, _updates, _time.Running));
    }

    private void Pass(TimeSpan time)
    {
        _time.Advance(time);
        _dispatcher.Run();
    }
}
