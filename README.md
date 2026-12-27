# Product Catalog API

![ASP.NET Core 10](https://img.shields.io/badge/ASP.NET%20Core%2010-57606A?style=flat)
![SQLite](https://img.shields.io/badge/SQLite-57606A?style=flat)
[![CI](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml/badge.svg)](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml)
[![MIT license](https://img.shields.io/badge/License-MIT-57606A?style=flat)](LICENSE)

Browse products, compare prices and filter by category in a responsive web interface or through a REST API. Anyone can read the catalog. Creating, updating and deleting products requires a JWT with the `editor` role.

[Getting started](#getting-started) · [API example](#usage) · [Technical decisions](#technical-decisions) · [Origin and credits](#origin-and-credits)

![The catalog grid shows eight sample products with prices in Brazilian reais, category filters and editing controls](docs/catalogo.png)

## Features

- Search by name or SKU, sort by price and switch between grid and list views.
- Select a product to fetch its details by ID. Editors can update the product or confirm its deletion.
- Try the full workflow with 12 fictional products in a separate SQLite database. Changes persist across restarts.

## Tech stack

| Component | Technology | Role |
| --- | --- | --- |
| [API](src/Catalog.Api) | C#, ASP.NET Core 10 | HTTP controllers, input validation and JWT authorization |
| Storage | Entity Framework Core, SQLite | Product queries, persistence and SKU uniqueness |
| [Web interface](src/Catalog.Api/wwwroot) | HTML, CSS, JavaScript | Search, price formatting and product forms |
| API documentation | Swashbuckle, OpenAPI | Interactive requests in Swagger UI |
| [Integration tests](tests/Catalog.Tests) | xUnit, WebApplicationFactory | HTTP requests against an isolated application and database |

## Getting started

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). ASP.NET Core serves the interface and the API in one process. The demo runs without Node.js or a separate database server.

```sh
git clone https://github.com/ddcsilva/catalogo-produtos-api.git
cd catalogo-produtos-api
dotnet restore
dotnet run --project src/Catalog.Api --launch-profile Demo
```

Open [the catalog](http://localhost:5186). On the first run, search for `FON-001` and select **Fone Bluetooth** to see its price, category, SKU and ID. The interface is in Brazilian Portuguese.

### Enable editing

Stop the app with `Ctrl+C`. From the repository root, generate a development token and copy the output before restarting the demo.

```sh
dotnet user-jwts create --project src/Catalog.Api --role editor --valid-for 1h --output token
dotnet run --project src/Catalog.Api --launch-profile Demo
```

1. Select **Acesso de editor**, paste the token and click **Entrar**. The page keeps it in memory until you select **Sair do editor** or reload the tab.
2. Select **Novo produto** and enter a name, a unique SKU, a category and a price in Brazilian reais. The form converts `18,90` to 1,890 cents.
3. Click **Salvar produto**. Use the pencil to edit the entry or the trash icon to delete it.

The SDK stores the signing key outside the repository. Restarting after generating the first token lets the API load that key. Generate a new token when the previous one expires. Keep both tokens and signing keys private.

## Usage

In `Development`, open [Swagger UI](http://localhost:5186/swagger) or inspect the [OpenAPI document](http://localhost:5186/swagger/v1/swagger.json). In Swagger, select **Authorize**, paste only the editor token, then open **POST /api/products** and select **Try it out**.

```json
{
  "sku": "cf-250",
  "name": "Café torrado 250 g",
  "category": "Bebidas",
  "priceInCents": 1890
}
```

Select **Execute**. If the SKU is available, the API returns `201 Created` with the normalized SKU `CF-250` and the product URL in the `Location` header. Repeating the request returns `409 Conflict`.

In another terminal, fetch the category without a token. The result should include the coffee you just added.

```sh
curl 'http://localhost:5186/api/products?category=Bebidas&offset=0&limit=10'
```

<details>
<summary>Endpoints, validation rules and error responses</summary>

| Method | Route | Operation | Access | Success |
| --- | --- | --- | --- | --- |
| GET | `/api/products` | List products by ascending ID | Public | 200 |
| GET | `/api/products/{id}` | Fetch one product | Public | 200 |
| GET | `/api/editor` | Check editor access for the web interface | Editor | 204 |
| POST | `/api/products` | Create a product | Editor | 201 |
| PUT | `/api/products/{id}` | Replace all editable fields | Editor | 204 |
| DELETE | `/api/products/{id}` | Delete a product | Editor | 204 |

- `category` matches the product's category exactly, including case, after trimming surrounding spaces.
- `offset` skips a nonnegative number of products and defaults to 0. `limit` accepts 1 to 100 and defaults to 20.
- A SKU starts with an ASCII letter or digit and contains up to 32 ASCII letters, digits or hyphens. The API converts letters to uppercase.
- Name and category are required and allow up to 120 and 60 characters respectively. `priceInCents` must be a positive 32-bit integer.

The API uses `ProblemDetails` for errors. Expect `400` for invalid input, `401` for a missing or invalid token, `403` for insufficient permissions, `404` for a missing product and `409` for a duplicate SKU.

The interface uses `GET /api/editor` to check the role. Swagger lists the five product operations.

![Swagger UI lists two public product queries and three protected write operations](docs/swagger.png)

</details>

## Technical decisions

**Enforce SKU uniqueness in SQLite.** A [unique index](src/Catalog.Api/CatalogDb.cs) prevents two simultaneous requests from creating the same SKU. The [controller](src/Catalog.Api/ProductsController.cs) maps the constraint violation to `409 Conflict` for both creates and updates.

**Keep browsing local for a small catalog.** The [web client](src/Catalog.Api/wwwroot/catalog.js) fetches batches of 100 products, then searches, filters, sorts and paginates in the browser. This makes accent-insensitive search possible without another request. The initial download grows with the whole catalog.

### Local configuration

- The `Demo` profile seeds `src/Catalog.Api/demo.db` only when it creates the database in `Development`. Restarting the app preserves edits and deletions.
- Run `dotnet run --project src/Catalog.Api` to use the default profile. Its separate `src/Catalog.Api/catalog.db` starts empty. Set `ConnectionStrings__Catalog` to choose a different SQLite connection string.
- `EnsureCreatedAsync` creates the initial schema. It does not migrate existing databases.
- This example targets local use. Before exposing it on a network, configure HTTPS, allowed hosts, a trusted token issuer and the API audience. The project does not include an identity server.

## Tests

From the repository root, build the solution, run the integration tests and check direct and transitive dependencies for known vulnerabilities.

```sh
dotnet build --configuration Release
dotnet test --configuration Release --no-build
dotnet package list --vulnerable --include-transitive
```

The tests cover the product lifecycle, validation, duplicate SKUs, pagination, authorization, static assets and demo data. Each test uses a temporary SQLite database and in-memory signing keys. The [GitHub Actions workflow](.github/workflows/ci.yml) audits dependencies, builds and runs tests on pushes to `main` and on pull requests.

## Origin and credits

[Danilo Silva's initial commit on June 4, 2023](https://github.com/ddcsilva/catalogo-produtos-api/tree/ff3656e42a71b30e4c6e44ae3bffb1a6eb0a1f68) contained only a README, `.gitignore` and the MIT license. The README referenced the Udemy course [.NET 6 WEB API - Do zero ao avançado](https://www.udemy.com/course/net-6-web-api-do-zero-ao-avancado/) by Stephany Henrique de Almeida Batista.

The original repository contained no course source code. The current API and web interface were built for this portfolio study, drawing on the course topics of product management, persistence and authentication. The implementation uses [.NET 10 LTS](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) because .NET 6 reached the end of support.

The demo pairs AI-generated images with sample SKUs. Other products use a default icon. DM Sans is distributed under the [SIL Open Font License](src/Catalog.Api/wwwroot/fonts/OFL.txt).

[Danilo Silva](https://github.com/ddcsilva) · [MIT License](LICENSE) · Copyright © 2023 Danilo Silva
