using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

/// <summary>The window's real dialog, its buttons pressed.</summary>
[Collection<HeadlessCollection>]
public sealed class FormDialogServiceTests
{
    private readonly HeadlessSession _session;
    private readonly ProjectEditorViewModel _form = new();

    public FormDialogServiceTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task ARefusedForm_ComesBackWithItsValuesAndTheReasons() => RunAsync(async shell =>
    {
        int attempts = 0;
        Task<bool> shown = Show(shell, () => ++attempts == 1 ? throw new DomainValidationException(["Name taken.", "Too long."]) : Task.FromResult(true));

        _form.Name = "ERP";
        await PressAsync(shell, "Create");
        await shell.WaitAsync(() => _form.HasError, "the refusal");
        Assert.Equal(("ERP", $"Name taken.{Environment.NewLine}Too long."), (_form.Name, _form.Error));

        await PressAsync(shell, "Create");
        Assert.True(await shown);
        Assert.Equal(2, attempts);
    });

    [Fact]
    public Task ASubmitThatIsNotDone_ShowsTheFormAgain_UntilItIsDismissed() => RunAsync(async shell =>
    {
        int attempts = 0;
        Task<bool> shown = Show(shell, () => Task.FromResult(++attempts < 0));

        _form.Name = "ERP";
        await PressAsync(shell, "Create");
        await shell.WaitAsync(() => attempts == 1, "the first attempt");
        await PressAsync(shell, "Cancel");

        Assert.False(await shown);
        Assert.Equal((1, false), (attempts, _form.HasError));
    });

    [Fact]
    public Task ThePrimaryButton_FollowsTheForm() => RunAsync(async shell =>
    {
        Task<bool> shown = Show(shell, () => Task.FromResult(true));
        Button create = await shell.FindAsync<Button>(button => IsShown(button, "Create"));
        Assert.False(create.IsEffectivelyEnabled);

        _form.Name = "ERP";
        Assert.True(create.IsEffectivelyEnabled);

        _form.Name = new string('x', DomainLimits.NameMaxLength + 1);
        Assert.False(create.IsEffectivelyEnabled);

        await PressAsync(shell, "Cancel");
        Assert.False(await shown);
    });

    [Fact]
    public Task TheNameBox_HasTheFocus_EachTimeTheFormOpens() => RunAsync(async shell =>
    {
        int attempts = 0;
        Task<bool> shown = Show(shell, () => Task.FromResult(++attempts < 0));
        await shell.WaitAsync(() => FocusedField(shell) == "Name", "the focus on the name");

        _form.Name = "ERP";
        await PressAsync(shell, "Create");
        await shell.WaitAsync(() => attempts == 1, "the first attempt");
        await shell.WaitAsync(() => FocusedField(shell) == "Name", "the focus on the name again");

        await PressAsync(shell, "Cancel");
        Assert.False(await shown);
    });

    [Fact]
    public Task AnyOtherFailure_GoesToTheCaller() => RunAsync(async shell =>
    {
        Task<bool> shown = Show(shell, () => throw new InvalidOperationException("bad state"));

        _form.Name = "ERP";
        await PressAsync(shell, "Create");

        Assert.Equal("bad state", (await Assert.ThrowsAsync<InvalidOperationException>(() => shown)).Message);
    });

    private Task RunAsync(Func<HeadlessShell, Task> test) => _session.RunAsync(test, TestContext.Current.CancellationToken);

    private Task<bool> Show(HeadlessShell shell, Func<Task<bool>> submit)
    {
        _form.Load(null);
        return new FormDialogService(shell.Get<IContentDialogService>(), new DialogViewFactory()).ShowAsync(_form, "New project", "Create", submit);
    }

    private static string? FocusedField(HeadlessShell shell)
        => (shell.Window.FocusManager?.GetFocusedElement() as TextEditor)?.Title;

    private static async Task PressAsync(HeadlessShell shell, string text)
    {
        Button button = await shell.FindAsync<Button>(candidate => IsShown(candidate, text) && candidate.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static bool IsShown(Button button, string text)
        => button.IsEffectivelyVisible && (button.Content as string == text || button.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == text));
}
