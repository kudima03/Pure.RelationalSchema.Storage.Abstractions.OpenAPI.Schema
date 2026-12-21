namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>An application's own type with the short name of a stored data type.</summary>
public interface ICell
{
    public int Row { get; }

    public int Column { get; }
}
