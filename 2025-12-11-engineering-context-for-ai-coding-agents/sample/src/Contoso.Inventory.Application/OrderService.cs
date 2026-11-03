using System;
using System.Threading;
using System.Threading.Tasks;
using Contoso.Inventory.Domain;

namespace Contoso.Inventory.Application;

public sealed class OrderService(IOrderRepository orders, TimeProvider time)
{
    public async Task<Order> PlaceAsync(string sku, int quantity, CancellationToken ct)
    {
        Order order = new Order(Guid.NewGuid(), sku, quantity, time.GetUtcNow());
        await orders.AddAsync(order, ct);
        return order;
    }

    public Task<Order> FindAsync(Guid id, CancellationToken ct) => orders.FindAsync(id, ct);
}
