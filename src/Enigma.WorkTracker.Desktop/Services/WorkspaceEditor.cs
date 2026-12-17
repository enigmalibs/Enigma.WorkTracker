using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Enigma.WorkTracker.Desktop.Views.Projects;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IWorkspaceEditor"/> over the window's <see cref="ContentDialog"/>.</summary>
public sealed class WorkspaceEditor : IWorkspaceEditor
{
    private readonly IContentDialogService _dialogs;
    private readonly IProjectService _projects;
    private readonly ITopicService _topics;
    private readonly IUserFeedback _feedback;

    public WorkspaceEditor(IContentDialogService dialogs, IProjectService projects, ITopicService topics, IUserFeedback feedback)
    {
        _dialogs = dialogs;
        _projects = projects;
        _topics = topics;
        _feedback = feedback;
    }

    public async Task<Guid?> CreateProjectAsync()
    {
        try
        {
            ProjectEditorViewModel form = new();
            form.Load(null);
            return await RunEditorAsync(
                form,
                new ProjectEditorView { DataContext = form },
                "New project",
                "Create",
                async () => (await _projects.CreateAsync(form.ToDraft(isArchived: false))).Id);
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be created: {exception.Message}", exception);
            return null;
        }
    }

    public async Task<bool> EditProjectAsync(Guid projectId)
    {
        try
        {
            if (await _projects.GetAsync(projectId) is not { } project)
            {
                _feedback.Error("The project no longer exists.");
                return false;
            }

            ProjectEditorViewModel form = new();
            form.Load(project);
            Guid? saved = await RunEditorAsync(
                form,
                new ProjectEditorView { DataContext = form },
                "Edit project",
                "Save",
                async () => (await _projects.UpdateAsync(projectId, form.ToDraft(project.IsArchived))).Id);
            return saved is not null;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be saved: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> SetProjectArchivedAsync(Guid projectId, bool isArchived)
    {
        try
        {
            if (await _projects.GetAsync(projectId) is not { } project)
            {
                _feedback.Error("The project no longer exists.");
                return false;
            }

            await _projects.UpdateAsync(projectId, new ProjectDraft { Name = project.Name, Description = project.Description, IsArchived = isArchived });
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be {(isArchived ? "archived" : "unarchived")}: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> MoveProjectAsync(Guid projectId, int offset)
    {
        try
        {
            await _projects.MoveAsync(projectId, offset);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be moved: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> DeleteProjectAsync(ProjectOverview project)
    {
        ArgumentNullException.ThrowIfNull(project);
        try
        {
            string goesWith = GoesWith(
                project.Topics.Count,
                project.Topics.Sum(topic => topic.OpenTasks + topic.ClosedTasks),
                project.Topics.Sum(topic => topic.FollowUps));
            if (!await _feedback.ConfirmAsync("Delete project", $"Delete project \"{project.Project.Name}\"?{goesWith} This cannot be undone.", "Delete"))
            {
                return false;
            }

            await _projects.DeleteAsync(project.Project.Id);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be deleted: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<Guid?> CreateTopicAsync(Guid projectId)
    {
        try
        {
            TopicEditorViewModel form = new();
            form.Load(await _projects.GetAllAsync(includeArchived: true), null, projectId);
            return await RunEditorAsync(
                form,
                new TopicEditorView { DataContext = form },
                "New topic",
                "Create",
                async () => (await _topics.CreateAsync(form.ToDraft(isArchived: false))).Id);
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be created: {exception.Message}", exception);
            return null;
        }
    }

    public async Task<bool> EditTopicAsync(Guid topicId)
    {
        try
        {
            if (await _topics.GetAsync(topicId) is not { } topic)
            {
                _feedback.Error("The topic no longer exists.");
                return false;
            }

            TopicEditorViewModel form = new();
            form.Load(await _projects.GetAllAsync(includeArchived: true), topic, topic.ProjectId);
            Guid? saved = await RunEditorAsync(
                form,
                new TopicEditorView { DataContext = form },
                "Edit topic",
                "Save",
                async () => (await _topics.UpdateAsync(topicId, form.ToDraft(topic.IsArchived))).Id);
            return saved is not null;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be saved: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> SetTopicArchivedAsync(Guid topicId, bool isArchived)
    {
        try
        {
            if (await _topics.GetAsync(topicId) is not { } topic)
            {
                _feedback.Error("The topic no longer exists.");
                return false;
            }

            await _topics.UpdateAsync(
                topicId,
                new TopicDraft { ProjectId = topic.ProjectId, Name = topic.Name, Description = topic.Description, IsArchived = isArchived });
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be {(isArchived ? "archived" : "unarchived")}: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> MoveTopicAsync(Guid topicId, int offset)
    {
        try
        {
            await _topics.MoveAsync(topicId, offset);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be moved: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> DeleteTopicAsync(TopicOverview topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        try
        {
            string goesWith = GoesWith(0, topic.OpenTasks + topic.ClosedTasks, topic.FollowUps);
            if (!await _feedback.ConfirmAsync("Delete topic", $"Delete topic \"{topic.Topic.Name}\"?{goesWith} This cannot be undone.", "Delete"))
            {
                return false;
            }

            await _topics.DeleteAsync(topic.Topic.Id);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be deleted: {exception.Message}", exception);
            return false;
        }
    }

    /// <summary>The refusals and failures the services report; anything else is a bug and is not hidden.</summary>
    private static bool IsReported(Exception exception)
        => exception is DomainValidationException or KeyNotFoundException or StorageException;

    /// <summary>" Its 3 topics, 12 tasks and 5 follow-ups are deleted too.", leaving out the zero counts.</summary>
    private static string GoesWith(int topics, int tasks, int followUps)
    {
        (int Count, string Noun)[] counts = [.. new[] { (topics, "topic"), (tasks, "task"), (followUps, "follow-up") }.Where(c => c.Item1 > 0)];
        if (counts.Length == 0)
        {
            return string.Empty;
        }

        string[] parts = [.. counts.Select(c => string.Create(CultureInfo.CurrentCulture, $"{c.Count} {c.Noun}{(c.Count == 1 ? string.Empty : "s")}"))];
        string list = parts.Length == 1 ? parts[0] : $"{string.Join(", ", parts[..^1])} and {parts[^1]}";
        string verb = counts is [(1, _)] ? "is" : "are";
        return $" Its {list} {verb} deleted too.";
    }

    /// <summary>
    /// Shows the form until it is saved or dismissed. The dialog always closes on its primary button, so a
    /// refused save opens it again with the typed values and the service's message.
    /// </summary>
    private async Task<Guid?> RunEditorAsync(NamedEditorViewModel form, Control view, string title, string primaryButtonText, Func<Task<Guid>> save)
    {
        while (true)
        {
            if (await ShowAsync(form, view, title, primaryButtonText) != DialogResult.Primary)
            {
                return null;
            }

            try
            {
                return await save();
            }
            catch (DomainValidationException exception)
            {
                form.Error = exception.Message;
            }
        }
    }

    private async Task<DialogResult> ShowAsync(NamedEditorViewModel form, Control view, string title, string primaryButtonText)
    {
        ContentDialog? host = null;

        void OnFormChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null && e.PropertyName == nameof(NamedEditorViewModel.IsValid))
            {
                host.IsPrimaryButtonEnabled = form.IsValid;
            }
        }

        form.PropertyChanged += OnFormChanged;
        try
        {
            // Only the content and the buttons are configured: the size bounds are set once on the host.
            return await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = title;
                dialog.Content = view;
                dialog.PrimaryButtonText = primaryButtonText;
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = form.IsValid;
            });
        }
        finally
        {
            form.PropertyChanged -= OnFormChanged;
        }
    }
}
