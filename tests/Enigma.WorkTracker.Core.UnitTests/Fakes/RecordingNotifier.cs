using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>A <see cref="DataChangeNotifier"/> that records every notification.</summary>
public sealed class RecordingNotifier : IDataChangeNotifier
{
    private readonly DataChangeNotifier _inner = new();
    private readonly List<(DataEntityKind Entity, DataChangeKind Change, Guid Id)> _events = [];

    public event EventHandler<DataChangedEventArgs>? Changed
    {
        add => _inner.Changed += value;
        remove => _inner.Changed -= value;
    }

    public IReadOnlyList<(DataEntityKind Entity, DataChangeKind Change, Guid Id)> Events
    {
        get
        {
            lock (_events)
            {
                return [.. _events];
            }
        }
    }

    public void Notify(DataEntityKind entity, DataChangeKind change, Guid id)
    {
        lock (_events)
        {
            _events.Add((entity, change, id));
        }

        _inner.Notify(entity, change, id);
    }

    public void Clear()
    {
        lock (_events)
        {
            _events.Clear();
        }
    }
}
