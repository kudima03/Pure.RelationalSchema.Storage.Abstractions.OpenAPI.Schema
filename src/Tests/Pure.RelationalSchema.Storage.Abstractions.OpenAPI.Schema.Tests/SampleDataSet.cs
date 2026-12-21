using Pure.Primitives.Bool;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.ColumnType;
using Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;
using RelationalColumn = Pure.RelationalSchema.Column.Column;
using RelationalForeignKey = Pure.RelationalSchema.ForeignKey.ForeignKey;
using RelationalIndex = Pure.RelationalSchema.Index.Index;
using RelationalTable = Pure.RelationalSchema.Table.Table;
using SchemaRecord = Pure.RelationalSchema.Schema.Schema;
using StoredCell = Pure.RelationalSchema.Storage.Cell;
using StoredRow = Pure.RelationalSchema.Storage.Row;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// The stored data of a schema of the published <c>Pure.RelationalSchema</c> and
/// <c>Pure.RelationalSchema.Storage</c> implementations: two tables with columns and
/// indexes, a foreign key between them, and rows in both tables.
/// </summary>
internal static class SampleDataSet
{
    private static readonly IColumn CustomerId = new RelationalColumn(
        new String("id"),
        new UuidColumnType()
    );

    private static readonly IColumn CustomerName = new RelationalColumn(
        new String("name"),
        new StringColumnType()
    );

    private static readonly IColumn OrderId = new RelationalColumn(
        new String("id"),
        new UuidColumnType()
    );

    private static readonly IColumn OrderCustomer = new RelationalColumn(
        new String("customer_id"),
        new UuidColumnType()
    );

    private static readonly ITable Customers = new RelationalTable(
        new String("customers"),
        [CustomerId, CustomerName],
        [new RelationalIndex(new True(), [CustomerId])]
    );

    private static readonly ITable Orders = new RelationalTable(
        new String("orders"),
        [OrderId, OrderCustomer],
        [
            new RelationalIndex(new True(), [OrderId]),
            new RelationalIndex(new False(), [OrderCustomer]),
        ]
    );

    public static ICell Cell()
    {
        return new StoredCell(new String("42"));
    }

    public static IRow Row()
    {
        return Row(
            (CustomerId, "8d3f4f5e-8c1a-4c3e-9a51-0f1b2c3d4e5f"),
            (CustomerName, "Ada")
        );
    }

    public static IStoredTableDataSet Table()
    {
        return new StoredTableDataSet(
            Customers,
            [
                Row(),
                Row(
                    (CustomerId, "1b2c3d4e-5f60-4a7b-8c9d-0e1f2a3b4c5d"),
                    (CustomerName, "Grace")
                ),
            ]
        );
    }

    public static IStoredSchemaDataSet Value()
    {
        ISchema schema = new SchemaRecord(
            new String("shop"),
            [Customers, Orders],
            [new RelationalForeignKey(Orders, [OrderCustomer], Customers, [CustomerId])]
        );
        IStoredTableDataSet orders = new StoredTableDataSet(
            Orders,
            [
                Row(
                    (OrderId, "5e6f7a8b-9c0d-4e1f-a2b3-c4d5e6f7a8b9"),
                    (OrderCustomer, "8d3f4f5e-8c1a-4c3e-9a51-0f1b2c3d4e5f")
                ),
            ]
        );

        return new StoredSchemaDataset(
            schema,
            new Dictionary<ITable, IStoredTableDataSet>(
                ReferenceEqualityComparer.Instance
            )
            {
                [Customers] = Table(),
                [Orders] = orders,
            }
        );
    }

    private static IRow Row(params (IColumn Column, string Value)[] cells)
    {
        Dictionary<IColumn, ICell> row = [with(ReferenceEqualityComparer.Instance)];

        foreach ((IColumn column, string value) in cells)
        {
            row[column] = new StoredCell(new String(value));
        }

        return new StoredRow(row);
    }
}
