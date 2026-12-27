using Microsoft.EntityFrameworkCore;

namespace Catalog.Api;

public sealed class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
    }
}

public sealed class Product
{
    public int Id { get; private set; }
    public string Sku { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public int PriceInCents { get; private set; }

    public void Apply(ProductInput input)
    {
        Sku = input.Sku.ToUpperInvariant();
        Name = input.Name.Trim();
        Category = input.Category.Trim();
        PriceInCents = input.PriceInCents;
    }
}
