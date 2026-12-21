using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pure.Primitives.Abstractions.Serialization.System;
using Pure.RelationalSchema.Abstractions.Serialization.System;
using Pure.RelationalSchema.Storage.Abstractions.Serialization.System;

namespace Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// An in-memory ASP.NET Core application set up as the README tells: the primitive,
/// relational schema and storage converters registered, then the given JSON options,
/// and the storage schemas added, unless the OpenAPI options are configured otherwise.
/// Its one endpoint, <c>POST /request</c>, is the given handler.
/// </summary>
internal sealed record OpenApiApplication
{
    private readonly Delegate _handler;

    private readonly Action<JsonSerializerOptions> _json;

    private readonly Action<OpenApiOptions> _configure;

    public OpenApiApplication(Delegate handler)
        : this(handler, _ => { }) { }

    public OpenApiApplication(Delegate handler, Action<JsonSerializerOptions> json)
        : this(handler, json, options => options.AddRelationalSchemaStorage()) { }

    public OpenApiApplication(
        Delegate handler,
        Action<JsonSerializerOptions> json,
        Action<OpenApiOptions> configure
    )
    {
        _handler = handler;
        _json = json;
        _configure = configure;
    }

    public async Task<JsonObject> DocumentAsync()
    {
        string json = await RunAsync(client => client.GetStringAsync("/openapi/v1.json"));

        return JsonNode.Parse(json)!.AsObject();
    }

    /// <summary>
    /// The JSON that the application's converters write for the value the handler
    /// returns, serialized as the handler's declared return type.
    /// </summary>
    /// <remarks>
    /// Minimal APIs write an interface-typed result as its runtime type, which bypasses
    /// the storage converters, so the value is serialized here with the application's
    /// JSON options instead of through the endpoint.
    /// </remarks>
    public async Task<JsonNode> WrittenAsync()
    {
        await using WebApplication application = Build();
        JsonSerializerOptions options = application
            .Services.GetRequiredService<IOptions<JsonOptions>>()
            .Value.SerializerOptions;

        return JsonSerializer.SerializeToNode(
            _handler.DynamicInvoke(),
            _handler.Method.ReturnType,
            options
        )!;
    }

    private async Task<string> RunAsync(Func<HttpClient, Task<string>> request)
    {
        await using WebApplication application = Build();
        _ = application.MapOpenApi();
        _ = application.MapPost("/request", _handler);

        await application.StartAsync();

        using HttpClient client = application.GetTestClient();
        string json = await request(client);

        await application.StopAsync();

        return json;
    }

    private WebApplication Build()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.ConfigureHttpJsonOptions(options =>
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

            _json(options.SerializerOptions);
        });
        _ = builder.Services.AddOpenApi(_configure);

        return builder.Build();
    }
}
