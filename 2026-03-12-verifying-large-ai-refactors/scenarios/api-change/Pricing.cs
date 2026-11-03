namespace Contoso.Pricing;

public static class PriceCalculator
{
    public static decimal Total(decimal unitPrice, int quantity, decimal discountPercent)
    {
        decimal gross = unitPrice * quantity;
        return gross - gross * discountPercent / 100m;
    }

    public static decimal Tax(decimal amount, decimal rate, bool roundToCents) =>
        roundToCents ? Math.Round(amount * rate, 2) : amount * rate;
}
