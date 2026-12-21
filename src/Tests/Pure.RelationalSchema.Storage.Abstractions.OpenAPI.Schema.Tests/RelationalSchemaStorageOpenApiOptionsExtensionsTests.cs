using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Index;
using Pure.RelationalSchema.Abstractions.OpenAPI.Schema;
using Pure.RelationalSchema.Abstractions.Table;
using PrefixedNamingPolicy = Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain.PrefixedNamingPolicy;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// The OpenAPI documents of an in-memory application set up as the README tells, with
/// <see cref="RelationalSchemaStorageOpenApiOptionsExtensions.AddRelationalSchemaStorage"/>
/// and without.
/// </summary>
public sealed record RelationalSchemaStorageOpenApiOptionsExtensionsTests
{
    private static async Task<JsonNode> Schemas(OpenApiApplication application)
    {
        return (await application.DocumentAsync())["components"]!["schemas"]!;
    }

    private static async Task<JsonNode> Body(OpenApiApplication application)
    {
        return (await application.DocumentAsync())["paths"]!["/request"]!["post"]![
            "requestBody"
        ]!["content"]!["application/json"]!["schema"]!;
    }

    private static async Task<JsonNode> Expected()
    {
        return JsonNode.Parse(await File.ReadAllTextAsync("Expected/Components.json"))!;
    }

    private static string Reference(JsonNode schema)
    {
        return schema["$ref"]!.GetValue<string>();
    }

    private static string[] Components(JsonNode schemas)
    {
        return [.. schemas.AsObject().Select(p => p.Key).Order()];
    }

    private static string[] Properties(JsonNode schema)
    {
        return [.. schema["properties"]!.AsObject().Select(p => p.Key)];
    }

    private static string Name(JsonNamingPolicy? policy, string name)
    {
        return policy?.ConvertName(name) ?? name;
    }

    private static IEnumerable<string> References(JsonNode? node)
    {
        return node switch
        {
            JsonObject json => json.SelectMany(property =>
                property.Key == "$ref"
                    ? [property.Value!.GetValue<string>()]
                    : References(property.Value)
            ),
            JsonArray array => array.SelectMany(References),
            _ => [],
        };
    }

