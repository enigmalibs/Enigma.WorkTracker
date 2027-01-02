using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The fields for a long text: they fill the room they are given, wrap, and scroll past it.</summary>
[Collection<HeadlessCollection>]
public sealed partial class LongTextEditorTests(HeadlessSession session)
{
    private static readonly string LongText = string.Join('\n', Enumerable.Range(1, 80).Select(line => $"Line {line}")) + "\n" + string.Join(' ', Enumerable.Repeat("word", 400));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void EveryTextField_IsAnEditorOfTheLibrary()
    {
        string[] plain = [.. Directory.EnumerateFiles(DesktopProject(), "*.axaml", SearchOption.AllDirectories).Where(file => PlainTextBox().IsMatch(File.ReadAllText(file)))];

        Assert.Empty(plain.Select(Path.GetFileName));
    }

    [Fact]
    public Task ATasksDescription_FillsThePage_AndScrolls() => session.RunAsync(
        async shell =>
        {
            await shell.Navigator.OpenTaskEditorAsync(new TaskEditorRequest(shell.TopicId, null, EditorOrigin.Topic), Ct);
            TaskEditorPageView page = await shell.FindAsync<TaskEditorPageView>();
            MultiLineTextEditor editor = await shell.FindAsync<MultiLineTextEditor>(view => AutomationProperties.GetName(view) == "Description");

            AssertFillsAndScrolls(shell, editor, page);
        },
        Ct);

    [Fact]
    public Task AFollowUpsDescription_FillsThePage_AndTakesTabs() => session.RunAsync(
        async shell =>
        {
            await shell.Navigator.OpenFollowUpEditorAsync(new FollowUpEditorRequest(shell.TopicId, null), Ct);
            FollowUpEditorPageView page = await shell.FindAsync<FollowUpEditorPageView>();
            MultiLineTextEditor editor = await shell.FindAsync<MultiLineTextEditor>(view => AutomationProperties.GetName(view) == "Description");

            // The page gives the title the focus when it is shown.
            await shell.FindAsync<TextEditor>(view => view.Title == "Title" && view.IsFocused);
            editor.Focus();
            Assert.True(editor.IsFocused);
            shell.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.Equal("\t", editor.Text);
            Assert.Contains("monospace", editor.FontFamily.ToString(), System.StringComparison.Ordinal);

            AssertFillsAndScrolls(shell, editor, page);
        },
        Ct);

    [Fact]
    public Task TheMessageBox_GrowsWithItsText_ThenScrolls() => session.RunAsync(
        async shell =>
        {
            AssistantPanelViewModel assistant = shell.Get<AssistantPanelViewModel>();
            assistant.Open();
            MultiLineTextEditor box = await shell.FindAsync<MultiLineTextEditor>(view => AutomationProperties.GetName(view) == "Message" && view.Bounds.Height > 0);

            assistant.InputText = "One";
            shell.Window.UpdateLayout();
            double oneLine = box.Bounds.Height;
            Assert.InRange(oneLine, 30, 40);

            assistant.InputText = "One\nTwo\nThree";
            shell.Window.UpdateLayout();
            Assert.InRange(box.Bounds.Height, oneLine + 20, 100);

            assistant.InputText = LongText;
            shell.Window.UpdateLayout();
            Assert.Equal(160, box.Bounds.Height);
            AssertScrolls(box);
        },
        Ct);

