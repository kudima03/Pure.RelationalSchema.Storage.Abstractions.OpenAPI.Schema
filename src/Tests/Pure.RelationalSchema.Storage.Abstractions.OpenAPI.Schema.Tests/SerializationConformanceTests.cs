using System.Text.Json;
using System.Text.Json.Nodes;
using Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// Checks the JSON that an application writes with the converters of
/// <c>Pure.RelationalSchema.Storage.Abstractions.Serialization.System</c> against the
/// schemas of its own OpenAPI document, for each stored type and naming policy: every
/// object has exactly the documented properties, and every value has the documented JSON
/// type.
/// </summary>
public sealed record SerializationConformanceTests
{
    // Keyed by name, since xUnit cannot show delegates as theory data rows.
    private static readonly IReadOnlyDictionary<
        string,
        Action<JsonSerializerOptions>
    > Policies = new Dictionary<string, Action<JsonSerializerOptions>>
    {
        ["ASP.NET Core default"] = _ => { },
        ["none"] = options => options.PropertyNamingPolicy = null,
        ["snake_case"] = options =>
            options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ["custom"] = options => options.PropertyNamingPolicy = new PrefixedNamingPolicy(),
    };

    private static readonly IReadOnlyDictionary<string, Delegate> Payloads =
        new Dictionary<string, Delegate>
        {
            [nameof(ICell)] = () => SampleDataSet.Cell(),
            [nameof(IRow)] = () => SampleDataSet.Row(),
            [nameof(IStoredTableDataSet)] = () => SampleDataSet.Table(),
            [nameof(IStoredSchemaDataSet)] = () => SampleDataSet.Value(),
        };

    private static void Conforms(JsonNode? node, JsonNode schema, JsonNode components)
    {
        JsonNode resolved = schema["$ref"] is { } reference
            ? components[reference.GetValue<string>().Split('/')[^1]]!
            : schema;

        switch (resolved["type"]!.GetValue<string>())
        {
            case "object":
                JsonObject json = Assert.IsType<JsonObject>(node);
                JsonObject properties = resolved["properties"]!.AsObject();
                Assert.Equal(
                    properties.Select(property => property.Key).Order(),
                    json.Select(property => property.Key).Order()
                );

                foreach ((string name, JsonNode? value) in json)
                {
                    Conforms(value, properties[name]!, components);
                }

                break;
            case "array":
                JsonArray array = Assert.IsType<JsonArray>(node);
                Assert.NotEmpty(array);

                foreach (JsonNode? item in array)
                {
                    Conforms(item, resolved["items"]!, components);
                }

                break;
            case "string":
                Assert.Equal(JsonValueKind.String, node!.GetValueKind());
                break;
            case "boolean":
                Assert.Contains(
                    node!.GetValueKind(),
                    new[] { JsonValueKind.True, JsonValueKind.False }
                );
                break;
            default:
                Assert.Fail($"Unexpected schema type {resolved["type"]}.");
                break;
        }
    }

    private static JsonNode Response(JsonObject document)
    {
        return document["paths"]!["/request"]!["post"]!["responses"]!["200"]!["content"]![
            "application/json"
        ]!["schema"]!;
    }

    [Theory]
    [InlineData(nameof(ICell), "ASP.NET Core default")]
    [InlineData(nameof(ICell), "none")]
    [InlineData(nameof(ICell), "snake_case")]
    [InlineData(nameof(ICell), "custom")]
    [InlineData(nameof(IRow), "ASP.NET Core default")]
    [InlineData(nameof(IRow), "none")]
    [InlineData(nameof(IRow), "snake_case")]
    [InlineData(nameof(IRow), "custom")]
    [InlineData(nameof(IStoredTableDataSet), "ASP.NET Core default")]
    [InlineData(nameof(IStoredTableDataSet), "none")]
    [InlineData(nameof(IStoredTableDataSet), "snake_case")]
    [InlineData(nameof(IStoredTableDataSet), "custom")]
    [InlineData(nameof(IStoredSchemaDataSet), "ASP.NET Core default")]
    [InlineData(nameof(IStoredSchemaDataSet), "none")]
    [InlineData(nameof(IStoredSchemaDataSet), "snake_case")]
    [InlineData(nameof(IStoredSchemaDataSet), "custom")]
    public async Task WrittenDataConformsToTheDocument(string payload, string policy)
    {
        OpenApiApplication application = new OpenApiApplication(
            Payloads[payload],
            Policies[policy]
        );
        JsonObject document = await application.DocumentAsync();

        Conforms(
            await application.WrittenAsync(),
            Response(document),
            document["components"]!["schemas"]!
        );
    }

    [Fact]
    public async Task DefaultApplicationWritesCamelCase()
    {
        JsonNode dataset = await new OpenApiApplication(
            Payloads[nameof(IStoredSchemaDataSet)]
        ).WrittenAsync();
        JsonNode table = dataset["datasets"]![0]!;

        Assert.Equal(
            ["schema", "datasets"],
            dataset.AsObject().Select(property => property.Key)
        );
        Assert.Equal(
            ["tableSchema", "rows"],
            table.AsObject().Select(property => property.Key)
        );
        Assert.Equal(
            ["column", "cell"],
            table["rows"]![0]![0]!.AsObject().Select(property => property.Key)
        );
        Assert.Equal(
            ["value"],
            table["rows"]![0]![0]!["cell"]!.AsObject().Select(property => property.Key)
        );
    }

    [Fact]
    public async Task ApplicationWithoutPolicyWritesPascalCase()
    {
        JsonNode dataset = await new OpenApiApplication(
            Payloads[nameof(IStoredSchemaDataSet)],
            options => options.PropertyNamingPolicy = null
        ).WrittenAsync();

        Assert.Equal(
            ["Schema", "Datasets"],
            dataset.AsObject().Select(property => property.Key)
        );
        Assert.Equal(
            ["TableSchema", "Rows"],
            dataset["Datasets"]![0]!.AsObject().Select(property => property.Key)
        );
    }

    [Fact]
    public async Task DataWithoutTheDocumentedPropertiesDoesNotConform()
    {
        JsonObject document = await new OpenApiApplication(
            Payloads[nameof(IStoredSchemaDataSet)],
            options => options.PropertyNamingPolicy = null
        ).DocumentAsync();
        JsonNode written = await new OpenApiApplication(
            Payloads[nameof(IStoredSchemaDataSet)]
        ).WrittenAsync();

        _ = Assert.ThrowsAny<Exception>(() =>
            Conforms(written, Response(document), document["components"]!["schemas"]!)
        );
    }
}
