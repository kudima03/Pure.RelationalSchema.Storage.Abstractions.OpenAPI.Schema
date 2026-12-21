# Changelog

All notable changes to Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema are documented here.

Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

---

## [0.1.0-preview.1.0.0] — 2026-12-21

### Added
- `AddRelationalSchemaStorage`, an extension method of `OpenApiOptions` that adds the storage schemas in one call. It also calls `AddRelationalSchema` of `Pure.RelationalSchema.Abstractions.OpenAPI.Schema`; calling both, or either twice, gives the same document.
- The items of a collection and the values of a dictionary of `ICell`, `IRow`, `IStoredTableDataSet` or `IStoredSchemaDataSet` now reference their components. Previously, with the converters registered, ASP.NET Core wrote them without items.

### Changed
- **Breaking:** `StorageDataDocumentTransformer` is removed. Replace the registration:
  ```diff
  - options.AddDocumentTransformer<StorageDataDocumentTransformer>();
  + options.AddRelationalSchemaStorage();
  ```
- The package now depends on `Pure.RelationalSchema.Storage.Abstractions` 0.1.0-preview.4.3.0, to recognise its types, and on `Pure.RelationalSchema.Abstractions.OpenAPI.Schema` 0.1.0-preview.1.0.0, for the schemas of the columns, tables and schemas.

### Fixed
- Property names now follow the `PropertyNamingPolicy` of the application's JSON options, as the converters of `Pure.RelationalSchema.Storage.Abstractions.Serialization.System` write them. Previously, they were always PascalCase, while a default ASP.NET Core application writes camelCase (`value`, `column`, `cell`, `tableSchema`, `rows`, `schema`, `datasets`). An application without a naming policy still gets PascalCase.
- The `IColumn`, `ITable` and `ISchema` components that the storage schemas reference are now added to the document, with the components they reference in turn. Previously, the document had references to components it did not contain.
- An application's own type named `ICell`, `IRow`, `IStoredTableDataSet` or `IStoredSchemaDataSet` keeps the schema ASP.NET Core generates for it. Previously, any component with one of these names was replaced.

## [0.1.0-preview.0.4.0] — 2026-11-11

### Added

- .NET 11 support: the package now targets net10.0 and net11.0.

## [0.1.0-preview.0.3.1] — 2026-10-31

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.3.0] — 2026-10-22

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.2.2] — 2026-09-10

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.2.1] — 2026-08-22

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.2.0] — 2026-08-14

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.1.2] — 2026-08-13

### Fixed

- Pinned `Microsoft.OpenApi` to 2.11.0 to resolve the NU1903 security advisory.

## [0.1.0-preview.0.1.1] — 2026-06-14

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.1.0] — 2026-05-14

### Added

- **`StorageDataDocumentTransformer`** — an `IOpenApiDocumentTransformer` that
  replaces the auto-generated OpenAPI schemas for `ICell`, `IRow`,
  `IStoredTableDataSet` and `IStoredSchemaDataSet` with schemas matching their
  actual JSON serialization output.
