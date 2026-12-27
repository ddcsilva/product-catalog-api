namespace Catalog.Api;

internal static class DemoProducts
{
    public static async Task SeedAsync(CatalogDb db)
    {
        db.Products.AddRange(
            Create("FON-001", "Fone Bluetooth", "Eletrônicos", 34990),
            Create("GAR-002", "Garrafa térmica", "Acessórios", 8990),
            Create("MOC-003", "Mochila urbana", "Acessórios", 21900),
            Create("LUM-004", "Luminária de mesa", "Casa", 15990),
            Create("TEN-005", "Tênis casual", "Calçados", 28990),
            Create("CAM-006", "Câmera digital", "Eletrônicos", 249900),
            Create("CAN-007", "Caneca de cerâmica", "Casa", 4990),
            Create("SOM-008", "Caixa de som portátil", "Eletrônicos", 19900),
            Create("REL-009", "Relógio clássico", "Acessórios", 38900),
            Create("OCU-010", "Óculos de sol", "Acessórios", 14990),
            Create("MOU-011", "Mouse sem fio", "Eletrônicos", 12500),
            Create("CAD-012", "Caderno espiral", "Papelaria", 2990));
        await db.SaveChangesAsync();
    }

    private static Product Create(string sku, string name, string category, int priceInCents)
    {
        var product = new Product();
        product.Apply(new ProductInput { Sku = sku, Name = name, Category = category, PriceInCents = priceInCents });
        return product;
    }
}
