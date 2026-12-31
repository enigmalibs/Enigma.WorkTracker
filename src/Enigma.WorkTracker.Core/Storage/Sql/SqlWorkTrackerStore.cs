using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// <see cref="IWorkTrackerStore"/> over a SQL database through Dapper. Each repository call opens its own
/// connection and disposes it: see <see cref="SqlRepository{TRow, T}"/>. Lists come back in creation order
/// (<c>created_at</c>, then <c>id</c>), the same on every engine.
/// </summary>
public sealed class SqlWorkTrackerStore : IWorkTrackerStore
{
    private readonly SqlDialect _dialect;
    private readonly string _connectionString;
    private readonly ILogger<SqlWorkTrackerStore> _logger;
    private readonly SqlProjectRepository _projects;
    private readonly SqlTopicRepository _topics;
    private readonly SqlTaskRepository _tasks;
    private readonly SqlFollowUpRepository _followUps;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;

    public SqlWorkTrackerStore(SqlDialect dialect, string connectionString, ILogger<SqlWorkTrackerStore> logger)
    {
        ArgumentNullException.ThrowIfNull(dialect);
        ArgumentNullException.ThrowIfNull(connectionString);

        _dialect = dialect;
        _connectionString = connectionString;
        _logger = logger;
        _projects = new SqlProjectRepository(this);
        _topics = new SqlTopicRepository(this);
        _tasks = new SqlTaskRepository(this);
        _followUps = new SqlFollowUpRepository(this);
    }

    /// <summary>The engine this store talks to.</summary>
    public SqlDialect Dialect => _dialect;

    public IProjectRepository Projects => _projects;

    public ITopicRepository Topics => _topics;

    public ITaskRepository Tasks => _tasks;

