using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>
/// Checks exchanged data against the rules the services keep: field limits, defined enum values, unique names
/// and ids, and a closed tree (every topic's project, every task's and follow-up's topic is in the data).
/// </summary>
internal static class ExchangeValidator
{
    private const string EmptyItem = "The data holds an empty item.";

    /// <summary>
    /// Lists every broken rule, as <c>Kind "name": message</c>; empty when the data is valid. Never throws:
    /// data read from a file may hold <see langword="null"/> anywhere.
    /// </summary>
    public static IReadOnlyList<string> Validate(WorkspaceData data)
    {
        List<string> errors = [];
        HashSet<Guid> seenIds = [];
        HashSet<Guid> projectIds = [];
        HashSet<Guid> topicIds = [];

        List<string> projectNames = [];
        foreach (Project? project in data?.Projects ?? [])
        {
            if (project is null)
            {
                errors.Add(EmptyItem);
                continue;
            }

            Reporter report = new(errors, "Project", project.Name, project.Id);
            CheckId(report, project.Id, seenIds);
            CheckName(report, project.Name, project.Description);
            if (!string.IsNullOrWhiteSpace(project.Name)
                && projectNames.Contains(project.Name, StringComparer.OrdinalIgnoreCase))
            {
                report.Add("another project has this name.");
            }

            projectNames.Add(project.Name ?? string.Empty);
            projectIds.Add(project.Id);
        }

        List<(Guid ProjectId, string Name)> topicNames = [];
        foreach (Topic? topic in data?.Topics ?? [])
        {
            if (topic is null)
            {
                errors.Add(EmptyItem);
                continue;
            }

            Reporter report = new(errors, "Topic", topic.Name, topic.Id);
            CheckId(report, topic.Id, seenIds);
            CheckName(report, topic.Name, topic.Description);
            if (!projectIds.Contains(topic.ProjectId))
            {
                report.Add("its project is missing.");
            }

            if (!string.IsNullOrWhiteSpace(topic.Name)
                && topicNames.Any(t => t.ProjectId == topic.ProjectId && string.Equals(t.Name, topic.Name, StringComparison.OrdinalIgnoreCase)))
            {
                report.Add("another topic of its project has this name.");
            }

            topicNames.Add((topic.ProjectId, topic.Name ?? string.Empty));
            topicIds.Add(topic.Id);
        }

        foreach (TaskItem? task in data?.Tasks ?? [])
        {
            if (task is null)
            {
                errors.Add(EmptyItem);
                continue;
            }

            Reporter report = new(errors, "Task", task.Title, task.Id);
            CheckId(report, task.Id, seenIds);
            report.RequireLength("the title", task.Title, DomainLimits.TitleMaxLength, required: true);
            report.RequireLength("the description", task.Description, DomainLimits.DescriptionMaxLength, required: false);
            report.RequireLength("the requester", task.Requester, DomainLimits.RequesterMaxLength, required: false);
            CheckDefined(report, task.Status, "status");
            CheckDefined(report, task.Priority, "priority");
            CheckDefined(report, task.Kind, "kind");
            if (!TagsAreValid(task.Tags))
            {
                report.Add("its tags are not valid.");
            }

            if (!topicIds.Contains(task.TopicId))
            {
                report.Add("its topic is missing.");
            }
        }

        foreach (FollowUp? followUp in data?.FollowUps ?? [])
        {
            if (followUp is null)
            {
                errors.Add(EmptyItem);
                continue;
            }

            Reporter report = new(errors, "Follow-up", followUp.Title, followUp.Id);
            CheckId(report, followUp.Id, seenIds);
            report.RequireLength("the title", followUp.Title, DomainLimits.TitleMaxLength, required: true);
            report.RequireLength("the description", followUp.Description, DomainLimits.FollowUpDescriptionMaxLength, required: false);
            CheckDefined(report, followUp.Precision, "precision");
            CheckDefined(report, followUp.Kind, "kind");
            if (followUp.OccurredAt.Year is < DomainLimits.MinFollowUpYear or > DomainLimits.MaxFollowUpYear)
            {
                report.Add("the date is out of range.");
            }

            if (!topicIds.Contains(followUp.TopicId))
            {
                report.Add("its topic is missing.");
            }
        }

        return errors;
    }

    private static void CheckId(Reporter report, Guid id, HashSet<Guid> seenIds)
    {
        if (id == Guid.Empty)
        {
            report.Add("the id is missing.");
        }
        else if (!seenIds.Add(id))
        {
            report.Add("its id is used twice.");
        }
    }

    private static void CheckName(Reporter report, string? name, string? description)
    {
        report.RequireLength("the name", name, DomainLimits.NameMaxLength, required: true);
        report.RequireLength("the description", description, DomainLimits.DescriptionMaxLength, required: false);
    }

    private static void CheckDefined<TEnum>(Reporter report, TEnum value, string label)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            report.Add($"the {label} is not valid.");
        }
    }

    // Valid tags are the ones the services would store: normalizing them changes nothing and reports nothing.
    private static bool TagsAreValid(IReadOnlyList<string>? tags)
    {
        if (tags is null)
        {
            return false;
        }

        List<string> errors = [];
        IReadOnlyList<string> normalized = DomainRules.NormalizeTags(tags, errors);
        return errors.Count == 0 && normalized.SequenceEqual(tags, StringComparer.Ordinal);
    }

    /// <summary>Adds an item's errors, each prefixed with its kind and its name, or its id when the name is blank.</summary>
    private readonly struct Reporter(List<string> errors, string kind, string? name, Guid id)
    {
        private readonly string _prefix = $"{kind} \"{(string.IsNullOrWhiteSpace(name) ? id.ToString("D") : name)}\": ";

        public void Add(string message) => errors.Add(_prefix + message);

        public void RequireLength(string label, string? value, int max, bool required)
        {
            List<string> found = [];
            DomainRules.RequireLength(found, label, string.IsNullOrWhiteSpace(value) ? null : value, max, required);
            foreach (string message in found)
            {
                Add(message);
            }
        }
    }
}
