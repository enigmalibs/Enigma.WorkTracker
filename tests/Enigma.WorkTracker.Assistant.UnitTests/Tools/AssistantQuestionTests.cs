using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Enigma.WorkTracker.Assistant.Tools;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class AssistantQuestionTests
{
    private static QuestionOptionArgs[] Options(params string[] labels) => [.. labels.Select(label => new QuestionOptionArgs { Label = label })];

    [Fact]
    public void AValidQuestion_IsTrimmed()
    {
        ValidQuestion question = AssistantQuestion.Validate(
            "  Which format?  ",
            [new QuestionOptionArgs { Label = " PDF ", Description = "  For printing " }, new QuestionOptionArgs { Label = "HTML", Description = "   " }],
            multiSelect: true);

        Assert.Equal("Which format?", question.Question);
        Assert.Equal([("PDF", "For printing"), ("HTML", null)], question.Options.Select(option => (option.Label, option.Description)));
        Assert.True(question.MultiSelect);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void AnEmptyQuestion_IsRefused(string? text)
    {
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate(text, Options("A", "B"), false));
    }

    [Fact]
    public void ATooLongQuestion_IsRefused()
    {
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate(new string('x', 301), Options("A", "B"), false));
        AssistantQuestion.Validate(new string('x', 300), Options("A", "B"), false);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    public void TooFewOrTooManyOptions_AreRefused(int count)
    {
        AssistantToolException exception = Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", Options([.. Enumerable.Range(1, count).Select(i => "Option " + i)]), false));

        Assert.Contains("2 to 6 options", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NullOptions_AreRefused()
    {
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", null, false));
    }

    [Fact]
    public void LabelsMustBeNonEmpty_Short_AndDistinct()
    {
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", Options("A", " "), false));
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", JsonSerializer.Deserialize<List<QuestionOptionArgs>>("""[{ "Label": "A" }, null]"""), false));
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", Options("A", new string('b', 81)), false));
        AssistantToolException duplicate = Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate("Q?", Options("Yes", " yes "), false));
        Assert.Contains("\"yes\"", duplicate.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ALongDescription_IsRefused()
    {
        Assert.Throws<AssistantToolException>(() => AssistantQuestion.Validate(
            "Q?",
            [new QuestionOptionArgs { Label = "A", Description = new string('d', 201) }, new QuestionOptionArgs { Label = "B" }],
            false));
    }
}
