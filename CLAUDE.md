# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

All `dotnet` commands must be run from the `./src` directory.

```bash
dotnet restore
dotnet build --no-restore -warnaserror
dotnet test --no-build                        # run xUnit tests
dotnet format --verify-no-changes             # check code style (CI enforces this)
dotnet csharpier check .                      # check csharpier style (CI enforces this)
dotnet format && dotnet csharpier format .    # auto-fix code style
dotnet pack --configuration Release -p:Version=<version> --output .
```

CI additionally passes `-p:AssemblyVersion` (pinned to the major) and `-p:FileVersion`; see `.github/workflows/publish-nuget.yml`.

## Architecture

This is a NuGet library targeting `net10.0` and `net11.0` with **one public entry point**: `AddRelationalSchemaStorage`, an extension method of `OpenApiOptions` (`RelationalSchemaStorageOpenApiOptionsExtensions`). It calls `AddRelationalSchema` of `Pure.RelationalSchema.Abstractions.OpenAPI.Schema` and registers the internal `RelationalSchemaStorageSchemaTransformer`, an `IOpenApiSchemaTransformer` (from `Microsoft.AspNetCore.OpenApi`).

ASP.NET Core describes the `Pure.RelationalSchema.Storage.Abstractions` interfaces (`ICell`, `IRow`, `IStoredTableDataSet`, `IStoredSchemaDataSet`) by reflection, or as `{}` when the converters of `Pure.RelationalSchema.Storage.Abstractions.Serialization.System` are registered, and writes a collection of them without `items`. The schema transformer:

- recognises the four types by `context.JsonTypeInfo.Type == typeof(...)`, so an application's own types with the same short names are never touched (the package references `Pure.RelationalSchema.Storage.Abstractions` for this);
- replaces their schemas in place with the shapes the converters write: `ICell` as `{ Value }`, `IRow` as an array of `{ Column, Cell }`, `IStoredTableDataSet` as `{ TableSchema, Rows }` and `IStoredSchemaDataSet` as `{ Schema, Datasets }`. These are the property names of the converters' JSON models, converted by `context.JsonTypeInfo.Options.PropertyNamingPolicy` (`policy?.ConvertName(name) ?? name`): camelCase in a default ASP.NET Core app, PascalCase without a policy;
- refers to the other storage types and to `IColumn`, `ITable` and `ISchema` through `context.GetOrCreateSchemaAsync(typeof(...))`, which runs the schema transformers for them (the relational ones come from `AddRelationalSchema`) and which ASP.NET Core turns into a `$ref` to a component named by `CreateSchemaReferenceId` and adds to the document. Do not set an `OpenApiSchemaReference` there: ASP.NET Core's reference resolution inlines the target of a reference set by a schema transformer;
- sets `items` (collections) or `additionalProperties` (`JsonTypeInfoKind.Dictionary`) of any other schema whose `JsonTypeInfo.ElementType` is one of the four types the same way.

Registering it twice, or together with `AddRelationalSchema`, gives the same document. If the JSON format of the serialization package or the abstractions change, update the schemas, the `Expected/Components.json` snapshot and the README together.

**AOT:** `IsAotCompatible = true`. The schemas are built in code, anew on each call, without reflection.

**Package validation:** `EnablePackageValidation = true` with `PackageValidationBaselineVersion = 0.1.0-preview.0.4.0`. Breaking API changes fail the build; `CompatibilitySuppressions.xml` holds the accepted removal of `StorageDataDocumentTransformer`.

**Publishing:** triggered by pushing a semver tag (e.g. `1.0.0`). The tag becomes the `PackageVersion`. The workflow publishes to both NuGet.org and GitHub Packages.

**Tests:** xUnit project under `./src/Tests/`, targeting net11.0. All tests run an in-memory application set up as the README tells (`OpenApiApplication`, on `TestServer`: primitive, relational schema and storage converters registered, `AddRelationalSchemaStorage`, one `POST /request` endpoint per test), unless a test configures the JSON or OpenAPI options otherwise:

- `RelationalSchemaStorageOpenApiOptionsExtensionsTests`: the generated document against `Expected/Components.json`, every `$ref` resolving, naming policies, collections and dictionaries, registering twice or with `AddRelationalSchema`, and component names from `CreateSchemaReferenceId`
- `SameNameTypesTests`: an application's own `ICell` (`Domain/`), alone and together with the stored one
- `SerializationConformanceTests`: the JSON the converters write for each stored type (`SampleDataSet`, built from the published `Pure.RelationalSchema` and `Pure.RelationalSchema.Storage` records), checked against the application's own document for each naming policy. The JSON is serialized as the declared interface type with the application's JSON options (`OpenApiApplication.WrittenAsync`): a minimal API endpoint writes an interface-typed result as its runtime type, which bypasses the storage converters.

The test project is on `Microsoft.NET.Sdk`, so it sets `InterceptorsNamespaces` for the `AddOpenApi` source generator; without it the build fails with CS9137. CI requires ≥ 14 % line coverage (warning at 99 %) and ≥ 98 % mutation score (dotnet-stryker, Complete level).

## Code Style

Enforced via `.editorconfig` and `dotnet format --verify-no-changes` in CI:

- No `var` — always use explicit types
- No expression-bodied methods, constructors, operators, or local functions (expression bodies allowed only on properties, indexers, accessors, and lambdas)
- Private fields: `_camelCase` prefix required
- File-scoped namespaces required (`namespace Foo;` not `namespace Foo { }`)
- Max line length: 90 characters
- `using` directives must be placed outside the namespace

## Commit Messages

Do not mention Claude or AI assistance in commit messages.
