using System.ComponentModel.DataAnnotations;

namespace Catalog.Api;

public sealed record ProductInput
{
    [Required, StringLength(32, MinimumLength = 1), RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9-]*$")]
    public required string Sku { get; init; }

    [Required, StringLength(120, MinimumLength = 1)]
    public required string Name { get; init; }

    [Required, StringLength(60, MinimumLength = 1)]
    public required string Category { get; init; }

    [Required, Range(1, int.MaxValue)]
    public required int PriceInCents { get; init; }
}

public sealed record ProductResponse(int Id, string Sku, string Name, string Category, int PriceInCents)
{
    public static ProductResponse From(Product product) =>
        new(product.Id, product.Sku, product.Name, product.Category, product.PriceInCents);
}