    [Fact]
    public async Task GeneratedDocumentWithConvertersDescribesNothing()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok(),
                _ => { },
                _ => { }
            )
        );

        Assert.Equal("{}", schemas[nameof(IStoredSchemaDataSet)]!.ToJsonString());
        _ = Assert.Single(schemas.AsObject());
    }

    [Fact]
    public async Task SchemaDataSetBringsAllComponents()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok()
            )
        );

        Assert.True(JsonNode.DeepEquals(await Expected(), schemas), schemas.ToString());
    }

    [Fact]
    public async Task ResponseIsDescribed()
    {
        JsonObject document = await new OpenApiApplication(() =>
            SampleDataSet.Value()
        ).DocumentAsync();

        Assert.Equal(
            "#/components/schemas/IStoredSchemaDataSet",
            Reference(
                document["paths"]!["/request"]!["post"]!["responses"]!["200"]![
                    "content"
                ]!["application/json"]!["schema"]!
            )
        );
        Assert.True(
            JsonNode.DeepEquals(await Expected(), document["components"]!["schemas"])
        );
    }

    [Fact]
    public async Task CellBringsOnlyItself()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(([FromBody] ICell cell) => Results.Ok())
        );

        Assert.Equal([nameof(ICell)], Components(schemas));
        Assert.Equal(["value"], Properties(schemas[nameof(ICell)]!));
    }

    [Fact]
    public async Task RowBringsCellsAndColumns()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(([FromBody] IRow row) => Results.Ok())
        );

        Assert.Equal([nameof(ICell), nameof(IColumn), nameof(IRow)], Components(schemas));
        Assert.Equal("array", schemas[nameof(IRow)]!["type"]!.GetValue<string>());
        Assert.Equal(["column", "cell"], Properties(schemas[nameof(IRow)]!["items"]!));
    }

    [Fact]
    public async Task TableDataSetBringsRowsAndTables()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredTableDataSet dataset) => Results.Ok()
            )
        );

        Assert.Equal(
            [
                nameof(ICell),
                nameof(IColumn),
                nameof(IIndex),
                nameof(IRow),
                nameof(IStoredTableDataSet),
                nameof(ITable),
            ],
            Components(schemas)
        );
        Assert.Equal(
            ["tableSchema", "rows"],
            Properties(schemas[nameof(IStoredTableDataSet)]!)
        );
    }

    [Theory]
    [InlineData(nameof(ICell))]
    [InlineData(nameof(IRow))]
    [InlineData(nameof(IStoredTableDataSet))]
    [InlineData(nameof(IStoredSchemaDataSet))]
    public async Task EveryReferenceResolves(string type)
    {
        Delegate handler = type switch
        {
            nameof(ICell) => ([FromBody] ICell cell) => Results.Ok(),
            nameof(IRow) => ([FromBody] IRow row) => Results.Ok(),
            nameof(IStoredTableDataSet) => ([FromBody] IStoredTableDataSet dataset) =>
                Results.Ok(),
            _ => ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok(),
        };
        JsonObject document = await new OpenApiApplication(handler).DocumentAsync();
        JsonNode schemas = document["components"]!["schemas"]!;

        Assert.All(References(document), reference =>
            Assert.NotNull(schemas[reference.Split('/')[^1]])
        );
        Assert.Contains($"#/components/schemas/{type}", References(document));
    }

    [Theory]
    [InlineData("ASP.NET Core default", "value", "tableSchema", "isUnique")]
    [InlineData("none", "Value", "TableSchema", "IsUnique")]
    [InlineData("snake_case", "value", "table_schema", "is_unique")]
    [InlineData("custom", "pure_VALUE", "pure_TABLESCHEMA", "pure_ISUNIQUE")]
    public async Task PropertyNamesFollowTheNamingPolicy(
        string policy,
        string value,
        string tableSchema,
        string isUnique
    )
    {
        JsonNamingPolicy? naming = policy switch
        {
            "ASP.NET Core default" => JsonNamingPolicy.CamelCase,
            "none" => null,
            "snake_case" => JsonNamingPolicy.SnakeCaseLower,
            _ => new PrefixedNamingPolicy(),
        };
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok(),
                options =>
                {
                    if (policy != "ASP.NET Core default")
                    {
                        options.PropertyNamingPolicy = naming;
                    }
                }
            )
        );

        Assert.Equal([value], Properties(schemas[nameof(ICell)]!));
        Assert.Equal(
            [Name(naming, "Column"), Name(naming, "Cell")],
            Properties(schemas[nameof(IRow)]!["items"]!)
        );
        Assert.Equal(
            [tableSchema, Name(naming, "Rows")],
            Properties(schemas[nameof(IStoredTableDataSet)]!)
        );
        Assert.Equal(
            [Name(naming, "Schema"), Name(naming, "Datasets")],
            Properties(schemas[nameof(IStoredSchemaDataSet)]!)
        );
        Assert.Contains(isUnique, Properties(schemas[nameof(IIndex)]!));
    }

    [Fact]
    public async Task ArrayItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(([FromBody] ICell[] cells) => Results.Ok())
        );

        Assert.Equal("array", body["type"]!.GetValue<string>());
        Assert.Equal("#/components/schemas/ICell", Reference(body["items"]!));
    }

    [Fact]
    public async Task ListItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(([FromBody] List<IRow> rows) => Results.Ok())
        );

        Assert.Equal("#/components/schemas/IRow", Reference(body["items"]!));
    }

    [Fact]
    public async Task EnumerableItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] IReadOnlyList<IStoredTableDataSet> datasets) => Results.Ok()
            )
        );

        Assert.Equal(
            "#/components/schemas/IStoredTableDataSet",
            Reference(body["items"]!)
        );
    }

    [Fact]
    public async Task DictionaryValuesReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] Dictionary<string, IStoredSchemaDataSet> datasets) =>
                    Results.Ok()
            )
        );

        Assert.Equal("object", body["type"]!.GetValue<string>());
        Assert.Null(body["items"]);
        Assert.Equal(
            "#/components/schemas/IStoredSchemaDataSet",
            Reference(body["additionalProperties"]!)
        );
    }

    [Fact]
    public async Task GeneratedDocumentWithConvertersLeavesArrayItemsUntyped()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] ICell[] cells) => Results.Ok(),
                _ => { },
                _ => { }
            )
        );

        Assert.Null(body["items"]);
    }

    [Fact]
    public async Task OtherCollectionsAreLeftAsTheyAre()
    {
        Delegate handler = ([FromBody] Dictionary<string, string[]> names) =>
            Results.Ok();

        JsonNode transformed = await Body(new OpenApiApplication(handler));

        Assert.True(
            JsonNode.DeepEquals(
                await Body(new OpenApiApplication(handler, _ => { }, _ => { })),
                transformed
            ),
            transformed.ToString()
        );
    }

    [Fact]
    public async Task AddingTwiceGivesTheSameDocument()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok(),
                _ => { },
                options =>
                    options.AddRelationalSchemaStorage().AddRelationalSchemaStorage()
            )
        );

        Assert.True(JsonNode.DeepEquals(await Expected(), schemas));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddingWithTheRelationalSchemaGivesTheSameDocument(
        bool relationalFirst
    )
    {
        Action<OpenApiOptions> configure = relationalFirst
            ? options => options.AddRelationalSchema().AddRelationalSchemaStorage()
            : options => options.AddRelationalSchemaStorage().AddRelationalSchema();
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IStoredSchemaDataSet dataset) => Results.Ok(),
                _ => { },
                configure
            )
        );

        Assert.True(JsonNode.DeepEquals(await Expected(), schemas));
    }

    [Fact]
    public Task ReturnsTheSameOptions()
    {
        OpenApiOptions options = new OpenApiOptions();

        Assert.Same(options, options.AddRelationalSchemaStorage());
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ComponentsAreNamedByTheApplication()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IRow row) => Results.Ok(),
                _ => { },
                options =>
                {
                    _ = options.AddRelationalSchemaStorage();
                    options.CreateSchemaReferenceId = type =>
                        type.Type == typeof(ICell)
                            ? "StoredCell"
                            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
                }
            )
        );

        Assert.Equal([nameof(IColumn), nameof(IRow), "StoredCell"], Components(schemas));
        Assert.Equal(
            "#/components/schemas/StoredCell",
            Reference(schemas[nameof(IRow)]!["items"]!["properties"]!["cell"]!)
        );
    }
}
