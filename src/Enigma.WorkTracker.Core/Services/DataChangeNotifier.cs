using System;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Default <see cref="IDataChangeNotifier"/>.</summary>
public sealed class DataChangeNotifier : IDataChangeNotifier
{
    public event EventHandler<DataChangedEventArgs>? Changed;

    public void Notify(DataEntityKind entity, DataChangeKind change, Guid id)
        => Changed?.Invoke(this, new DataChangedEventArgs(entity, change, id));
}
