using System;

namespace Enigma.WorkTracker.Core.Services;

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
