using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class TaskExtensionsTests
{
    private readonly RecordingFeedback _feedback = new();

    [Fact]
    public void AFailure_IsShownOnce_WithItsException()
    {
        InvalidOperationException failure = new("bad state");

        Task.FromException(failure).Observe(_feedback, "The page could not be loaded");

        Assert.Equal([("Error", "The page could not be loaded. The application's log has the details.")], _feedback.Shown);
        Assert.Equal([failure], _feedback.Exceptions);
    }

    [Fact]
    public async Task ALaterFailure_IsShownToo()
    {
        TaskCompletionSource work = new();
        TaskCompletionSource<Exception> reported = new(TaskCreationOptions.RunContinuationsAsynchronously);

        work.Task.Observe(reported.SetResult);
        Assert.False(reported.Task.IsCompleted);
        work.SetException(new InvalidOperationException("late"));

        Exception exception = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal("late", exception.Message);
    }

    [Fact]
    public void ACancelledTask_IsSilent()
    {
        Task.FromCanceled(new CancellationToken(canceled: true)).Observe(_feedback, "The page could not be loaded");

        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public void ASuccess_IsSilent()
    {
        Task.CompletedTask.Observe(_feedback, "The page could not be loaded");

        Assert.Empty(_feedback.Shown);
    }
}
