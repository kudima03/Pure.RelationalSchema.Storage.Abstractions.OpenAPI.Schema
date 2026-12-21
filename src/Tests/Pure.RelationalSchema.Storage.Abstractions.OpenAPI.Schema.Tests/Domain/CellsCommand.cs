using StoredCell = Pure.RelationalSchema.Storage.Abstractions.ICell;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>
/// A request body that holds a stored cell and the application's own type with the same
/// short name.
/// </summary>
public sealed record CellsCommand(StoredCell Stored, ICell Own);
