using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Domain;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// <see cref="IWorkTrackerStore"/> over a SQL database through Dapper. Each repository call opens its own
/// connection, runs one statement and disposes the connection. Lists come back in creation order
/// (<c>created_at</c>, then <c>id</c>), the same on every engine.
/// </summary>
public sealed class SqlWorkTrackerStore : IWorkTrackerStore
{
    private readonly SqlDialect _dialect;
    private readonly string _connectionString;
    private readonly ILogger<SqlWorkTrackerStore> _logger;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;

    public SqlWorkTrackerStore(SqlDialect dialect, string connectionString, ILogger<SqlWorkTrackerStore> logger)
    {
        ArgumentNullException.ThrowIfNull(dialect);
        ArgumentNullException.ThrowIfNull(connectionString);

        _dialect = dialect;
        _connectionString = connectionString;
        _logger = logger;
        Projects = new SqlProjectRepository(this);
        Topics = new SqlTopicRepository(this);
        Tasks = new SqlTaskRepository(this);
        FollowUps = new SqlFollowUpRepository(this);
    }

    /// <summary>The engine this store talks to.</summary>
    public SqlDialect Dialect => _dialect;

    public IProjectRepository Projects { get; }

    public ITopicRepository Topics { get; }

    public ITaskRepository Tasks { get; }

    public IFollowUpRepository FollowUps { get; }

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
                connection => new SchemaMigrator(_dialect).MigrateAsync(connection, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("The {Provider} database schema is at version {Version}.", _dialect.Name, version);
            _initialized = true;
        }
        finally
        {
            _initializeLock.Release();
        }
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
            await using DbConnection connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
            return await action(connection).ConfigureAwait(false);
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

    private Task<IReadOnlyList<TDomain>> QueryAllAsync<TRow, TDomain>(string sql, Func<TRow, TDomain> toDomain, CancellationToken cancellationToken)
        => RunAsync<IReadOnlyList<TDomain>>(async connection =>
        {
            IEnumerable<TRow> rows = await connection.QueryAsync<TRow>(new CommandDefinition(sql, cancellationToken: cancellationToken)).ConfigureAwait(false);
            return [.. rows.Select(toDomain)];
        }, cancellationToken);

    private Task<TDomain?> QueryOneAsync<TRow, TDomain>(string sql, Guid id, Func<TRow, TDomain> toDomain, CancellationToken cancellationToken)
        where TRow : class
        where TDomain : class
        => RunAsync(async connection =>
        {
            TRow? row = await connection.QuerySingleOrDefaultAsync<TRow>(new CommandDefinition(sql, new { Id = RowMapper.FromGuid(id) }, cancellationToken: cancellationToken)).ConfigureAwait(false);
            return row is null ? null : toDomain(row);
        }, cancellationToken);

