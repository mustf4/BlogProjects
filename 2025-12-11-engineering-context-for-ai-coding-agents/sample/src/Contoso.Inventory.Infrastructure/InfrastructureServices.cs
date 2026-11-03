using System;
using Contoso.Inventory.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Contoso.Inventory.Infrastructure;

public static class InfrastructureServices
{
    // The one place where the application is wired to the database.
    public static IServiceCollection AddInventory(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<InventoryDbContext>(options => options.UseSqlServer(connectionString))
            .AddScoped<IOrderRepository, OrderRepository>()
            .AddScoped<OrderService>()
            .AddSingleton(TimeProvider.System);
}
