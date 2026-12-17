using System;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>The kind of entity a change notification is about.</summary>
public enum DataEntityKind
{
    Project,
    Topic,
    Task,
    FollowUp,
}

/// <summary>What happened to the entity.</summary>
public enum DataChangeKind
{
    Created,
    Updated,
    Deleted,
}

/// <summary>One change of one entity.</summary>
public sealed class DataChangedEventArgs : EventArgs
{
    public DataChangedEventArgs(DataEntityKind entity, DataChangeKind change, Guid id)
    {
        Entity = entity;
        Change = change;
        Id = id;
    }

    public DataEntityKind Entity { get; }

    public DataChangeKind Change { get; }

    public Guid Id { get; }
}

/// <summary>
/// Publishes data changes made through the services. The event is raised on the caller's thread;
/// subscribers marshal to their own.
/// </summary>
public interface IDataChangeNotifier
{
    event EventHandler<DataChangedEventArgs>? Changed;

    void Notify(DataEntityKind entity, DataChangeKind change, Guid id);
}

/// <summary>Default <see cref="IDataChangeNotifier"/>.</summary>
public sealed class DataChangeNotifier : IDataChangeNotifier
{
    public event EventHandler<DataChangedEventArgs>? Changed;

    public void Notify(DataEntityKind entity, DataChangeKind change, Guid id)
        => Changed?.Invoke(this, new DataChangedEventArgs(entity, change, id));
}
