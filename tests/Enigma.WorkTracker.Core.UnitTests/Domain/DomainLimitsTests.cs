using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage.Sql;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Domain;

public sealed class DomainLimitsTests
{
    /// <summary>
    /// A value the services accept has to fit its column. When this fails, a limit was raised: widen the column
    /// with a migration, since the existing databases keep the width they were created with.
    /// </summary>
    [Theory]
    [InlineData("projects", "name", DomainLimits.NameMaxLength)]
    [InlineData("topics", "name", DomainLimits.NameMaxLength)]
    [InlineData("tasks", "title", DomainLimits.TitleMaxLength)]
    [InlineData("tasks", "requester", DomainLimits.RequesterMaxLength)]
    [InlineData("follow_ups", "title", DomainLimits.TitleMaxLength)]
    public void ABoundedColumn_HoldsItsLimit(string table, string column, int limit)
    {
        ColumnDefinition definition = SqlSchema.Tables.Single(t => t.Name == table).Columns.Single(c => c.Name == column);

        Assert.Equal(SqlColumnType.ShortText, definition.Type);
        Assert.True(definition.MaxLength >= limit, $"{table}.{column} holds {definition.MaxLength} characters, the limit is {limit}.");
    }
}
