using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Storage.Json;

/// <summary>The on-disk shape of a collection file.</summary>
internal sealed class JsonEnvelope<T>
{
    public int SchemaVersion { get; set; }

    public List<T>? Items { get; set; }
}

/// <summary>
/// One entity collection kept in memory and persisted as a whole to one JSON file. Every mutation
/// rewrites the file atomically (temporary file, then move) before it shows in memory, so a failed write
/// changes nothing. One semaphore guards reads and writes.
/// </summary>
internal class JsonFileCollection<T> : IRepository<T>
    where T : class
{
    public const int CurrentSchemaVersion = 1;

    private readonly string _filePath;
    private readonly Func<T, Guid> _idOf;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private OrderedDictionary<Guid, T>? _items;

    protected JsonFileCollection(string filePath, Func<T, Guid> idOf, ILogger logger)
    {
        _filePath = filePath;
        _idOf = idOf;
        _logger = logger;
    }

    public string FilePath => _filePath;

    private string TemporaryPath => _filePath + ".tmp";

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_items is not null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath) ?? ".");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new StorageException($"The data directory for {_filePath} could not be created: {exception.Message}", exception);
            }

            _items = await LoadAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogDebug("Loaded {Count} items from {File}.", _items.Count, _filePath);
        }
        finally
        {
            _lock.Release();
        }
    }

    public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => ReadAsync<IReadOnlyList<T>>(items => [.. items.Values], cancellationToken);

    public Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => ReadAsync(items => items.GetValueOrDefault(id), cancellationToken);

    public Task InsertAsync(T item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        return InsertManyAsync([item], cancellationToken);
    }

    public async Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        Guid id = _idOf(item);
        return await ChangeAsync(
            items =>
            {
                if (!items.ContainsKey(id))
                {
                    return 0;
                }

                items[id] = item;
                return 1;
            },
            cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await ChangeAsync(items => items.Remove(id) ? 1 : 0, cancellationToken).ConfigureAwait(false) > 0;

    public Task InsertManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        return ChangeAsync(
            stored =>
            {
                Add(stored, items);
                return items.Count;
            },
            cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        HashSet<Guid> inserted = [];
        await ChangeAsync(
            stored =>
            {
                foreach (T item in items)
                {
                    Guid id = _idOf(item);
                    if (stored.TryAdd(id, item))
                    {
                        inserted.Add(id);
                    }
                    else
                    {
                        stored[id] = item;
                    }
                }

                return items.Count;
            },
            cancellationToken).ConfigureAwait(false);
        return inserted;
    }

    public async Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        HashSet<Guid> wanted = [.. ids];
        HashSet<Guid> deleted = [];
        await DeleteWhereAsync(item => wanted.Contains(_idOf(item)) && deleted.Add(_idOf(item)), cancellationToken).ConfigureAwait(false);
        return deleted;
    }

    /// <summary>
    /// Removes every item matching <paramref name="predicate"/>, asked once per item, with one write; returns how
    /// many were removed. With no match nothing is written.
    /// </summary>
    public Task<int> DeleteWhereAsync(Func<T, bool> predicate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return ChangeAsync(
            items =>
            {
                List<Guid> matching = [.. items.Where(entry => predicate(entry.Value)).Select(entry => entry.Key)];
                if (matching.Count == 0)
                {
                    return 0;
                }

                // Rebuilt, not removed one by one: each removal would shift every item after it.
                HashSet<Guid> removed = [.. matching];
                List<KeyValuePair<Guid, T>> kept = [.. items.Where(entry => !removed.Contains(entry.Key))];
                items.Clear();
                foreach ((Guid id, T item) in kept)
                {
                    items.Add(id, item);
                }

                return matching.Count;
            },
            cancellationToken);
    }

    /// <summary>
    /// The first half of an insert that spans collections: everything that can take time or run out of space. The
    /// other half is <see cref="IPendingChange.Commit"/>.
    /// </summary>
    public async Task<IPendingChange> PrepareInsertAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> previous = RequireItems();
            OrderedDictionary<Guid, T> changed = new(previous);
            Add(changed, items);
            await WriteTemporaryAsync(changed).ConfigureAwait(false);
            return new PendingChange(this, previous, changed);
        }
        catch
        {
            _lock.Release();
            throw;
        }
    }

    private void Add(OrderedDictionary<Guid, T> stored, IReadOnlyCollection<T> items)
    {
        foreach (T item in items)
        {
            Guid id = _idOf(item);
            if (!stored.TryAdd(id, item))
            {
                throw new StorageException($"An item with the id {id:D} already exists in {_filePath}.");
            }
        }
    }

    /// <summary>
    /// Applies <paramref name="change"/> to a copy of the items, writes the file once and only then keeps the copy:
    /// a change that throws, or a failed write, leaves the collection as it was. <paramref name="change"/> returns
    /// how many items it changed; with none, nothing is written.
    /// </summary>
    private async Task<int> ChangeAsync(Func<OrderedDictionary<Guid, T>, int> change, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> items = new(RequireItems());
            int changed = change(items);
            if (changed > 0)
            {
                await WriteAsync(items).ConfigureAwait(false);
                _items = items;
            }

            return changed;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>The items matching <paramref name="predicate"/>, in order.</summary>
    protected Task<IReadOnlyList<T>> GetWhereAsync(Func<T, bool> predicate, CancellationToken cancellationToken)
        => ReadAsync<IReadOnlyList<T>>(items => [.. items.Values.Where(predicate)], cancellationToken);

    /// <summary>Computes something from the items while none can change; <paramref name="read"/> must not return them lazily.</summary>
    protected async Task<TResult> ReadAsync<TResult>(Func<OrderedDictionary<Guid, T>, TResult> read, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return read(RequireItems());
        }
        finally
        {
            _lock.Release();
        }
    }

    private OrderedDictionary<Guid, T> RequireItems()
        => _items ?? throw new InvalidOperationException("The store has not been initialized. Call InitializeAsync first.");

    private async Task<OrderedDictionary<Guid, T>> LoadAsync(CancellationToken cancellationToken)
    {
        OrderedDictionary<Guid, T> items = [];
        if (!File.Exists(_filePath))
        {
            return items;
        }

        JsonEnvelope<T>? envelope;
        try
        {
            FileStream stream = new(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                envelope = await JsonSerializer.DeserializeAsync<JsonEnvelope<T>>(stream, JsonWorkTrackerStore.SerializerOptions, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (JsonException exception)
        {
            throw new StorageException($"The file {_filePath} is not valid: {exception.Message}", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"The file {_filePath} could not be read: {exception.Message}", exception);
        }

        if (envelope is null)
        {
            throw new StorageException($"The file {_filePath} is empty.");
        }

        if (envelope.SchemaVersion > CurrentSchemaVersion)
        {
            throw new StorageException($"The file {_filePath} was created by a newer version of {ProductInformation.DisplayName} (schema version {envelope.SchemaVersion}).");
        }

        if (envelope.SchemaVersion < 1)
        {
            throw new StorageException($"The file {_filePath} has no valid schema version.");
        }

        foreach (T? item in envelope.Items ?? [])
        {
            if (item is null)
            {
                throw new StorageException($"The file {_filePath} contains an empty item.");
            }

            Guid id = _idOf(item);
            if (!items.TryAdd(id, item))
            {
                throw new StorageException($"The file {_filePath} contains the id {id:D} twice.");
            }
        }

        return items;
    }

    // Not cancellable once started: a half-applied write would leave memory and disk out of step.
    private async Task WriteAsync(OrderedDictionary<Guid, T> items)
    {
        await WriteTemporaryAsync(items).ConfigureAwait(false);
        ReplaceFile();
    }

    private async Task WriteTemporaryAsync(OrderedDictionary<Guid, T> items)
    {
        try
        {
            JsonEnvelope<T> envelope = new() { SchemaVersion = CurrentSchemaVersion, Items = [.. items.Values] };
            FileStream stream = new(TemporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, envelope, JsonWorkTrackerStore.SerializerOptions, CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw NotWritten(exception);
        }
    }

    private void ReplaceFile()
    {
        try
        {
            File.Move(TemporaryPath, _filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw NotWritten(exception);
        }
    }

    private StorageException NotWritten(Exception exception)
    {
        TryDelete(TemporaryPath);
        return new StorageException($"The file {_filePath} could not be written: {exception.Message}", exception);
    }

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogDebug(exception, "The temporary file {File} could not be removed.", path);
        }
    }

    private sealed class PendingChange(JsonFileCollection<T> collection, OrderedDictionary<Guid, T> previous, OrderedDictionary<Guid, T> changed) : IPendingChange
    {
        private bool _isCommitted;

        public void Commit()
        {
            collection.ReplaceFile();
            collection._items = changed;
            _isCommitted = true;
        }

        public async Task UndoAsync()
        {
            if (!_isCommitted)
            {
                return;
            }

            _isCommitted = false;
            collection._items = previous;
            try
            {
                await collection.WriteAsync(previous).ConfigureAwait(false);
            }
            catch (StorageException exception)
            {
                // The failure being undone is the one to report.
                collection._logger.LogError(exception, "{File} could not be put back as it was.", collection._filePath);
            }
        }

        public void Dispose()
        {
            collection.TryDelete(collection.TemporaryPath);
            collection._lock.Release();
        }
    }
}
