using Contoso.Inventory.Infrastructure;
using Contoso.Inventory.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "Contoso Inventory Worker");
builder.Services.AddInventory(builder.Configuration.GetConnectionString("Inventory"));
builder.Services.AddHostedService<StockReconciler>();
builder.Build().Run();
