# Catálogo de produtos API

[![CI](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml/badge.svg)](https://github.com/ddcsilva/catalogo-produtos-api/actions/workflows/ci.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue)](LICENSE)

API REST em C# com uma interface web responsiva para gerenciar produtos. Qualquer pessoa pode consultar preços e filtrar produtos por categoria. Para cadastrar, alterar ou excluir itens, a API exige um JWT com o perfil `editor`.

Este é um projeto de estudo. A [origem do repositório](#origem-e-créditos) e o escopo da implementação atual estão documentados abaixo.

![Catálogo em grade com busca, filtros e ações de edição](docs/catalogo.png)

## Executar localmente

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). A interface e a API rodam no mesmo processo. Não é necessário instalar Node.js nem um servidor de banco de dados.

```bash
git clone https://github.com/ddcsilva/catalogo-produtos-api.git
cd catalogo-produtos-api
dotnet restore
dotnet user-jwts create --project src/Catalog.Api --role editor --valid-for 1h --output token
dotnet run --project src/Catalog.Api --launch-profile Demo
```

Abra o [catálogo](http://localhost:5186). Para apenas consultar produtos, pule o comando `dotnet user-jwts`. Para alterar dados, copie o token gerado e cole em **Acesso de editor**. A página mantém o token em memória até você sair ou recarregar a aba. Se gerar o primeiro token com a API já em execução, reinicie a aplicação para carregar a chave.

### Demonstração

O perfil `Demo` cria `src/Catalog.Api/demo.db` com 12 produtos fictícios na primeira execução. As alterações persistem entre sessões. O comando `dotnet run --project src/Catalog.Api` usa o banco normal, que começa vazio e fica separado dos exemplos.

1. Busque por nome ou SKU, selecione uma categoria e ordene por preço. Alterne entre grade e lista.
2. Clique em um produto para consultar seus dados por ID.
3. Com acesso de editor, use **Novo produto**, informe um preço em reais, como `18,90`, e salve. O formulário converte o valor para centavos.
4. Use o lápis para editar ou a lixeira para excluir. A exclusão pede confirmação.

A [interface](src/Catalog.Api/wwwroot) usa HTML, CSS e JavaScript sem dependências externas em tempo de execução. Para este catálogo pequeno, a página consulta a API em lotes de 100 itens e aplica busca, filtros, ordenação e paginação no navegador. As ilustrações geradas com IA ficam vinculadas aos SKUs de exemplo. Os demais itens usam um ícone padrão. A fonte DM Sans é distribuída sob a [licença SIL OFL](src/Catalog.Api/wwwroot/fonts/OFL.txt).

## Experimentar a API pelo Swagger

O [Swagger UI](http://localhost:5186/swagger) e o [documento OpenAPI](http://localhost:5186/swagger/v1/swagger.json) ficam disponíveis apenas em `Development`. Clique em **Authorize** no Swagger e cole o token antes de enviar operações de escrita.

![Swagger UI com duas consultas públicas e três operações protegidas do catálogo](docs/swagger.png)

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
| GET | `/api/editor` | Validar o perfil do editor na interface | 204 |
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

- No perfil padrão, o EF Core cria `src/Catalog.Api/catalog.db` na primeira execução. A variável `ConnectionStrings__Catalog` permite escolher outro arquivo. A criação inicial usa `EnsureCreatedAsync` e não atualiza esquemas existentes.
- O comando `dotnet user-jwts` guarda a chave de desenvolvimento fora do repositório. Gere outro token quando o anterior expirar. Mantenha tokens e chaves em sigilo.
- O exemplo foi preparado para uso local. Antes de expô-lo em rede, configure HTTPS, hosts permitidos, um emissor confiável de tokens e a audiência da API. O projeto não inclui um servidor de identidade.

## Origem e créditos

O [commit inicial de 4 de junho de 2023](https://github.com/ddcsilva/catalogo-produtos-api/tree/ff3656e42a71b30e4c6e44ae3bffb1a6eb0a1f68), de Danilo Silva, continha apenas o README, o arquivo de exclusões do Git e a licença MIT. O README identificava o curso [.NET 6 WEB API - Do zero ao avançado](https://www.udemy.com/course/net-6-web-api-do-zero-ao-avancado/), de Stephany Henrique de Almeida Batista, na Udemy.

A API atual é uma implementação nova para o portfólio, inspirada nos temas de cadastro de produtos, persistência e autenticação do curso. O repositório original não continha código das aulas. A versão atual usa [.NET 10 LTS](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) porque o suporte ao .NET 6 terminou.

[Licença MIT](LICENSE) · Copyright © 2023 Danilo Silva.
