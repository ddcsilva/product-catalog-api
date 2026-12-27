using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Api;

[ApiController]
[Route("api/products")]
[Tags("Produtos")]
public sealed class ProductsController(CatalogDb db) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Listar produtos e filtrar por categoria")]
    [ProducesResponseType<ProductResponse[]>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    public async Task<ActionResult<ProductResponse[]>> List(
        CancellationToken cancellationToken,
        [FromQuery, StringLength(60)] string? category = null,
        [FromQuery, Range(0, int.MaxValue)] int offset = 0,
        [FromQuery, Range(1, 100)] int limit = 20)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category == category.Trim());
        }

        return await query.OrderBy(p => p.Id).Skip(offset).Take(limit)
            .Select(p => ProductResponse.From(p)).ToArrayAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    [EndpointSummary("Consultar um produto pelo ID")]
    [ProducesResponseType<ProductResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<ProductResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return product is null ? NotFound() : ProductResponse.From(product);
    }

    [HttpPost]
    [Authorize(Roles = "editor")]
    [EndpointSummary("Cadastrar um produto")]
    [ProducesResponseType<ProductResponse>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<ProductResponse>> Create(ProductInput input, CancellationToken cancellationToken)
    {
        var product = new Product();
        db.Products.Add(product);
        var error = await Save(product, input, cancellationToken);
        return error ?? CreatedAtAction(nameof(Get), new { id = product.Id }, ProductResponse.From(product));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "editor")]
    [EndpointSummary("Substituir os dados de um produto")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Update(int id, ProductInput input, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([id], cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        return await Save(product, input, cancellationToken) ?? NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "editor")]
    [EndpointSummary("Excluir um produto")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await db.Products.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private async Task<ActionResult?> Save(Product product, ProductInput input, CancellationToken cancellationToken)
    {
        product.Apply(input);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // SQLITE_CONSTRAINT_UNIQUE also covers simultaneous requests for the same SKU.
            return Problem(statusCode: 409, title: "Já existe um produto com esse SKU.");
        }
    }
}
