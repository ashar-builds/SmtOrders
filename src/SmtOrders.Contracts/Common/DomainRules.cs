namespace SmtOrders.Contracts.Common;

public static class DomainRules
{
    public const int DescriptionMaxLength = 200;

    public const int DimensionPrecision = 18;

    public const int DimensionScale = 3;

    public const string MinimumDimension = "0.001";

    public const string MaximumDimension = "999999999999999.999";

    public const int MinimumQuantity = 1;
}
