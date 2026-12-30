using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.Views.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>What is typed in the settings, from the key presses to the saved file.</summary>
[Collection<HeadlessCollection>]
public sealed class TypedSettingsTests(HeadlessSession session)
{
    private const string Path = "/opt/claude";

    [Theory]
    [InlineData("Enter")]
    [InlineData("Tab")]
    [InlineData("another page")]
    public Task ATypedPath_IsSavedOnce_WhenItsBoxIsDone(string end) => session.RunAsync(
        async shell =>
        {
            IAppSettingsStore settings = shell.Get<IAppSettingsStore>();
            int saves = 0;
            settings.Changed += (_, _) => Interlocked.Increment(ref saves);
            await TypeAPathAsync(shell);
            Assert.Equal(0, saves);

            switch (end)
            {
                case "Enter":
                    shell.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                    break;
                case "Tab":
                    shell.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                    break;
                default:
                    shell.Navigator.NavigateTo(AppPage.Dashboard);
                    break;
            }

            await shell.WaitAsync(() => Volatile.Read(ref saves) > 0, "the save");
            Assert.Equal((1, Path), (saves, settings.Current.Assistant.ClaudeExecutablePath));
        },
        TestContext.Current.CancellationToken);

    private static async Task TypeAPathAsync(HeadlessShell shell)
    {
        shell.Navigator.NavigateTo(AppPage.Settings);
        AssistantSettingsView card = await shell.FindAsync<AssistantSettingsView>();
        SettingsCardExpander expander = card.GetVisualDescendants().OfType<SettingsCardExpander>().First();
        expander.IsExpanded = true;
        await shell.WaitAsync(() => card.GetVisualDescendants().OfType<TextEditor>().Any(editor => editor.IsEffectivelyVisible), "the path's box");
        TextEditor box = card.GetVisualDescendants().OfType<TextEditor>().Single();
        Assert.True(box.Focus(NavigationMethod.Tab));
        foreach (char letter in Path)
        {
            shell.Window.KeyTextInput(letter.ToString());
        }

        Assert.Equal(Path, box.Text);
    }
}
