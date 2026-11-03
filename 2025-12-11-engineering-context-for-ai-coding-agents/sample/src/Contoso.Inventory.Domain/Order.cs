using System;

namespace Contoso.Inventory.Domain;

public sealed record Order(Guid Id, string Sku, int Quantity, DateTimeOffset PlacedAt);
