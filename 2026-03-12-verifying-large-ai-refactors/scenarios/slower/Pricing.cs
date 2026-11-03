namespace Contoso.Pricing;

public static class PriceCalculator
{
    public static decimal Total(decimal unitPrice, int quantity, decimal discountPercent)
    {
        decimal gross = decimal.Parse((unitPrice * quantity).ToString(System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
        return gross - gross * discountPercent / 100m;
    }

    public static decimal Tax(decimal amount, decimal rate) => amount * rate;
}