    private Task<int> ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
        => RunAsync(connection => connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)), cancellationToken);

    private sealed class SqlProjectRepository(SqlWorkTrackerStore store) : IProjectRepository
    {
        private const string Columns =
            "id AS Id, name AS Name, description AS Description, sort_order AS SortOrder, is_archived AS IsArchived, " +
            "created_at AS CreatedAt, updated_at AS UpdatedAt";

        private const string SelectAll = "SELECT " + Columns + " FROM projects ORDER BY created_at, id";
        private const string SelectOne = "SELECT " + Columns + " FROM projects WHERE id = @Id";

        private const string Insert =
            "INSERT INTO projects (id, name, description, sort_order, is_archived, created_at, updated_at) " +
            "VALUES (@Id, @Name, @Description, @SortOrder, @IsArchived, @CreatedAt, @UpdatedAt)";

        private const string Update =
            "UPDATE projects SET name = @Name, description = @Description, sort_order = @SortOrder, " +
            "is_archived = @IsArchived, created_at = @CreatedAt, updated_at = @UpdatedAt WHERE id = @Id";

        private const string Delete = "DELETE FROM projects WHERE id = @Id";

        public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
            => store.QueryAllAsync<ProjectRow, Project>(SelectAll, RowMapper.ToDomain, cancellationToken);

        public Task<Project?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => store.QueryOneAsync<ProjectRow, Project>(SelectOne, id, RowMapper.ToDomain, cancellationToken);

        public Task InsertAsync(Project item, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(Insert, RowMapper.ToRow(item), cancellationToken);

        public async Task<bool> UpdateAsync(Project item, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Update, RowMapper.ToRow(item), cancellationToken).ConfigureAwait(false) > 0;

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Delete, new { Id = RowMapper.FromGuid(id) }, cancellationToken).ConfigureAwait(false) > 0;
    }

    private sealed class SqlTopicRepository(SqlWorkTrackerStore store) : ITopicRepository
    {
        private const string Columns =
            "id AS Id, project_id AS ProjectId, name AS Name, description AS Description, sort_order AS SortOrder, " +
            "is_archived AS IsArchived, created_at AS CreatedAt, updated_at AS UpdatedAt";

        private const string SelectAll = "SELECT " + Columns + " FROM topics ORDER BY created_at, id";
        private const string SelectOne = "SELECT " + Columns + " FROM topics WHERE id = @Id";

        private const string Insert =
            "INSERT INTO topics (id, project_id, name, description, sort_order, is_archived, created_at, updated_at) " +
            "VALUES (@Id, @ProjectId, @Name, @Description, @SortOrder, @IsArchived, @CreatedAt, @UpdatedAt)";

        private const string Update =
            "UPDATE topics SET project_id = @ProjectId, name = @Name, description = @Description, sort_order = @SortOrder, " +
            "is_archived = @IsArchived, created_at = @CreatedAt, updated_at = @UpdatedAt WHERE id = @Id";

        private const string Delete = "DELETE FROM topics WHERE id = @Id";
        private const string DeleteByProject = "DELETE FROM topics WHERE project_id = @ProjectId";

        public Task<IReadOnlyList<Topic>> GetAllAsync(CancellationToken cancellationToken = default)
            => store.QueryAllAsync<TopicRow, Topic>(SelectAll, RowMapper.ToDomain, cancellationToken);

        public Task<Topic?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => store.QueryOneAsync<TopicRow, Topic>(SelectOne, id, RowMapper.ToDomain, cancellationToken);

        public Task InsertAsync(Topic item, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(Insert, RowMapper.ToRow(item), cancellationToken);

        public async Task<bool> UpdateAsync(Topic item, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Update, RowMapper.ToRow(item), cancellationToken).ConfigureAwait(false) > 0;

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Delete, new { Id = RowMapper.FromGuid(id) }, cancellationToken).ConfigureAwait(false) > 0;

        public Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(DeleteByProject, new { ProjectId = RowMapper.FromGuid(projectId) }, cancellationToken);
    }

    private sealed class SqlTaskRepository(SqlWorkTrackerStore store) : ITaskRepository
    {
        private const string Columns =
            "id AS Id, topic_id AS TopicId, title AS Title, description AS Description, status AS Status, " +
            "priority AS Priority, requester AS Requester, due_date AS DueDate, tags AS Tags, " +
            "created_at AS CreatedAt, updated_at AS UpdatedAt, completed_at AS CompletedAt, kind AS Kind";

        private const string SelectAll = "SELECT " + Columns + " FROM tasks ORDER BY created_at, id";
        private const string SelectOne = "SELECT " + Columns + " FROM tasks WHERE id = @Id";

        private const string Insert =
            "INSERT INTO tasks (id, topic_id, title, description, status, priority, requester, due_date, tags, " +
            "created_at, updated_at, completed_at, kind) VALUES (@Id, @TopicId, @Title, @Description, @Status, " +
            "@Priority, @Requester, @DueDate, @Tags, @CreatedAt, @UpdatedAt, @CompletedAt, @Kind)";

        private const string Update =
            "UPDATE tasks SET topic_id = @TopicId, title = @Title, description = @Description, status = @Status, " +
            "priority = @Priority, requester = @Requester, due_date = @DueDate, tags = @Tags, " +
            "created_at = @CreatedAt, updated_at = @UpdatedAt, completed_at = @CompletedAt, kind = @Kind WHERE id = @Id";

        private const string Delete = "DELETE FROM tasks WHERE id = @Id";
        private const string DeleteByTopic = "DELETE FROM tasks WHERE topic_id = @TopicId";

        public Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default)
            => store.QueryAllAsync<TaskItemRow, TaskItem>(SelectAll, RowMapper.ToDomain, cancellationToken);

        public Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => store.QueryOneAsync<TaskItemRow, TaskItem>(SelectOne, id, RowMapper.ToDomain, cancellationToken);

        public Task InsertAsync(TaskItem item, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(Insert, RowMapper.ToRow(item), cancellationToken);

        public async Task<bool> UpdateAsync(TaskItem item, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Update, RowMapper.ToRow(item), cancellationToken).ConfigureAwait(false) > 0;

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Delete, new { Id = RowMapper.FromGuid(id) }, cancellationToken).ConfigureAwait(false) > 0;

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(DeleteByTopic, new { TopicId = RowMapper.FromGuid(topicId) }, cancellationToken);
    }

    private sealed class SqlFollowUpRepository(SqlWorkTrackerStore store) : IFollowUpRepository
    {
        private const string Columns =
            "id AS Id, topic_id AS TopicId, occurred_at AS OccurredAt, date_precision AS Precision, title AS Title, " +
            "description AS Description, created_at AS CreatedAt, updated_at AS UpdatedAt, kind AS Kind";

        private const string SelectAll = "SELECT " + Columns + " FROM follow_ups ORDER BY created_at, id";
        private const string SelectOne = "SELECT " + Columns + " FROM follow_ups WHERE id = @Id";

        private const string Insert =
            "INSERT INTO follow_ups (id, topic_id, occurred_at, date_precision, title, description, created_at, updated_at, kind) " +
            "VALUES (@Id, @TopicId, @OccurredAt, @Precision, @Title, @Description, @CreatedAt, @UpdatedAt, @Kind)";

        private const string Update =
            "UPDATE follow_ups SET topic_id = @TopicId, occurred_at = @OccurredAt, date_precision = @Precision, title = @Title, " +
            "description = @Description, created_at = @CreatedAt, updated_at = @UpdatedAt, kind = @Kind WHERE id = @Id";

        private const string Delete = "DELETE FROM follow_ups WHERE id = @Id";
        private const string DeleteByTopic = "DELETE FROM follow_ups WHERE topic_id = @TopicId";

        public Task<IReadOnlyList<FollowUp>> GetAllAsync(CancellationToken cancellationToken = default)
            => store.QueryAllAsync<FollowUpRow, FollowUp>(SelectAll, RowMapper.ToDomain, cancellationToken);

        public Task<FollowUp?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => store.QueryOneAsync<FollowUpRow, FollowUp>(SelectOne, id, RowMapper.ToDomain, cancellationToken);

        public Task InsertAsync(FollowUp item, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(Insert, RowMapper.ToRow(item), cancellationToken);

        public async Task<bool> UpdateAsync(FollowUp item, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Update, RowMapper.ToRow(item), cancellationToken).ConfigureAwait(false) > 0;

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
            => await store.ExecuteAsync(Delete, new { Id = RowMapper.FromGuid(id) }, cancellationToken).ConfigureAwait(false) > 0;

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => store.ExecuteAsync(DeleteByTopic, new { TopicId = RowMapper.FromGuid(topicId) }, cancellationToken);
    }
}
