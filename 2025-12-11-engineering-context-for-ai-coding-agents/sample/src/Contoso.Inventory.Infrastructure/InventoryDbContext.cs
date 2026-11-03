using Contoso.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace Contoso.Inventory.Infrastructure;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
