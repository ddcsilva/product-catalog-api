using System.Net;
using System.Net.Http.Json;
using Catalog.Api;
using Xunit;

namespace Catalog.Tests;

public sealed class FrontendTests
{
    [Fact]
    public async Task FrontendServesLocalAssets()
    {
        using var factory = new CatalogFactory();
        using var client = factory.Client();
        var home = await client.GetStringAsync("/");
        Assert.Contains("catalog.js", home);
        Assert.Contains("catalog.css", home);
        foreach (var path in new[] { "catalog.js", "catalog.css", "icons.svg", "box.svg", "produtos.png", "fonts/dm-sans.woff2" })
        {
            Assert.NotEmpty(await client.GetByteArrayAsync("/" + path));
        }
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/appsettings.json")).StatusCode);
    }

    [Fact]
    public async Task EditorAccessChecksRole()
    {
        using var factory = new CatalogFactory();
        using var guest = factory.Client();
        using var viewer = factory.Client("viewer");
        using var editor = factory.Client("editor");

        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/editor")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/editor")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await editor.GetAsync("/api/editor")).StatusCode);
    }

    [Theory]
    [InlineData("Development", true, 12)]
    [InlineData("Development", false, 0)]
    [InlineData("Production", true, 0)]
    public async Task DemoProductsRequireOptInAndDevelopment(string environment, bool seedDemo, int expected)
    {
        using var factory = new CatalogFactory(environment, seedDemo);
        using var client = factory.Client();
        var products = await client.GetFromJsonAsync<ProductResponse[]>("/api/products");

        Assert.NotNull(products);
        Assert.Equal(expected, products.Length);
        Assert.Equal(expected, products.Select(p => p.Sku).Distinct().Count());
        Assert.All(products, product => Assert.True(product.PriceInCents > 0));
    }
}
