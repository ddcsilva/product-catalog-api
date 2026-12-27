# Catálogo de produtos API

[![CI](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml/badge.svg)](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue)](LICENSE)

API REST em C# para manter um catálogo de produtos. Qualquer pessoa pode consultar preços e filtrar produtos por categoria. Para cadastrar, alterar ou excluir itens, a API exige um JWT com o perfil `editor`.

Este é um projeto de estudo. A [origem do repositório](#origem-e-créditos) e o escopo da implementação atual estão documentados abaixo.

![Swagger UI com duas consultas públicas e três operações protegidas do catálogo](docs/swagger.png)

## Executar localmente

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). O SQLite roda no próprio processo da aplicação.

```bash
git clone https://github.com/ddcsilva/catalogo-produtos-api.git
cd catalogo-produtos-api
dotnet restore
dotnet user-jwts create --project src/Catalog.Api --role editor --valid-for 1h --output token
dotnet run --project src/Catalog.Api
```

Copie o token gerado antes de iniciar a API. Abra o [Swagger UI](http://localhost:5186/swagger), clique em **Authorize** e cole apenas o token. Para fazer somente consultas, pule a geração do JWT. O catálogo começa vazio.

O perfil local usa `http://localhost:5186` e o ambiente `Development`. O [documento OpenAPI](http://localhost:5186/swagger/v1/swagger.json) e o Swagger UI ficam disponíveis apenas nesse ambiente.

## Experimentar o catálogo

No Swagger, abra **POST /api/products**, clique em **Try it out** e envie o JSON abaixo.

```json
{
  "sku": "cf-250",
  "name": "Café torrado 250 g",
  "category": "Bebidas",
  "priceInCents": 1890
}
```

A resposta `201 Created` traz o produto com o SKU `CF-250` e o endereço do recurso no cabeçalho `Location`. O preço de R$ 18,90 é armazenado como 1890 centavos. Repetir a requisição retorna `409 Conflict` porque o SKU é único.

Em outro terminal, consulte a categoria sem enviar credenciais.

```bash
curl 'http://localhost:5186/api/products?category=Bebidas&offset=0&limit=10'
```

| Método | Rota | Operação | Sucesso |
| --- | --- | --- | --- |
| GET | `/api/products` | Listar em ordem de ID | 200 |
| GET | `/api/products/{id}` | Consultar por ID | 200 |
| POST | `/api/products` | Cadastrar | 201 |
| PUT | `/api/products/{id}` | Substituir todos os campos do cadastro | 204 |
| DELETE | `/api/products/{id}` | Excluir | 204 |

- `category` compara o nome exato da categoria e diferencia maiúsculas de minúsculas. A categoria é um campo do produto.
- `offset` indica quantos itens pular e começa em 0. `limit` aceita de 1 a 100 e vale 20 por padrão.
- O SKU começa com uma letra ou um dígito e aceita até 32 caracteres entre letras ASCII, dígitos e hífens. O cadastro converte letras em maiúsculas.
- Nome e categoria são obrigatórios e aceitam até 120 e 60 caracteres, respectivamente. O preço deve ser um número inteiro positivo em centavos.

Erros usam `ProblemDetails`. A API retorna `400` para dados inválidos, `401` para token ausente ou inválido, `403` para perfil sem permissão, `404` para produto inexistente e `409` para SKU duplicado.

## Implementação e testes

[Catalog.Api](src/Catalog.Api) usa ASP.NET Core 10 com controllers, Entity Framework Core e SQLite. A restrição de unicidade do SKU fica no banco para evitar duplicatas mesmo em cadastros simultâneos. O Swashbuckle gera a documentação interativa.

[Catalog.Tests](tests/Catalog.Tests) usa xUnit e `WebApplicationFactory`. Cada teste executa requisições HTTP com banco SQLite temporário e chaves de teste geradas em memória.

```bash
dotnet build --configuration Release
dotnet test --configuration Release --no-build
dotnet package list --vulnerable --include-transitive
```

O [GitHub Actions](.github/workflows/ci.yml) verifica dependências diretas e transitivas, compila e executa os testes em cada push na `main` e em pull requests.

### Configuração local

- O EF Core cria `src/Catalog.Api/catalog.db` na primeira execução com `dotnet run`. A variável `ConnectionStrings__Catalog` permite escolher outro arquivo. A criação inicial usa `EnsureCreatedAsync` e não atualiza esquemas existentes.
- O comando `dotnet user-jwts` guarda a chave de desenvolvimento fora do repositório. Gere outro token quando o anterior expirar. Mantenha tokens e chaves em sigilo.
- O exemplo foi preparado para uso local. Antes de expô-lo em rede, configure HTTPS, hosts permitidos, um emissor confiável de tokens e a audiência da API. O projeto não inclui um servidor de identidade.

## Origem e créditos

O [commit inicial de 4 de junho de 2023](https://github.com/ddcsilva/catalogo-produtos-api/tree/ff3656e42a71b30e4c6e44ae3bffb1a6eb0a1f68), de Danilo Silva, continha apenas o README, o arquivo de exclusões do Git e a licença MIT. O README identificava o curso [.NET 6 WEB API - Do zero ao avançado](https://www.udemy.com/course/net-6-web-api-do-zero-ao-avancado/), de Stephany Henrique de Almeida Batista, na Udemy.

A API atual é uma implementação nova para o portfólio, inspirada nos temas de cadastro de produtos, persistência e autenticação do curso. O repositório original não continha código das aulas. A versão atual usa [.NET 10 LTS](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) porque o suporte ao .NET 6 terminou.

[Licença MIT](LICENSE) · Copyright © 2023 Danilo Silva.
