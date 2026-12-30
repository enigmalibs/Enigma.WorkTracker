using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Core.Domain;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Mcp;

/// <summary>An attribute cannot build its text from a number, so the limits the model reads are compared to the real ones here.</summary>
public sealed partial class ToolDescriptionTests
{
    [Theory]
    [InlineData("name", DomainLimits.NameMaxLength)]
    [InlineData("title", DomainLimits.TitleMaxLength)]
    public void TheLimitTheModelReads_IsTheOneTheServicesEnforce(string parameter, int limit)
    {
        List<string> stated =
        [
            .. typeof(WorkTrackerMcpTools)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Where(candidate => candidate.Name == parameter)
                .Select(candidate => AtMost().Match(candidate.GetCustomAttribute<DescriptionAttribute>()?.Description ?? string.Empty))
                .Where(match => match.Success)
                .Select(match => match.Groups[1].Value),
        ];

        Assert.NotEmpty(stated);
        Assert.All(stated, number => Assert.Equal(limit.ToString(CultureInfo.InvariantCulture), number));
    }

    [GeneratedRegex(@"at most (\d+) characters")]
    private static partial Regex AtMost();
}
