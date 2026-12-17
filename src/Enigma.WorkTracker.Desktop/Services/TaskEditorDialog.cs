using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Enigma.WorkTracker.Desktop.Views.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="ITaskEditorDialog"/> over the window's <see cref="ContentDialog"/>.</summary>
public sealed class TaskEditorDialog : ITaskEditorDialog
{
    private readonly IContentDialogService _dialogs;
    private readonly ITaskService _tasks;
    private readonly IServiceProvider _services;
    private readonly IUserFeedback _feedback;

    public TaskEditorDialog(IContentDialogService dialogs, ITaskService tasks, IServiceProvider services, IUserFeedback feedback)
    {
        _dialogs = dialogs;
        _tasks = tasks;
        _services = services;
        _feedback = feedback;
    }

    public async Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        try
        {
            TaskEditorViewModel editor = await CreateEditorAsync(null, topicId, cancellationToken);
            TaskEditorView view = CreateView(editor);
            while (await ShowAsync(editor, view, "New task", "Create", secondaryButtonText: null) == DialogResult.Primary)
            {
                try
                {
                    await _tasks.CreateAsync(editor.ToDraft(), cancellationToken);
                    return true;
                }
                catch (DomainValidationException exception)
                {
                    // The dialog always closes on its primary button: it opens again with the values and the reason.
                    editor.Error = exception.Message;
                }
            }

            return false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The task could not be created: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> ShowEditAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        try
        {
            TaskItem? task = await _tasks.GetAsync(taskId, cancellationToken);
            if (task is null)
            {
                _feedback.Error("The task no longer exists.");
                return false;
            }

            TaskEditorViewModel editor = await CreateEditorAsync(task, task.TopicId, cancellationToken);
            TaskEditorView view = CreateView(editor);
            while (true)
            {
                DialogResult result = await ShowAsync(editor, view, "Edit task", "Save", secondaryButtonText: "Delete");
                if (result == DialogResult.Primary)
                {
                    try
                    {
                        await _tasks.UpdateAsync(taskId, editor.ToDraft(), cancellationToken);
                        return true;
                    }
                    catch (DomainValidationException exception)
                    {
                        editor.Error = exception.Message;
                        continue;
                    }
                }

                if (result == DialogResult.Secondary && await _feedback.ConfirmAsync("Delete task", $"Delete task \"{task.Title}\"? This cannot be undone.", "Delete"))
                {
                    await _tasks.DeleteAsync(taskId, cancellationToken);
                    return true;
                }

                return false;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The task could not be saved: {exception.Message}", exception);
            return false;
        }
    }

    private async Task<TaskEditorViewModel> CreateEditorAsync(TaskItem? existing, Guid topicId, CancellationToken cancellationToken)
    {
        TaskEditorViewModel editor = _services.GetRequiredService<TaskEditorViewModel>();
        await editor.InitializeAsync(existing, topicId, cancellationToken);
        return editor;
    }

    private TaskEditorView CreateView(TaskEditorViewModel editor)
    {
        TaskEditorView view = _services.GetRequiredService<TaskEditorView>();
        view.DataContext = editor;
        return view;
    }

    private async Task<DialogResult> ShowAsync(TaskEditorViewModel editor, TaskEditorView view, string title, string primaryButtonText, string? secondaryButtonText)
    {
        ContentDialog? host = null;

        void OnEditorChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null && e.PropertyName == nameof(TaskEditorViewModel.IsValid))
            {
                host.IsPrimaryButtonEnabled = editor.IsValid;
            }
        }

        editor.PropertyChanged += OnEditorChanged;
        try
        {
            // Only the content and the buttons are configured: the size bounds are set once on the host.
            return await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = title;
                dialog.Content = view;
                dialog.PrimaryButtonText = primaryButtonText;
                dialog.SecondaryButtonText = secondaryButtonText;
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = editor.IsValid;
            });
        }
        finally
        {
            editor.PropertyChanged -= OnEditorChanged;
        }
    }
}
