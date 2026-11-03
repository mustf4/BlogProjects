using System;
using System.Threading;
using System.Threading.Tasks;
using Contoso.Inventory.Domain;

namespace Contoso.Inventory.Application;

// Implemented in Infrastructure. Application only knows the interface, so it never depends on EF Core.
public interface IOrderRepository
{
    Task<Order> FindAsync(Guid id, CancellationToken ct);

    Task AddAsync(Order order, CancellationToken ct);
}
