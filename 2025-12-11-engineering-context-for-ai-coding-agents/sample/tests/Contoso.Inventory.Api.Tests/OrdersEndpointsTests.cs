using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Contoso.Inventory.Application;
using Contoso.Inventory.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Contoso.Inventory.Api.Tests;

// Runs the real endpoints in memory. Only the repository is replaced, so no database is needed.
public class OrdersEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IOrderRepository, InMemoryOrders>())).CreateClient();

    [Fact]
    public async Task A_placed_order_can_be_read_back()
    {
        HttpClient client = CreateClient();

        HttpResponseMessage created = await client.PostAsJsonAsync("/orders", new { Sku = "SKU-1", Quantity = 2 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        Order order = await client.GetFromJsonAsync<Order>(created.Headers.Location);
        Assert.Equal("SKU-1", order.Sku);
        Assert.Equal(2, order.Quantity);
    }

    [Fact]
    public async Task An_unknown_order_is_not_found()
    {
        HttpResponseMessage response = await CreateClient().GetAsync($"/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed class InMemoryOrders : IOrderRepository
    {
        private readonly ConcurrentDictionary<Guid, Order> _orders = new ConcurrentDictionary<Guid, Order>();

        public Task<Order> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(_orders.GetValueOrDefault(id));

        public Task AddAsync(Order order, CancellationToken ct)
        {
            _orders[order.Id] = order;
            return Task.CompletedTask;
        }
    }
}
