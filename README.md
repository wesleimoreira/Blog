# Blog

[![CI](https://github.com/wesleiMoreira/Blog/actions/workflows/ci.yml/badge.svg)](https://github.com/wesleiMoreira/Blog/actions/workflows/ci.yml)

Plataforma de blog em desenvolvimento contínuo, construída como projeto pessoal de estudo e portfólio. O foco atual é o back-end: uma API em ASP.NET Core organizada com Clean Architecture e princípios SOLID, com autenticação, persistência em SQL Server e testes automatizados, incluindo testes de integração.

## Stack

- C# e .NET 10
- ASP.NET Core (API) e OpenAPI
- Entity Framework Core com SQL Server
- ASP.NET Core Identity e autenticação JWT (Bearer)
- Clean Architecture e SOLID
- Testes automatizados (unitários e de integração)

## Arquitetura

A solução (`Blog.slnx`) é dividida em camadas:

- `Blog.API` — camada de apresentação: endpoints HTTP, autenticação e configuração da aplicação.
- `Blog.Application` — casos de uso e regras de aplicação.
- `Blog.Domain` — entidades e regras de domínio, sem dependência de infraestrutura.
- `Blog.Infrastructure` — persistência com Entity Framework Core, Identity e migrations.
- `tests/` — projetos de testes: `Blog.UnitTests`, `Blog.IntegrationTests` e `Blog.TestUtilities`.

## Como rodar

Pré-requisitos: SDK do .NET 10 e uma instância do SQL Server acessível.

1. Clone o repositório e entre na pasta do projeto.
2. Ajuste a connection string do SQL Server nas configurações da `Blog.API` (`appsettings`).
3. Aplique as migrations do Entity Framework Core, se necessário.
4. Execute a API:

```bash
dotnet restore
dotnet run --project Blog.API
```

## Testes

```bash
dotnet test
```

A suíte inclui testes unitários e de integração, com utilitários compartilhados em `Blog.TestUtilities`.

## Status

Projeto pessoal em evolução contínua, usado como laboratório de boas práticas de engenharia de software em .NET: arquitetura limpa, baixo acoplamento, segurança e testes automatizados. Ainda não há front-end nem demo pública.

## Licença

MIT.
