using System;
using System.Collections.Generic;
using System.IO;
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
/// rewrites the file atomically (temporary file, then move); a failed write rolls the in-memory change
/// back. One semaphore guards reads and writes.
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

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return [.. RequireItems().Values];
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return RequireItems().GetValueOrDefault(id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task InsertAsync(T item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> items = RequireItems();
            Guid id = _idOf(item);
            if (!items.TryAdd(id, item))
            {
                throw new StorageException($"An item with the id {id:D} already exists in {_filePath}.");
            }

            try
            {
                await WriteAsync(items).ConfigureAwait(false);
            }
            catch
            {
                items.Remove(id);
                throw;
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> items = RequireItems();
            Guid id = _idOf(item);
            if (!items.TryGetValue(id, out T? previous))
            {
                return false;
            }

            items[id] = item;
            try
            {
                await WriteAsync(items).ConfigureAwait(false);
            }
            catch
            {
                items[id] = previous;
                throw;
            }

            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> items = RequireItems();
            int index = items.IndexOf(id);
            if (index < 0)
            {
                return false;
            }

            T previous = items.GetAt(index).Value;
            items.RemoveAt(index);
            try
            {
                await WriteAsync(items).ConfigureAwait(false);
            }
            catch
            {
                items.Insert(index, id, previous);
                throw;
            }

            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Removes every item matching <paramref name="predicate"/> with one write; returns how many were removed.
    /// With no match nothing is written. A failed write puts every removed item back at its position.
    /// </summary>
    public async Task<int> DeleteWhereAsync(Func<T, bool> predicate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            OrderedDictionary<Guid, T> items = RequireItems();
            List<(int Index, Guid Id, T Item)> removed = [];
            for (int index = 0; index < items.Count; index++)
            {
                KeyValuePair<Guid, T> entry = items.GetAt(index);
                if (predicate(entry.Value))
                {
                    removed.Add((index, entry.Key, entry.Value));
                }
            }

            if (removed.Count == 0)
            {
                return 0;
            }

            for (int i = removed.Count - 1; i >= 0; i--)
            {
                items.RemoveAt(removed[i].Index);
            }

            try
            {
                await WriteAsync(items).ConfigureAwait(false);
            }
            catch
            {
                // Ascending original indexes: each insert lands where the item was before the removal.
                foreach ((int index, Guid id, T item) in removed)
                {
                    items.Insert(index, id, item);
                }

                throw;
            }

            return removed.Count;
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
            await using FileStream stream = new(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            envelope = await JsonSerializer.DeserializeAsync<JsonEnvelope<T>>(stream, JsonWorkTrackerStore.SerializerOptions, cancellationToken).ConfigureAwait(false);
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
        string tmp = _filePath + ".tmp";
        try
        {
            JsonEnvelope<T> envelope = new() { SchemaVersion = CurrentSchemaVersion, Items = [.. items.Values] };
            await using (FileStream stream = new(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, envelope, JsonWorkTrackerStore.SerializerOptions, CancellationToken.None).ConfigureAwait(false);
            }

            File.Move(tmp, _filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            TryDelete(tmp);
            throw new StorageException($"The file {_filePath} could not be written: {exception.Message}", exception);
        }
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
}
