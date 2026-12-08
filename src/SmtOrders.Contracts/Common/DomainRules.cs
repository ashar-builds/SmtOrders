namespace SmtOrders.Contracts.Common;

public static class DomainRules
{
    public const int DescriptionMaxLength = 200;

    public const int DimensionPrecision = 18;

    public const int DimensionScale = 3;

    public const string MinimumDimension = "0.001";

    public const string MaximumDimension = "1000";

    public const int MinimumQuantity = 1;

    public const int MaximumQuantity = 100_000;

    public const int DefaultPageSize = 20;

    public const int MaximumPageSize = 100;

    public const int MaximumPage = 1_000_000;

    /// <summary>The most boards or components that one request can select, add or remove.</summary>
    public const int MaximumSelectionChange = 100;
}
