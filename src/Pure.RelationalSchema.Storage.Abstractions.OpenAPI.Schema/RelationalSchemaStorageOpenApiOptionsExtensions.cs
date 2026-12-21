using Microsoft.AspNetCore.OpenApi;
using Pure.RelationalSchema.Abstractions.OpenAPI.Schema;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema;

/// <summary>
/// Adds the schemas of the stored data types of
/// <c>Pure.RelationalSchema.Storage.Abstractions</c> to the OpenAPI documents of an
/// application.
/// </summary>
public static class RelationalSchemaStorageOpenApiOptionsExtensions
{
    /// <summary>
    /// Replaces the schemas ASP.NET Core generates for <c>ICell</c>, <c>IRow</c>,
    /// <c>IStoredTableDataSet</c> and <c>IStoredSchemaDataSet</c> with schemas matching
    /// their JSON as written by
    /// <c>Pure.RelationalSchema.Storage.Abstractions.Serialization.System</c>, and makes
    /// the items of a collection and the values of a dictionary of them reference their
    /// components. The property names follow the <c>PropertyNamingPolicy</c> of the JSON
    /// options the document is generated with. Also adds the relational schemas with
    /// <c>AddRelationalSchema</c>, which describe the columns, tables and schemas the
    /// stored data refers to.
    /// </summary>
    /// <remarks>
    /// Only the schemas of those types are replaced: the application's own types with the
    /// same short names keep their schemas. Calling this method more than once, or
    /// together with <c>AddRelationalSchema</c>, gives the same document.
    /// </remarks>
    /// <param name="options">The options of the OpenAPI document.</param>
    /// <returns>The same options, for further configuration.</returns>
    public static OpenApiOptions AddRelationalSchemaStorage(this OpenApiOptions options)
    {
        return options
            .AddRelationalSchema()
            .AddSchemaTransformer(new RelationalSchemaStorageSchemaTransformer());
    }
}
