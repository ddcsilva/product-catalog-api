using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Catalog.Api;
using Xunit;

namespace Catalog.Tests;

public sealed class ProductsTests : IDisposable
{
    private const string Route = "/api/products";
    private readonly CatalogFactory factory = new();
    private static readonly ProductInput Coffee = new()
    {
        Sku = "cf-1",
        Name = " Café ",
        Category = " Bebidas ",
        PriceInCents = 1290
    };

    [Fact]
    public async Task ProductLifecycle()
    {
        using var editor = factory.Client("editor");
        using var reader = factory.Client();
        Assert.Empty((await reader.GetFromJsonAsync<ProductResponse[]>(Route))!);
        var result = await editor.PostAsJsonAsync(Route, Coffee);
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        var expected = new ProductResponse(1, "CF-1", "Café", "Bebidas", 1290);
        Assert.Equal(expected, await result.Content.ReadFromJsonAsync<ProductResponse>());
        var url = result.Headers.Location;
        Assert.Equal($"{Route}/1", url?.AbsolutePath);
        Assert.Equal(expected, await reader.GetFromJsonAsync<ProductResponse>(url));

        var updated = Coffee with { Sku = "ch-2", Name = "Chocolate", Category = "Doces", PriceInCents = 700 };
        Assert.Equal(HttpStatusCode.NoContent, (await editor.PutAsJsonAsync(url, updated)).StatusCode);
        Assert.Equal(new ProductResponse(1, "CH-2", "Chocolate", "Doces", 700),
            await reader.GetFromJsonAsync<ProductResponse>(url));
        Assert.Equal(HttpStatusCode.NoContent, (await editor.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await reader.GetAsync(url)).StatusCode);
        Assert.Empty((await reader.GetFromJsonAsync<ProductResponse[]>(Route))!);
    }

