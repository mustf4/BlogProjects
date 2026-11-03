using System;
using System.Threading;
using Contoso.Inventory.Application;
using Contoso.Inventory.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Contoso.Inventory.Api.Orders;

public static class OrdersEndpoints
{
    public sealed record PlaceOrder(string Sku, int Quantity);

    public static IEndpointRouteBuilder MapOrders(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder orders = app.MapGroup("/orders");

        orders.MapGet("/{id:guid}", async (Guid id, OrderService service, CancellationToken ct) =>
            await service.FindAsync(id, ct) is Order order ? Results.Ok(order) : Results.NotFound());

        orders.MapPost("/", async (PlaceOrder request, OrderService service, CancellationToken ct) =>
        {
            Order order = await service.PlaceAsync(request.Sku, request.Quantity, ct);
            return Results.Created($"/orders/{order.Id}", order);
        });

        return app;
    }
}
