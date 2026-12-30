using System;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>
/// Publishes data changes made through the services. The event is raised on the caller's thread;
/// subscribers marshal to their own.
/// </summary>
public interface IDataChangeNotifier
{
    event EventHandler<DataChangedEventArgs>? Changed;

    void Notify(DataEntityKind entity, DataChangeKind change, Guid id);
}
