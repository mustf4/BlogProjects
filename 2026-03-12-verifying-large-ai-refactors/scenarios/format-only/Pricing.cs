namespace Contoso.Pricing;

/// <summary>Price calculations. Reformatted by an assistant: no behavior change intended.</summary>
public static class PriceCalculator
{
    // Total after the discount.
    public static decimal Total(decimal unitPrice,
                                int quantity,
                                decimal discountPercent)
    {
        decimal gross = unitPrice * quantity;

        return gross - gross * discountPercent / 100m;
    }

    public static decimal Tax(decimal amount, decimal rate)
        => amount * rate;
}
