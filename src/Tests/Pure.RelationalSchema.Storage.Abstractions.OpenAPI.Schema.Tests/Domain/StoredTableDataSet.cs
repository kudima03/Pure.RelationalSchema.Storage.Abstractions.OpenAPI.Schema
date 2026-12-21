using System.Collections;
using System.Linq.Expressions;
using Pure.RelationalSchema.Abstractions.Table;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>The rows of one table, held in memory.</summary>
public sealed record StoredTableDataSet : IStoredTableDataSet
{
    private readonly IQueryable<IRow> _rows;

    public StoredTableDataSet(ITable tableSchema, IEnumerable<IRow> rows)
    {
        TableSchema = tableSchema;
        _rows = rows.AsQueryable();
    }

    public ITable TableSchema { get; }

    public Type ElementType => _rows.ElementType;

    public Expression Expression => _rows.Expression;

    public IQueryProvider Provider => _rows.Provider;

    public async IAsyncEnumerator<IRow> GetAsyncEnumerator(
        CancellationToken cancellationToken = default
    )
    {
        foreach (IRow row in _rows)
        {
            yield return await Task.FromResult(row);
        }
    }

    public IEnumerator<IRow> GetEnumerator()
    {
        return _rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
