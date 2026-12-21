using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema;

/// <summary>
/// Replaces the schemas ASP.NET Core generates for <see cref="ICell"/>,
/// <see cref="IRow"/>, <see cref="IStoredTableDataSet"/> and
/// <see cref="IStoredSchemaDataSet"/> with schemas matching their JSON as written by
/// <c>Pure.RelationalSchema.Storage.Abstractions.Serialization.System</c>, and makes the
/// items of a collection and the values of a dictionary of them reference their
/// components.
/// </summary>
/// <remarks>
/// The types are matched by <see cref="JsonTypeInfo.Type"/>, so an application's own
/// types with the same short names keep their schemas. The property names are those the
/// converters write, converted by the <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>
/// of the options the OpenAPI document is generated with, as the converters do. A schema
/// of one of the types references the others, and <see cref="IColumn"/>,
/// <see cref="ITable"/> and <see cref="ISchema"/>, through
/// <see cref="OpenApiSchemaTransformerContext.GetOrCreateSchemaAsync"/>, which ASP.NET
/// Core writes as a reference to their components and names with
/// <see cref="OpenApiOptions.CreateSchemaReferenceId"/>. The schemas are built in code,
/// without reflection, so the transformer is trimming- and native AOT-compatible.
/// </remarks>
internal sealed class RelationalSchemaStorageSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly Type[] StorageTypes =
    [
        typeof(ICell),
        typeof(IRow),
        typeof(IStoredTableDataSet),
        typeof(IStoredSchemaDataSet),
    ];

    /// <summary>
    /// Replaces the schema of a stored data type. Sets <c>items</c> of a collection, or
    /// <c>additionalProperties</c> of a dictionary, whose element type is one of them to
    /// the schema of that type, which ASP.NET Core writes as a reference to its
    /// component. Other schemas are left as they are.
    /// </summary>
    /// <param name="schema">The schema to transform.</param>
    /// <param name="context">The transformer context: the schema's type, the JSON options,
    /// and the schemas of other types.</param>
    /// <param name="cancellationToken">Cancels generating the schemas of other types.
    /// </param>
    /// <returns>A task that completes when the schema is transformed.</returns>
    public async Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        JsonTypeInfo type = context.JsonTypeInfo;
        JsonNamingPolicy? policy = type.Options.PropertyNamingPolicy;

        if (type.Type == typeof(ICell))
        {
            // the cell's value is written as its text
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(ICell.Value))] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                    },
                }
            );
        }
        else if (type.Type == typeof(IRow))
        {
            // a row is written as an array of its column and cell pairs
            schema.Type = JsonSchemaType.Array;
            schema.Items = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, "Column")] = await Reference(
                        typeof(IColumn),
                        context,
                        cancellationToken
                    ),
                    [Name(policy, "Cell")] = await Reference(
                        typeof(ICell),
                        context,
                        cancellationToken
                    ),
                },
            };
        }
        else if (type.Type == typeof(IStoredTableDataSet))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(IStoredTableDataSet.TableSchema))] =
                        await Reference(typeof(ITable), context, cancellationToken),
                    [Name(policy, "Rows")] = await Array<IRow>(
                        context,
                        cancellationToken
                    ),
                }
            );
        }
        else if (type.Type == typeof(IStoredSchemaDataSet))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(IStoredSchemaDataSet.Schema))] = await Reference(
                        typeof(ISchema),
                        context,
                        cancellationToken
                    ),
                    [Name(policy, "Datasets")] = await Array<IStoredTableDataSet>(
                        context,
                        cancellationToken
                    ),
                }
            );
        }
        else if (
            type.ElementType is { } elementType
            && StorageTypes.Contains(elementType)
        )
        {
            OpenApiSchema element = await Reference(
                elementType,
                context,
                cancellationToken
            );

            if (type.Kind == JsonTypeInfoKind.Dictionary)
            {
                schema.AdditionalProperties = element;
            }
            else
            {
                schema.Items = element;
            }
        }
    }

    private static string Name(JsonNamingPolicy? policy, string name)
    {
        return policy?.ConvertName(name) ?? name;
    }

    private static void Replace(
        OpenApiSchema schema,
        Dictionary<string, IOpenApiSchema> properties
    )
    {
        schema.Type = JsonSchemaType.Object;
        schema.Properties = properties;
    }

    private static async Task<OpenApiSchema> Array<T>(
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = await Reference(typeof(T), context, cancellationToken),
        };
    }

    private static Task<OpenApiSchema> Reference(
        Type type,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        return context.GetOrCreateSchemaAsync(type, null, cancellationToken);
    }
}
