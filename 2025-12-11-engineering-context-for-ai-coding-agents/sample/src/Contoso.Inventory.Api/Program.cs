using Contoso.Inventory.Api.Orders;
using Contoso.Inventory.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddInventory(builder.Configuration.GetConnectionString("Inventory"));

WebApplication app = builder.Build();
app.MapOrders();
app.Run();

// Lets the tests start the application with WebApplicationFactory<Program>.
public partial class Program { }
