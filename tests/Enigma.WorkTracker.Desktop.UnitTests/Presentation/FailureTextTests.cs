using System;
using System.Collections.Generic;
using System.IO;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class FailureTextTests
{
    public static TheoryData<Exception, string> Failures => new()
    {
        { new StorageException("The file is empty."), "It failed: The file is empty." },
        { new DomainValidationException("A name is required."), "It failed: A name is required." },
        { new ExchangeFileException("The file is not an export."), "It failed: The file is not an export." },
        { new AssistantToolException("No such tool."), "It failed: No such tool." },
        { new KeyNotFoundException("No task has the id 42."), "It failed: the item no longer exists." },
        { new IOException("/home/someone is not reachable"), "It failed. The application's log has the details." },
        { new InvalidOperationException("Sequence contains no elements"), "It failed. The application's log has the details." },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void OnlyTheApplicationsOwnWords_AreShown(Exception failure, string expected) => Assert.Equal(expected, FailureText.Describe("It failed", failure));

    [Theory]
    [InlineData("disk full", "It failed: disk full. Try again.")]
    [InlineData("The disk is full.", "It failed: The disk is full. Try again.")]
    public void AnAdvice_IsASentenceOfItsOwn(string reason, string expected)
        => Assert.Equal(expected, FailureText.Describe("It failed", new StorageException(reason), "Try again."));
}