    [Fact]
    public Task InTheMessageBox_ShiftEnterBreaksTheLine_AndEnterSends() => session.RunAsync(
        async shell =>
        {
            AssistantPanelViewModel assistant = shell.Get<AssistantPanelViewModel>();
            assistant.Open();
            MultiLineTextEditor box = await shell.FindAsync<MultiLineTextEditor>(view => AutomationProperties.GetName(view) == "Message" && view.IsFocused);

            shell.Window.KeyTextInput("One");
            shell.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.Shift);
            shell.Window.KeyTextInput("Two");
            string typed = assistant.InputText;
            Assert.Equal(["One", "Two"], typed.ReplaceLineEndings("\n").Split('\n'));

            // Sent as it was typed. Claude Code is missing here, so the answer says that.
            shell.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal((typed, string.Empty), (assistant.Messages[0].Text, assistant.InputText));
            await shell.WaitAsync(() => !assistant.IsBusy, "the end of the turn");
        },
        Ct);

    [Fact]
    public Task AFormsDescription_ShowsTheLinesItAsksFor() => session.RunAsync(
        async shell =>
        {
            Task dialog = shell.Get<IWorkspaceEditor>().CreateProjectAsync(Ct);
            MultiLineTextEditor editor = await shell.FindAsync<MultiLineTextEditor>(view => view.Title == "Description" && view.Bounds.Height > 0);
            Assert.Equal((6, 14), (editor.MinLines, editor.MaxLines));
            Assert.InRange(editor.Bounds.Height, 100, 180);

            editor.Text = LongText;
            shell.Window.UpdateLayout();
            Assert.InRange(editor.Bounds.Height, 220, 360);
            AssertScrolls(editor);

            await shell.Get<IContentDialogService>().HideAsync();
            await dialog;
        },
        Ct);

    [Fact]
    public Task EveryEditor_HasTheMenuOfATextField() => session.RunAsync(
        async shell =>
        {
            await shell.Navigator.OpenTaskEditorAsync(new TaskEditorRequest(shell.TopicId, null, EditorOrigin.Topic), Ct);
            TaskEditorPageView page = await shell.FindAsync<TaskEditorPageView>();
            shell.Get<AssistantPanelViewModel>().Open();
            await shell.FindAsync<MultiLineTextEditor>(view => AutomationProperties.GetName(view) == "Message" && view.Bounds.Height > 0);

            BaseEditor[] editors = [.. shell.Window.GetVisualDescendants().OfType<BaseEditor>()];
            Assert.True(editors.Length >= 5, $"{editors.Length} editors were found.");
            Assert.All(editors, editor => Assert.IsType<MenuFlyout>(editor.ContextFlyout));
        },
        Ct);

    private static void AssertFillsAndScrolls(HeadlessShell shell, MultiLineTextEditor editor, Control page)
    {
        editor.Text = string.Empty;
        shell.Window.UpdateLayout();
        double empty = editor.Bounds.Height;
        Point bottom = Assert.NotNull(editor.TranslatePoint(new Point(0, editor.Bounds.Height), page));
        Assert.InRange(page.Bounds.Height - bottom.Y, 0, 40);
        Border frame = Assert.Single(editor.GetVisualDescendants().OfType<Border>(), border => border.Name == "PART_Border");
        Assert.True(frame.Bounds.Height > empty - 30, $"The frame is {frame.Bounds.Height} high in {empty}.");

        editor.Text = LongText;
        shell.Window.UpdateLayout();
        Assert.Equal(empty, editor.Bounds.Height);
        AssertScrolls(editor);
    }

    // The text is higher than the field, and no wider: its long line is wrapped.
    private static void AssertScrolls(MultiLineTextEditor editor)
    {
        ScrollViewer scroller = Assert.Single(editor.GetVisualDescendants().OfType<ScrollViewer>());
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height + 100, $"{scroller.Extent} in {scroller.Viewport}");
        Assert.True(scroller.Extent.Width <= scroller.Viewport.Width + 1, $"{scroller.Extent} in {scroller.Viewport}");
        Assert.True(scroller.Viewport.Height <= editor.Bounds.Height, $"{scroller.Viewport} in {editor.Bounds}");
    }

    private static string DesktopProject([CallerFilePath] string thisFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile) ?? string.Empty, "..", "..", "..", "src", "Enigma.WorkTracker.Desktop"));

    [GeneratedRegex(@"<TextBox[\s>/]")]
    private static partial Regex PlainTextBox();
}
