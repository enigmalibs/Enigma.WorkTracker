using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IWorkspaceEditor"/> over the project and topic forms.</summary>
public sealed class WorkspaceEditor : IWorkspaceEditor
{
    private readonly IFormDialogService _dialogs;
    private readonly IProjectService _projects;
    private readonly ITopicService _topics;
    private readonly IUserFeedback _feedback;

    public WorkspaceEditor(IFormDialogService dialogs, IProjectService projects, ITopicService topics, IUserFeedback feedback)
    {
        _dialogs = dialogs;
        _projects = projects;
        _topics = topics;
        _feedback = feedback;
    }

    public async Task<Guid?> CreateProjectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            ProjectEditorViewModel form = new();
            form.Load(null);
            Guid? created = null;
            await _dialogs.ShowAsync(
                form,
                "New project",
                "Create",
                async () =>
                {
                    created = (await _projects.CreateAsync(form.ToDraft(isArchived: false), cancellationToken)).Id;
                    return true;
                },
                cancellationToken);
            return created;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The project could not be created", exception);
            return null;
        }
    }

    public async Task<bool> EditProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _projects.GetAsync(projectId, cancellationToken) is not { } project)
            {
                _feedback.Error("The project no longer exists.");
                return false;
            }

            ProjectEditorViewModel form = new();
            form.Load(project);
            return await _dialogs.ShowAsync(
                form,
                "Edit project",
                "Save",
                async () =>
                {
                    await _projects.UpdateAsync(projectId, form.ToDraft(project.IsArchived), cancellationToken);
                    return true;
                },
                cancellationToken);
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The project could not be saved", exception);
            return false;
        }
    }

    public async Task<bool> SetProjectArchivedAsync(Guid projectId, bool isArchived, CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _projects.GetAsync(projectId, cancellationToken) is not { } project)
            {
                _feedback.Error("The project no longer exists.");
                return false;
            }

            await _projects.UpdateAsync(projectId, new ProjectDraft { Name = project.Name, Description = project.Description, IsArchived = isArchived }, cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The project could not be {(isArchived ? "archived" : "unarchived")}", exception);
            return false;
        }
    }

    public async Task<bool> MoveProjectAsync(Guid projectId, int offset, CancellationToken cancellationToken = default)
    {
        try
        {
            await _projects.MoveAsync(projectId, offset, cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The project could not be moved", exception);
            return false;
        }
    }

    public async Task<bool> DeleteProjectAsync(ProjectOverview project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        try
        {
            string goesWith = GoesWith(
                project.Topics.Count,
                project.Topics.Sum(topic => topic.OpenTasks + topic.ClosedTasks),
                project.Topics.Sum(topic => topic.FollowUps));
            if (!await _feedback.ConfirmAsync("Delete project", $"Delete project \"{project.Project.Name}\"?{goesWith} This cannot be undone.", "Delete", cancellationToken))
            {
                return false;
            }

            await _projects.DeleteAsync(project.Project.Id, cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The project could not be deleted", exception);
            return false;
        }
    }

    public async Task<Guid?> CreateTopicAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            TopicEditorViewModel form = new();
            form.Load(await _projects.GetAllAsync(includeArchived: true, cancellationToken), null, projectId);
            Guid? created = null;
            await _dialogs.ShowAsync(
                form,
                "New topic",
                "Create",
                async () =>
                {
                    created = (await _topics.CreateAsync(form.ToDraft(isArchived: false), cancellationToken)).Id;
                    return true;
                },
                cancellationToken);
            return created;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The topic could not be created", exception);
            return null;
        }
    }

    public async Task<bool> EditTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _topics.GetAsync(topicId, cancellationToken) is not { } topic)
            {
                _feedback.Error("The topic no longer exists.");
                return false;
            }

            TopicEditorViewModel form = new();
            form.Load(await _projects.GetAllAsync(includeArchived: true, cancellationToken), topic, topic.ProjectId);
            return await _dialogs.ShowAsync(
                form,
                "Edit topic",
                "Save",
                async () =>
                {
                    await _topics.UpdateAsync(topicId, form.ToDraft(topic.IsArchived), cancellationToken);
                    return true;
                },
                cancellationToken);
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The topic could not be saved", exception);
            return false;
        }
    }

    public async Task<bool> SetTopicArchivedAsync(Guid topicId, bool isArchived, CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _topics.GetAsync(topicId, cancellationToken) is not { } topic)
            {
                _feedback.Error("The topic no longer exists.");
                return false;
            }

            await _topics.UpdateAsync(
                topicId,
                new TopicDraft { ProjectId = topic.ProjectId, Name = topic.Name, Description = topic.Description, IsArchived = isArchived },
                cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error($"The topic could not be {(isArchived ? "archived" : "unarchived")}", exception);
            return false;
        }
    }

    public async Task<bool> MoveTopicAsync(Guid topicId, int offset, CancellationToken cancellationToken = default)
    {
        try
        {
            await _topics.MoveAsync(topicId, offset, cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The topic could not be moved", exception);
            return false;
        }
    }

    public async Task<bool> DeleteTopicAsync(TopicOverview topic, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(topic);
        try
        {
            string goesWith = GoesWith(0, topic.OpenTasks + topic.ClosedTasks, topic.FollowUps);
            if (!await _feedback.ConfirmAsync("Delete topic", $"Delete topic \"{topic.Topic.Name}\"?{goesWith} This cannot be undone.", "Delete", cancellationToken))
            {
                return false;
            }

            await _topics.DeleteAsync(topic.Topic.Id, cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsReported(exception))
        {
            _feedback.Error("The topic could not be deleted", exception);
            return false;
        }
    }

    /// <summary>The refusals and failures the services report; anything else is a bug and is not hidden.</summary>
    private static bool IsReported(Exception exception)
        => exception is DomainValidationException or KeyNotFoundException or StorageException;

    /// <summary>" Its 3 topics, 12 tasks and 5 follow-ups are deleted too.", leaving out the zero counts.</summary>
    private static string GoesWith(int topics, int tasks, int followUps)
    {
        int total = topics + tasks + followUps;
        return total == 0
            ? string.Empty
            : $" Its {Quantity.List([(topics, "topic"), (tasks, "task"), (followUps, "follow-up")])} {(total == 1 ? "is" : "are")} deleted too.";
    }
}