    [Fact]
    public async Task MissingProduct()
    {
        using var client = factory.Client("editor");
        const string url = Route + "/42";
        await AssertProblem(await client.GetAsync(url), HttpStatusCode.NotFound);
        await AssertProblem(await client.PutAsJsonAsync(url, Coffee), HttpStatusCode.NotFound);
        await AssertProblem(await client.DeleteAsync(url), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DuplicateSku()
    {
        using var client = factory.Client("editor");
        var first = await Create(client, Coffee);
        var second = await Create(client, Coffee with { Sku = "cf-2" });
        var duplicate = Coffee with { Sku = "CF-1", Name = "Outro" };
        await AssertProblem(await client.PostAsJsonAsync(Route, duplicate), HttpStatusCode.Conflict);
        await AssertProblem(await client.PutAsJsonAsync($"{Route}/{second.Id}", duplicate), HttpStatusCode.Conflict);
        Assert.Equal(new[] { first, second }, await client.GetFromJsonAsync<ProductResponse[]>(Route));
    }

    [Fact]
    public async Task InvalidProduct()
    {
        using var client = factory.Client("editor");
        var original = await Create(client, Coffee);
        ProductInput[] invalid =
        [
            Coffee with { Sku = "" }, Coffee with { Sku = "-1" }, Coffee with { Sku = "a b" },
            Coffee with { Sku = new string('a', 33) }, Coffee with { Name = "  " },
            Coffee with { Name = new string('n', 121) }, Coffee with { Category = "  " },
            Coffee with { Category = new string('c', 61) }, Coffee with { PriceInCents = 0 },
            Coffee with { PriceInCents = -1 }
        ];
        foreach (var input in invalid)
        {
            await AssertProblem(await client.PostAsJsonAsync(Route, input), HttpStatusCode.BadRequest);
            await AssertProblem(await client.PutAsJsonAsync($"{Route}/1", input), HttpStatusCode.BadRequest);
        }
        await AssertProblem(await client.PostAsJsonAsync(Route, new { }), HttpStatusCode.BadRequest);
        Assert.Equal(original, Assert.Single((await client.GetFromJsonAsync<ProductResponse[]>(Route))!));
    }

    [Fact]
    public async Task FieldLimits()
    {
        using var client = factory.Client("editor");
        var min = await Create(client, new ProductInput { Sku = "1", Name = "a", Category = "b", PriceInCents = 1 });
        Assert.Equal(1, min.PriceInCents);
        var max = await Create(client, new ProductInput
        {
            Sku = new string('X', 32),
            Name = new string('n', 120),
            Category = new string('c', 60),
            PriceInCents = int.MaxValue
        });
        Assert.Equal(int.MaxValue, max.PriceInCents);
        Assert.Equal(new[] { min, max }, await client.GetFromJsonAsync<ProductResponse[]>(Route));
    }

    [Fact]
    public async Task FilterAndPage()
    {
        using var client = factory.Client("editor");
        var first = await Create(client, Coffee);
        var second = await Create(client, Coffee with { Sku = "B", Category = "Doces" });
        var third = await Create(client, Coffee with { Sku = "C" });
        Assert.Equal(new[] { first, second, third },
            await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?limit=100&offset=0"));
        Assert.Equal(new[] { third },
            await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?category=Bebidas&offset=1&limit=1"));
        Assert.Equal(new[] { first }, await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?limit=1"));
        Assert.Empty((await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?offset=3"))!);
        Assert.Empty((await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?category=bebidas"))!);
    }

    [Fact]
    public async Task DefaultPage()
    {
        using var client = factory.Client("editor");
        for (var i = 1; i <= 21; i++)
        {
            await Create(client, Coffee with { Sku = $"P-{i}" });
        }

        var page = await client.GetFromJsonAsync<ProductResponse[]>(Route);
        Assert.Equal(Enumerable.Range(1, 20), page!.Select(item => item.Id));
        var lastPage = await client.GetFromJsonAsync<ProductResponse[]>($"{Route}?offset=20");
        Assert.Equal(21, Assert.Single(lastPage!).Id);
        await AssertProblem(await client.GetAsync($"{Route}?category={new string('a', 61)}"),
            HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("limit=0")]
    [InlineData("limit=101")]
    [InlineData("offset=-1")]
    [InlineData("offset=abc")]
    public async Task InvalidWindow(string query)
    {
        using var client = factory.Client();
        await AssertProblem(await client.GetAsync($"{Route}?{query}"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task WritesRequireEditor()
    {
        using var editor = factory.Client("editor");
        var original = await Create(editor, Coffee);
        using var anonymous = factory.Client();
        using var viewer = factory.Client("viewer");
        using var wrongAudience = factory.Client("editor", "another-api");
        using var foreignIssuer = new CatalogFactory();
        using var wrongKey = foreignIssuer.Client("editor");
        using var untrusted = factory.Client();
        untrusted.DefaultRequestHeaders.Authorization = wrongKey.DefaultRequestHeaders.Authorization;
        foreach (var client in new[] { anonymous, viewer, wrongAudience, untrusted })
        {
            var expected = client == viewer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
            await AssertProblem(await client.PostAsJsonAsync(Route, Coffee with { Sku = "A" }), expected);
            await AssertProblem(await client.PutAsJsonAsync($"{Route}/1", Coffee with { Name = "B" }), expected);
            await AssertProblem(await client.DeleteAsync($"{Route}/1"), expected);
        }
        Assert.Equal(original, Assert.Single((await anonymous.GetFromJsonAsync<ProductResponse[]>(Route))!));
    }

    [Fact]
    public async Task OpenApiIsDevelopmentOnly()
    {
        const string path = "/swagger/v1/swagger.json";
        using var client = factory.Client();
        var document = await client.GetFromJsonAsync<JsonElement>(path);
        var products = document.GetProperty("paths").GetProperty(Route);
        var list = products.GetProperty("get");
        Assert.True(list.GetProperty("responses").TryGetProperty("200", out _));
        Assert.False(list.TryGetProperty("security", out _));
        Assert.True(products.GetProperty("post").GetProperty("security")[0].TryGetProperty("Bearer", out _));
        var input = document.GetProperty("components").GetProperty("schemas").GetProperty("ProductInput");
        Assert.Equal(32, input.GetProperty("properties").GetProperty("sku").GetProperty("maxLength").GetInt32());
        using var production = new CatalogFactory("Production");
        using var publicClient = production.Client();
        Assert.Equal(HttpStatusCode.NotFound, (await publicClient.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await publicClient.GetAsync("/swagger/index.html")).StatusCode);
    }

    private static async Task<ProductResponse> Create(HttpClient client, ProductInput input)
    {
        var response = await client.PostAsJsonAsync(Route, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductResponse>())!;
    }

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
    }

    public void Dispose() => factory.Dispose();
}
