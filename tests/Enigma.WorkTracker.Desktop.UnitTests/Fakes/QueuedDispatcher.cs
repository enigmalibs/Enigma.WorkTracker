using System;
using System.Collections.Concurrent;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IUiDispatcher"/> whose posts wait for <see cref="Run"/>, which stands for the UI thread's next turn.</summary>
public sealed class QueuedDispatcher : IUiDispatcher
{
    private readonly ConcurrentQueue<Action> _posts = new();

    /// <summary>Whether the test is on the UI thread; it is unless it says otherwise.</summary>
    public bool HasAccess { get; set; } = true;

    /// <summary>The posts not run yet.</summary>
    public int Waiting => _posts.Count;

    public bool CheckAccess() => HasAccess;

    public void Post(Action action) => _posts.Enqueue(action);

    /// <summary>Runs the posts, those they add included.</summary>
    public void Run()
    {
        while (_posts.TryDequeue(out Action? post))
        {
            post();
        }
    }
}
