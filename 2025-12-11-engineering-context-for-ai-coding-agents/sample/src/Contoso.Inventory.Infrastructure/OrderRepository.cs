using System;
using System.Threading;
using System.Threading.Tasks;
using Contoso.Inventory.Application;
using Contoso.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace Contoso.Inventory.Infrastructure;

public sealed class OrderRepository(InventoryDbContext db) : IOrderRepository
{
    public Task<Order> FindAsync(Guid id, CancellationToken ct) => db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task AddAsync(Order order, CancellationToken ct)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
    }
}
