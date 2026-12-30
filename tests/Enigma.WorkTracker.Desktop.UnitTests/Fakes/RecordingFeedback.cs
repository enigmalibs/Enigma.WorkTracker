using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IUserFeedback"/> that keeps what it was asked to show, and answers confirmations as told.</summary>
public sealed class RecordingFeedback : IUserFeedback
{
    /// <summary>What was shown, in order: "Info", "Success", "Warning" or "Error", and the message.</summary>
    public List<(string Kind, string Message)> Shown { get; } = [];

    /// <summary>The exceptions given with the errors.</summary>
    public List<Exception> Exceptions { get; } = [];

    /// <summary>The titles of the confirmations asked for.</summary>
    public List<string> Confirmations { get; } = [];

    /// <summary>The answer to every confirmation.</summary>
    public bool Confirms { get; set; }

    public void Info(string message) => Shown.Add(("Info", message));

    public void Success(string message) => Shown.Add(("Success", message));

    public void Warning(string message) => Shown.Add(("Warning", message));

    public void Error(string message) => Shown.Add(("Error", message));

    public void Error(string headline, Exception exception, string? advice = null)
    {
        Error(FailureText.Describe(headline, exception, advice));
        Exceptions.Add(exception);
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText, CancellationToken cancellationToken = default)
    {
        Confirmations.Add(title);
        return Task.FromResult(Confirms);
    }

    public Task<T> RunBusyAsync<T>(string message, Func<Task<T>> work, CancellationToken cancellationToken = default) => work();
}
