using MediatR;
using Sales.Sample.Application.Items;

namespace Sales.Sample.Api.Endpoints;

public sealed record CreateSampleItemRequest(string? Name, decimal Price);

public static class SampleEndpoints
{
    public static IEndpointRouteBuilder MapSampleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sample/items");

        // POST: crea un ítem. La lectura posterior es eventualmente consistente (ver docs).
        group.MapPost("/", async (CreateSampleItemRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var id = await sender.Send(new CreateSampleItem(request.Name ?? string.Empty, request.Price), cancellationToken);
            return Results.Created($"/api/sample/items/{id}", new { id });
        });

        // GET: lista los ítems del tenant desde el modelo de lectura (MongoDB) con caché (Redis).
        group.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetSampleItems(), cancellationToken)));

        return app;
    }
}
