using System.Text.Json;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>An application's own naming policy, unlike any built-in one.</summary>
public sealed class PrefixedNamingPolicy : JsonNamingPolicy
{
    public override string ConvertName(string name)
    {
        return $"pure_{name.ToUpperInvariant()}";
    }
}
