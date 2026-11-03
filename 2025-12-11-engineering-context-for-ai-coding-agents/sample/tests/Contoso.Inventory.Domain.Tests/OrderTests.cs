using System;
using Contoso.Inventory.Domain;
using Xunit;

namespace Contoso.Inventory.Domain.Tests;

public class OrderTests
{
    [Fact]
    public void Orders_with_the_same_values_are_equal()
    {
        Guid id = Guid.NewGuid();
        DateTimeOffset placedAt = new DateTimeOffset(2025, 12, 11, 9, 0, 0, TimeSpan.Zero);

        Assert.Equal(new Order(id, "SKU-1", 2, placedAt), new Order(id, "SKU-1", 2, placedAt));
    }
}
