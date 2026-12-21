# Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema

OpenAPI schemas for **Pure.RelationalSchema.Storage.Abstractions**: correct schema components for `ICell`, `IRow`, `IStoredTableDataSet` and `IStoredSchemaDataSet` in ASP.NET Core OpenAPI output.

[![.NET build & test](https://github.com/kudima03/Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema/actions/workflows/build-and-test.yml/badge.svg?branch=main)](https://github.com/kudima03/Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema/actions/workflows/build-and-test.yml)
[![NuGet](https://img.shields.io/nuget/v/Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema)](https://www.nuget.org/packages/Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## Overview

ASP.NET Core's built-in OpenAPI generator describes types by .NET reflection. When your endpoints use the `Pure.RelationalSchema.Storage.Abstractions` interface types, the generated schemas do not match the JSON written by [`Pure.RelationalSchema.Storage.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.RelationalSchema.Storage.Abstractions.Serialization.System): with its converters registered, `IStoredSchemaDataSet` becomes an empty schema (`{}`), and a collection of rows an array without items.

`Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema` provides one extension method, `AddRelationalSchemaStorage`, which:

- replaces the generated schemas of the four stored data types with schemas matching the JSON the converters write, with the property names your JSON options give them;
- makes the items of a collection and the values of a dictionary of those types reference their components;
- adds the schemas of the columns, tables and schemas the stored data refers to, with `AddRelationalSchema` of [`Pure.RelationalSchema.Abstractions.OpenAPI.Schema`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema), so every reference in the document points at a component it contains.

The schemas are built in code, without reflection, so the package works under trimming and native AOT.

## API

| Name | Kind | Description |
|------|------|-------------|
| `RelationalSchemaStorageOpenApiOptionsExtensions.AddRelationalSchemaStorage` | extension method of `OpenApiOptions` | Replaces the generated schemas of `ICell`, `IRow`, `IStoredTableDataSet` and `IStoredSchemaDataSet`, points the items of a collection and the values of a dictionary of those types at their components, and calls `AddRelationalSchema`. Returns the same options. |

### Schemas

With the default JSON options of ASP.NET Core (camelCase):

| Component | JSON shape |
|-----------|------------|
| `ICell` | `{ "value": string }` |
| `IRow` | `[{ "column": IColumn, "cell": ICell }, ...]` |
| `IStoredTableDataSet` | `{ "tableSchema": ITable, "rows": IRow[] }` |
| `IStoredSchemaDataSet` | `{ "schema": ISchema, "datasets": IStoredTableDataSet[] }` |

A component references the components it needs, and they are added to the document: `IStoredSchemaDataSet` brings all four, and `IColumn`, `IIndex`, `ITable`, `IForeignKey` and `ISchema` as described by `Pure.RelationalSchema.Abstractions.OpenAPI.Schema`.

### Property names

The converters write their JSON models with your JSON options, so their property names follow `JsonSerializerOptions.PropertyNamingPolicy`. The schemas follow the same policy, read from the JSON options the OpenAPI document is generated with (`ConfigureHttpJsonOptions`):

| `PropertyNamingPolicy` | `IStoredTableDataSet` properties |
|------------------------|----------------------------------|
| default of ASP.NET Core (`JsonNamingPolicy.CamelCase`) | `tableSchema`, `rows` |
| `null` | `TableSchema`, `Rows` |
| `JsonNamingPolicy.SnakeCaseLower` | `table_schema`, `rows` |
| your own `JsonNamingPolicy` | whatever its `ConvertName` returns |

### Types with the same names

The stored data types are recognised by their .NET types, so your own type named `ICell`, `IRow`, `IStoredTableDataSet` or `IStoredSchemaDataSet` keeps the schema ASP.NET Core generates for it.

ASP.NET Core names a component after the short name of its type and keeps one component per name. So if one document has both a stored data type and your own type with the same name, they share one component, and it describes the type ASP.NET Core meets first. To separate them, give your type its own component name:

```csharp
using Microsoft.AspNetCore.OpenApi;

builder.Services.AddOpenApi(options =>
{
    options.AddRelationalSchemaStorage();
    options.CreateSchemaReferenceId = type =>
        type.Type == typeof(MyApp.ICell)
            ? "MyAppCell"
            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
});
```

## Target Frameworks

- .NET 10
- .NET 11

## Installation

```bash
dotnet add package Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema
```

## Usage

Add the storage schemas, and register the `System.Text.Json` converters they describe: those of [`Pure.RelationalSchema.Storage.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.RelationalSchema.Storage.Abstractions.Serialization.System), of [`Pure.RelationalSchema.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.Serialization.System) for the columns, tables and schemas, and of [`Pure.Primitives.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.Primitives.Abstractions.Serialization.System), which write names and cell values as strings:

```csharp
using System.Text.Json.Serialization;
using Pure.Primitives.Abstractions.Serialization.System;
using Pure.RelationalSchema.Abstractions.Serialization.System;
using Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema;
using Pure.RelationalSchema.Storage.Abstractions.Serialization.System;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddRelationalSchemaStorage());

builder.Services.ConfigureHttpJsonOptions(options =>
{
    foreach (JsonConverter converter in new PrimitiveConverters())
    {
        options.SerializerOptions.Converters.Add(converter);
    }

    foreach (JsonConverter converter in new RelationalSchemaConverters())
    {
        options.SerializerOptions.Converters.Add(converter);
    }

    foreach (JsonConverter converter in new RelationalSchemaStorageConverters())
    {
        options.SerializerOptions.Converters.Add(converter);
    }
});
```

`AddRelationalSchemaStorage` already calls `AddRelationalSchema`; calling `AddRelationalSchema` as well, or `AddRelationalSchemaStorage` twice, gives the same document. MVC controllers use their own JSON options (`AddJsonOptions`); give them the same naming policy.

### Migrating from 0.1.0-preview.0.x

```diff
 builder.Services.AddOpenApi(options =>
 {
-    options.AddDocumentTransformer<StorageDataDocumentTransformer>();
+    options.AddRelationalSchemaStorage();
 });
```

## Dependencies

- [`Pure.RelationalSchema.Storage.Abstractions`](https://github.com/kudima03/Pure.RelationalSchema.Storage.Abstractions) — the types whose schemas are replaced
- [`Pure.RelationalSchema.Abstractions.OpenAPI.Schema`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema) — the schemas of `IColumn`, `ITable`, `ISchema` and the types they refer to
- [`Microsoft.AspNetCore.OpenApi`](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi) — `IOpenApiSchemaTransformer`
- [`Microsoft.OpenApi`](https://www.nuget.org/packages/Microsoft.OpenApi) — the OpenAPI document model
