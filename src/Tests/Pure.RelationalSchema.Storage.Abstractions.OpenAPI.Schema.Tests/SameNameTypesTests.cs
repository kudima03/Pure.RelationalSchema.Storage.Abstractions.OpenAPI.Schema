using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;
using OwnCell = Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain.ICell;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// An application's own type with the short name of a stored data type, alone in a
/// document and together with it.
/// </summary>
public sealed record SameNameTypesTests
{
    private static JsonNode Schemas(JsonObject document)
    {
        return document["components"]!["schemas"]!;
    }

    private static string Reference(JsonNode schemas, string property)
    {
        return schemas[nameof(CellsCommand)]!["properties"]![property]![
            "$ref"
        ]!.GetValue<string>();
    }

    [Fact]
    public async Task OwnTypeIsLeftAsItIs()
    {
        Delegate handler = ([FromBody] OwnCell cell) => Results.Ok();

        JsonNode schemas = Schemas(await new OpenApiApplication(handler).DocumentAsync());

        Assert.NotNull(schemas[nameof(ICell)]!["properties"]!["row"]);
        Assert.True(
            JsonNode.DeepEquals(
                Schemas(
                    await new OpenApiApplication(
                        handler,
                        _ => { },
                        _ => { }
                    ).DocumentAsync()
                ),
                schemas
            ),
            schemas.ToString()
        );
    }

    [Fact]
    public async Task OwnTypeWithItsOwnReferenceIdHasItsOwnComponent()
    {
        JsonNode schemas = Schemas(
            await new OpenApiApplication(
                ([FromBody] CellsCommand command) => Results.Ok(),
                _ => { },
                options =>
                {
                    _ = options.AddRelationalSchemaStorage();
                    options.CreateSchemaReferenceId = type =>
                        type.Type == typeof(OwnCell)
                            ? "DomainCell"
                            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
                }
            ).DocumentAsync()
        );

        Assert.Equal(
            ["value"],
            schemas[nameof(ICell)]!["properties"]!
                .AsObject()
                .Select(property => property.Key)
        );
        Assert.NotNull(schemas["DomainCell"]!["properties"]!["row"]);
        Assert.Equal("#/components/schemas/ICell", Reference(schemas, "stored"));
        Assert.Equal("#/components/schemas/DomainCell", Reference(schemas, "own"));
    }
}