    public IFollowUpRepository FollowUps => _followUps;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _initializeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            int version = await RunAsync(
                connection => new SchemaMigrator(_dialect, _logger).MigrateAsync(connection, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("The {Provider} database schema is at version {Version}.", _dialect.Name, version);
            _initialized = true;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    public async Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        await RunInTransactionAsync(async (connection, transaction) =>
        {
            await _projects.InsertManyAsync(connection, transaction, data.Projects, cancellationToken).ConfigureAwait(false);
            await _topics.InsertManyAsync(connection, transaction, data.Topics, cancellationToken).ConfigureAwait(false);
            await _tasks.InsertManyAsync(connection, transaction, data.Tasks, cancellationToken).ConfigureAwait(false);
            await _followUps.InsertManyAsync(connection, transaction, data.FollowUps, cancellationToken).ConfigureAwait(false);
            return data.Count;
        }, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            _dialect.ClearPool(_connectionString);
        }
        catch (ArgumentException exception)
        {
            // A connection string the provider cannot parse never opened a pooled connection.
            _logger.LogDebug(exception, "The {Provider} connection pool was not cleared.", _dialect.Name);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>Opens a connection, runs <paramref name="action"/>, and wraps database failures.</summary>
    internal async Task<T> RunAsync<T>(Func<DbConnection, Task<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            DbConnection connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (connection.ConfigureAwait(false))
            {
                return await action(connection).ConfigureAwait(false);
            }
        }
        catch (DbException exception) when (cancellationToken.IsCancellationRequested)
        {
            // Some providers report the command they were asked to stop as a failure of the database.
            throw new OperationCanceledException("The database command was cancelled.", exception, cancellationToken);
        }
        catch (DbException exception)
        {
            throw new StorageException($"The {_dialect.Name} database reported an error: {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            // Raised by the providers for a malformed connection string.
            throw new StorageException($"The {_dialect.Name} connection settings are not valid: {exception.Message}", exception);
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> in one transaction on one connection, and commits it. A failure or a
    /// cancellation in it leaves the database as it was.
    /// </summary>
    internal Task<T> RunInTransactionAsync<T>(Func<DbConnection, DbTransaction, Task<T>> action, CancellationToken cancellationToken)
        => RunAsync(async connection =>
        {
            DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                T result = await action(connection, transaction).ConfigureAwait(false);

                // Not cancellable: whether a cancelled commit took place could not be told.
                await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                return result;
            }
        }, cancellationToken);

    private async Task<DbConnection> OpenAsync(CancellationToken cancellationToken)
    {
        DbConnection connection = _dialect.CreateConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class SqlProjectRepository(SqlWorkTrackerStore store)
        : SqlRepository<ProjectRow, Project>(store, "projects", Columns, Insert, Update), IProjectRepository
    {
        private const string Columns =
            "id AS Id, name AS Name, description AS Description, sort_order AS SortOrder, is_archived AS IsArchived, " +
            "created_at AS CreatedAt, updated_at AS UpdatedAt";

        private const string Insert =
            "INSERT INTO projects (id, name, description, sort_order, is_archived, created_at, updated_at) " +
            "VALUES (@Id, @Name, @Description, @SortOrder, @IsArchived, @CreatedAt, @UpdatedAt)";

        private const string Update =
            "UPDATE projects SET name = @Name, description = @Description, sort_order = @SortOrder, " +
            "is_archived = @IsArchived, created_at = @CreatedAt, updated_at = @UpdatedAt WHERE id = @Id";

        protected override Guid IdOf(Project item) => item.Id;

        protected override ProjectRow ToRow(Project item) => RowMapper.ToRow(item);

        protected override Project ToDomain(ProjectRow row) => RowMapper.ToDomain(row);
    }

    private sealed class SqlTopicRepository(SqlWorkTrackerStore store)
        : SqlRepository<TopicRow, Topic>(store, "topics", Columns, Insert, Update), ITopicRepository
    {
        private const string Columns =
            "id AS Id, project_id AS ProjectId, name AS Name, description AS Description, sort_order AS SortOrder, " +
            "is_archived AS IsArchived, created_at AS CreatedAt, updated_at AS UpdatedAt";

        private const string Insert =
            "INSERT INTO topics (id, project_id, name, description, sort_order, is_archived, created_at, updated_at) " +
            "VALUES (@Id, @ProjectId, @Name, @Description, @SortOrder, @IsArchived, @CreatedAt, @UpdatedAt)";

        private const string Update =
            "UPDATE topics SET project_id = @ProjectId, name = @Name, description = @Description, sort_order = @SortOrder, " +
            "is_archived = @IsArchived, created_at = @CreatedAt, updated_at = @UpdatedAt WHERE id = @Id";

        public Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => GetByParentAsync("project_id", projectId, cancellationToken);

        public Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => DeleteByParentAsync("project_id", projectId, cancellationToken);

        protected override Guid IdOf(Topic item) => item.Id;

        protected override TopicRow ToRow(Topic item) => RowMapper.ToRow(item);

        protected override Topic ToDomain(TopicRow row) => RowMapper.ToDomain(row);
    }

    private sealed class SqlTaskRepository(SqlWorkTrackerStore store)
        : SqlRepository<TaskItemRow, TaskItem>(store, "tasks", Columns, Insert, Update), ITaskRepository
    {
        private const string ColumnsWithoutDescription =
            "id AS Id, topic_id AS TopicId, title AS Title, status AS Status, " +
            "priority AS Priority, requester AS Requester, due_date AS DueDate, tags AS Tags, " +
            "created_at AS CreatedAt, updated_at AS UpdatedAt, completed_at AS CompletedAt, kind AS Kind";

        private const string Columns = ColumnsWithoutDescription + ", description AS Description";
        private const string SelectAllWithoutDescription = "SELECT " + ColumnsWithoutDescription + " FROM tasks ";

        private const string CountByTopic = "SELECT topic_id AS TopicId, status AS Status, COUNT(*) AS Items FROM tasks GROUP BY topic_id, status";

        private static readonly string[] ClosedStatuses =
            [.. Enum.GetValues<TaskItemStatus>().Where(status => status.IsClosed()).Select(RowMapper.FromEnum)];

        // One parameter per status: Dapper hands a list to Npgsql as one array, which NOT IN does not take.
        private static readonly string SelectOpenWithoutDescription =
            SelectAllWithoutDescription + "WHERE status NOT IN (" + string.Join(", ", ClosedStatuses.Select((_, i) => ClosedParameter(i))) + ") " + CreationOrder;

        private const string Insert =
            "INSERT INTO tasks (id, topic_id, title, description, status, priority, requester, due_date, tags, " +
            "created_at, updated_at, completed_at, kind) VALUES (@Id, @TopicId, @Title, @Description, @Status, " +
            "@Priority, @Requester, @DueDate, @Tags, @CreatedAt, @UpdatedAt, @CompletedAt, @Kind)";

        private const string Update =
            "UPDATE tasks SET topic_id = @TopicId, title = @Title, description = @Description, status = @Status, " +
            "priority = @Priority, requester = @Requester, due_date = @DueDate, tags = @Tags, " +
            "created_at = @CreatedAt, updated_at = @UpdatedAt, completed_at = @CompletedAt, kind = @Kind WHERE id = @Id";

        public Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => GetByParentAsync("topic_id", topicId, cancellationToken);

        public Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default)
            => includeClosed
                ? QueryAsync<TaskItemRow, TaskItem>(SelectAllWithoutDescription + CreationOrder, null, ToDomain, cancellationToken)
                : QueryAsync<TaskItemRow, TaskItem>(SelectOpenWithoutDescription, ClosedParameters(), ToDomain, cancellationToken);

        public Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default)
            => QueryAsync<TopicCountRow, TaskCount>(
                CountByTopic,
                null,
                row => new TaskCount(RowMapper.ToGuid(row.TopicId), RowMapper.ToEnum<TaskItemStatus>(row.Status ?? string.Empty), row.Items),
                cancellationToken);

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteByParentAsync("topic_id", topicId, cancellationToken);

        protected override Guid IdOf(TaskItem item) => item.Id;

        protected override TaskItemRow ToRow(TaskItem item) => RowMapper.ToRow(item);

        protected override TaskItem ToDomain(TaskItemRow row) => RowMapper.ToDomain(row);

        private static string ClosedParameter(int index) => $"@Closed{index}";

        private static DynamicParameters ClosedParameters()
        {
            DynamicParameters parameters = new();
            for (int i = 0; i < ClosedStatuses.Length; i++)
            {
                parameters.Add(ClosedParameter(i), ClosedStatuses[i]);
            }

            return parameters;
        }
    }

    private sealed class SqlFollowUpRepository(SqlWorkTrackerStore store)
        : SqlRepository<FollowUpRow, FollowUp>(store, "follow_ups", Columns, Insert, Update), IFollowUpRepository
    {
        private const string Columns =
            "id AS Id, topic_id AS TopicId, occurred_at AS OccurredAt, date_precision AS DatePrecision, title AS Title, " +
            "description AS Description, created_at AS CreatedAt, updated_at AS UpdatedAt, kind AS Kind";

        private const string CountByTopic = "SELECT topic_id AS TopicId, COUNT(*) AS Items FROM follow_ups GROUP BY topic_id";

        private const string Insert =
            "INSERT INTO follow_ups (id, topic_id, occurred_at, date_precision, title, description, created_at, updated_at, kind) " +
            "VALUES (@Id, @TopicId, @OccurredAt, @DatePrecision, @Title, @Description, @CreatedAt, @UpdatedAt, @Kind)";

        private const string Update =
            "UPDATE follow_ups SET topic_id = @TopicId, occurred_at = @OccurredAt, date_precision = @DatePrecision, title = @Title, " +
            "description = @Description, created_at = @CreatedAt, updated_at = @UpdatedAt, kind = @Kind WHERE id = @Id";

        public Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => GetByParentAsync("topic_id", topicId, cancellationToken);

        public async Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<KeyValuePair<Guid, int>> counts = await QueryAsync<TopicCountRow, KeyValuePair<Guid, int>>(
                CountByTopic,
                null,
                row => new KeyValuePair<Guid, int>(RowMapper.ToGuid(row.TopicId), row.Items),
                cancellationToken).ConfigureAwait(false);
            return counts.ToDictionary();
        }

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteByParentAsync("topic_id", topicId, cancellationToken);

        protected override Guid IdOf(FollowUp item) => item.Id;

        protected override FollowUpRow ToRow(FollowUp item) => RowMapper.ToRow(item);

        protected override FollowUp ToDomain(FollowUpRow row) => RowMapper.ToDomain(row);
    }
}
