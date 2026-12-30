using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>
/// A <c>{DynamicResource}</c> whose key does not exist is neither a build error nor a log line: the control just
/// keeps its default look. So the keys the markup asks for are looked up in the application's resources.
/// </summary>
[Collection<HeadlessCollection>]
public sealed partial class ResourceKeyTests(HeadlessSession session)
{
    [Fact]
    public Task EveryResourceKey_OfTheMarkup_Exists() => session.RunAsync(
        _ =>
        {
            Application application = Assert.IsAssignableFrom<Application>(Application.Current);
            List<string> missing = [];
            foreach (string file in Directory.EnumerateFiles(DesktopProject(), "*.axaml", SearchOption.AllDirectories))
            {
                string markup = File.ReadAllText(file);
                HashSet<string> local = [.. KeyDefinition().Matches(markup).Select(match => match.Groups[1].Value)];
                missing.AddRange(
                    ResourceReference().Matches(markup)
                        .Select(match => match.Groups[1].Value)
                        .Where(key => !local.Contains(key))
                        .Where(key => !Exists(application, key, ThemeVariant.Light) || !Exists(application, key, ThemeVariant.Dark))
                        .Select(key => $"{Path.GetFileName(file)}: {key}"));
            }

            Assert.Empty(missing.Distinct());
            return Task.CompletedTask;
        },
        TestContext.Current.CancellationToken);

    private static bool Exists(Application application, string key, ThemeVariant theme) => application.TryGetResource(key, theme, out object? _);

    private static string DesktopProject([CallerFilePath] string thisFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile) ?? string.Empty, "..", "..", "..", "src", "Enigma.WorkTracker.Desktop"));

    [GeneratedRegex(@"\{(?:Dynamic|Static)Resource\s+(?:ResourceKey=)?(\w+)\s*\}")]
    private static partial Regex ResourceReference();

    [GeneratedRegex(@"x:Key=""(\w+)""")]
    private static partial Regex KeyDefinition();
}
