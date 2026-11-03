# AI Expense Classifier

**🇬🇧 English** | [🇪🇸 Español](README.es.md)

[![CI](https://github.com/19Emiliano98/ai-expense-classifier/actions/workflows/ci.yml/badge.svg)](https://github.com/19Emiliano98/ai-expense-classifier/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![MySQL](https://img.shields.io/badge/MySQL-8.4-4479A1)

A .NET 10 Web API that imports bank expenses from a CSV file, **classifies every expense with a Large Language Model**, stores the results in MySQL and exports an Excel report with a per-category summary.

The project is a portfolio piece focused on engineering practices: Clean Architecture, SOLID, a provider-agnostic AI integration, resilient error handling, automated tests (unit + integration with a real MySQL database), Docker and CI.

---

## Table of contents

- [The problem](#the-problem)
- [Features](#features)
- [Demo](#demo)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Getting started](#getting-started)
- [Using OpenAI or Azure OpenAI](#using-openai-or-azure-openai)
- [API usage](#api-usage)
- [Running the tests](#running-the-tests)
- [Design decisions](#design-decisions)
- [Project structure](#project-structure)
- [Roadmap](#roadmap)

---

## The problem

Bank exports list *what* you paid ("UBER *TRIP 4471", "CARREFOUR EXPRESS 0231") but not *why*. Categorizing hundreds of rows by hand is tedious, and rule-based matching breaks with every new merchant.

This API lets an LLM do the categorization:

1. Upload a CSV with `Date`, `Description` and `Amount`.
2. Every row is validated; invalid rows are reported without aborting the import.
3. Valid expenses are sent to the LLM **in batches** and assigned one of the configured categories.
4. If the model fails or answers with something invalid, the expense is stored as `Uncategorized` instead of breaking the import.
5. You can query, correct and export the results to Excel.

## Features

| Feature | Endpoint |
| --- | --- |
| Import a CSV and classify it with AI | `POST /api/expenses/import` |
| Paginated listing with category and date filters | `GET /api/expenses` |
| Total amount per category | `GET /api/expenses/summary` |
| Manual correction of the AI category | `PUT /api/expenses/{id}/category` |
| Excel export (detail + summary sheets) | `GET /api/expenses/export` |
| Available categories | `GET /api/categories` |
| Health check (database) | `GET /health` |
| Interactive API docs (Scalar) | `GET /scalar` |

Highlights:

- **Row-level validation** with CsvHelper: wrong formats, missing columns and invalid values are reported per row (`rowNumber` + error messages).
- **Swappable AI provider** through `Microsoft.Extensions.AI` (`IChatClient`): Ollama (default, runs locally), OpenAI or Azure OpenAI, selected by configuration.
- **Batch classification** with structured JSON responses, validated before use, and a graceful `Uncategorized` fallback.
- **Generic Excel generator** driven by attributes (`[ExcelColumn]`, `[ExcelIgnore]`, `[ExcelSheet]`) that can export *any* collection.
- **RFC 7807 Problem Details** for every error, produced by `IExceptionHandler` implementations.
- **Structured logging** with Serilog and source-generated `LoggerMessage` methods.

## Demo

> 📸 **Screenshots / GIF placeholder** — add your captures to `docs/images/` and reference them here.

<!-- ![Import and classification demo](docs/images/demo.gif) -->
<!-- ![Excel export](docs/images/excel-export.png) -->
<!-- ![Scalar API reference](docs/images/scalar.png) -->

## Tech stack

| Area | Technology |
| --- | --- |
| Runtime | .NET 10, C# (latest), ASP.NET Core Minimal APIs |
| AI | Microsoft.Extensions.AI (`IChatClient`), OllamaSharp, OpenAI .NET SDK |
| Default model | `llama3.2` running on Ollama |
| Persistence | EF Core 10, MySql.EntityFrameworkCore (official Oracle provider), MySQL 8.4, snake_case naming convention |
| CSV | CsvHelper |
| Excel | ClosedXML |
| Logging | Serilog |
| API docs | OpenAPI (Microsoft.AspNetCore.OpenApi) + Scalar |
| Testing | NUnit, NSubstitute, WebApplicationFactory, Testcontainers |
| DevOps | Docker (multi-stage), Docker Compose, GitHub Actions |
| Build hygiene | Central Package Management, `TreatWarningsAsErrors`, .NET analyzers, `.editorconfig` |

## Architecture

The solution follows **Clean Architecture**: dependencies always point inwards, and the domain knows nothing about databases, HTTP or AI providers.

```mermaid
flowchart LR
    client([HTTP client]) --> api

    subgraph api [ExpenseClassifier.Api]
        endpoints[Minimal API endpoints]
        errors[IExceptionHandler + ProblemDetails]
    end

    subgraph app [ExpenseClassifier.Application]
        usecases[Use cases<br/>Import · Query · Summary · Update · Export]
        ports[Ports<br/>IExpenseClassifier · IExpenseRepository<br/>IExpenseFileParser · IExcelExporter]
    end

    subgraph domain [ExpenseClassifier.Domain]
        entities[Expense · Category<br/>business rules]
    end

    subgraph infra [ExpenseClassifier.Infrastructure]
        ef[EF Core + MySQL provider]
        csv[CsvHelper parser]
        ai[LLM classifier<br/>IChatClient]
        excel[ClosedXML generic exporter]
    end

    endpoints --> usecases
    usecases --> ports
    usecases --> entities
    infra -. implements .-> ports
    ef --> db[(MySQL)]
    ai --> llm{{Ollama / OpenAI / Azure OpenAI}}
```

Import flow:

```mermaid
sequenceDiagram
    participant C as Client
    participant UC as ImportExpensesUseCase
    participant P as CSV parser
    participant D as Domain (Expense)
    participant AI as LLM classifier
    participant DB as MySQL

    C->>UC: POST /api/expenses/import (CSV)
    UC->>P: Parse rows
    P-->>UC: Valid rows + row errors
    UC->>D: Expense.Create(...) per row
    D-->>UC: Expenses (domain errors become row errors)
    loop every batch of N expenses
        UC->>AI: Classify batch (JSON in / JSON out)
        AI-->>UC: Categories or Uncategorized fallback
    end
    UC->>DB: Save expenses
    UC-->>C: Import summary + failed rows
```

| Project | Responsibility | Depends on |
| --- | --- | --- |
| `ExpenseClassifier.Domain` | Entities (`Expense`, `Category`), invariants and domain rules | nothing |
| `ExpenseClassifier.Application` | Use cases, ports (interfaces), DTOs, validation, Excel attributes | Domain |
| `ExpenseClassifier.Infrastructure` | EF Core, CSV parsing, AI client, Excel generation, options | Application |
| `ExpenseClassifier.Api` | HTTP endpoints, error handling, OpenAPI, logging, health checks | Application, Infrastructure |
| `ExpenseClassifier.UnitTests` | Domain, use cases, parser, Excel generator, classifier | all `src` projects |
| `ExpenseClassifier.IntegrationTests` | End-to-end HTTP tests against a real MySQL container | Api |

## Getting started

### Prerequisites

- [Docker](https://www.docker.com/) with Docker Compose v2.24+
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (only to run locally without Docker or to run the tests)

### Run everything with Docker

```bash
docker compose up --build
```

This starts:

| Service | Description | Port |
| --- | --- | --- |
| `api` | The Web API (applies EF Core migrations on startup) | `8080` |
| `mysql` | MySQL 8.4 (published on host port `3307` to avoid clashing with a local MySQL) | `3307` |
| `ollama` | Local LLM server | `11434` |
| `ollama-model` | One-shot job that downloads `llama3.2` before the API starts | – |

> The first start downloads the model (~2 GB), so it can take a few minutes. It is cached in a Docker volume afterwards.

Open **http://localhost:8080/scalar** to explore the API, then import the sample file:

```bash
curl -F "file=@samples/expenses.csv" http://localhost:8080/api/expenses/import
```

### Run the API locally with `dotnet run`

The development settings expect a local MySQL 8.x on `localhost:3306` (for example the one bundled with Laragon or MySQL Installer) and Ollama on `localhost:11434`.

1. Create the database and a dedicated user by running [`scripts/mysql/create-database.sql`](scripts/mysql/create-database.sql) as an administrator (MySQL Workbench or the `mysql` CLI). It creates the `expense_classifier` database and the `expense_app` user used by `appsettings.Development.json`. These credentials are for local development only.
2. Start Ollama and pull the model:

```bash
ollama pull llama3.2
```

3. Run the API (migrations are applied automatically on startup):

```bash
dotnet run --project src/ExpenseClassifier.Api
```

The API listens on `http://localhost:5080` (Scalar UI at `/scalar`).

To use a different MySQL server, override the connection string with user secrets instead of editing `appsettings.Development.json`:

```bash
dotnet user-secrets set "Database:ConnectionString" "Server=<host>;Port=3306;Database=expense_classifier;User=<user>;Password=<password>" --project src/ExpenseClassifier.Api
```

Alternatively, run only the infrastructure in Docker (`mysql` is exposed on port `3307`) and point the API at it:

```bash
docker compose up -d mysql ollama ollama-model
```

```bash
dotnet user-secrets set "Database:ConnectionString" "Server=localhost;Port=3307;Database=expense_classifier;User=expense_app;Password=expense_app;AllowPublicKeyRetrieval=True" --project src/ExpenseClassifier.Api
```

### Configuration

All settings use the Options pattern and are validated at startup (`ValidateOnStart`), so a misconfigured provider fails fast.

| Setting | Default | Description |
| --- | --- | --- |
| `Database:ConnectionString` | – | MySQL connection string (required) |
| `Database:ApplyMigrationsOnStartup` | `true` | Applies pending migrations when the API starts |
| `Ai:Provider` | `Ollama` | `Ollama`, `OpenAI` or `AzureOpenAI` |
| `Ai:Model` | `llama3.2` | Model name (or deployment name in Azure) |
| `Ai:Endpoint` | `http://localhost:11434` | Ollama URL, Azure resource URL or OpenAI-compatible endpoint |
| `Ai:ApiKey` | – | Required for OpenAI and Azure OpenAI |
| `Ai:BatchSize` | `20` | Expenses sent to the model per request |
| `Ai:RequestTimeout` | `00:02:00` | Timeout per batch; on timeout the batch falls back to `Uncategorized` |
| `Import:MaxFileSizeBytes` | `5242880` | Maximum CSV size (5 MB) |

Environment variables use double underscores, e.g. `Ai__Provider=OpenAI`.

## Using OpenAI or Azure OpenAI

The classifier depends only on `IChatClient`, so switching providers is purely configuration.

### OpenAI with Docker Compose

`docker-compose.openai.yml` overrides the AI settings and removes the dependency on Ollama:

```bash
cp .env.example .env
```

Set `OPENAI_API_KEY` (and optionally `OPENAI_MODEL`) in `.env`, then start only the API and its database:

```bash
docker compose -f docker-compose.yml -f docker-compose.openai.yml up --build api
```

### OpenAI when running locally

```bash
dotnet user-secrets set "Ai:Provider" "OpenAI" --project src/ExpenseClassifier.Api
```

```bash
dotnet user-secrets set "Ai:Model" "gpt-4o-mini" --project src/ExpenseClassifier.Api
```

```bash
dotnet user-secrets set "Ai:Endpoint" "" --project src/ExpenseClassifier.Api
```

```bash
dotnet user-secrets set "Ai:ApiKey" "<your-openai-api-key>" --project src/ExpenseClassifier.Api
```

### Azure OpenAI

Azure OpenAI is consumed through its OpenAI-compatible `v1` endpoint, so no extra SDK is needed:

| Setting | Value |
| --- | --- |
| `Ai:Provider` | `AzureOpenAI` |
| `Ai:Endpoint` | `https://<your-resource>.openai.azure.com/` |
| `Ai:Model` | Your deployment name |
| `Ai:ApiKey` | Your Azure OpenAI key |

## API usage

### Import a CSV

The file must contain the columns `Date`, `Description` and `Amount` (any order, case-insensitive, `,` or `;` as delimiter). Supported date formats: `yyyy-MM-dd`, `dd/MM/yyyy`, `d/M/yyyy`.

```bash
curl -F "file=@samples/expenses-with-errors.csv" http://localhost:8080/api/expenses/import
```

Example response (shortened):

```json
{
  "totalRows": 7,
  "importedCount": 2,
  "failedCount": 5,
  "classifiedByAiCount": 2,
  "uncategorizedCount": 0,
  "failedRows": [
    { "rowNumber": 3, "errors": ["Date '2026-13-01' is not a valid date. Supported formats: yyyy-MM-dd, dd/MM/yyyy, d/M/yyyy."] },
    { "rowNumber": 4, "errors": ["Description is required."] },
    { "rowNumber": 5, "errors": ["Amount 'abc' is not a valid number. Use '.' as decimal separator."] },
    { "rowNumber": 6, "errors": ["Expense amount must be greater than zero."] },
    { "rowNumber": 7, "errors": ["Expense date cannot be in the future."] }
  ],
  "expenses": [
    {
      "id": "0199d0c4-7a51-7c2e-9a51-3f7a2c1e8b10",
      "date": "2026-09-01",
      "description": "Weekly groceries",
      "amount": 54.20,
      "category": "Food",
      "classificationSource": "Ai",
      "importedAt": "2026-10-10T19:45:12.345+00:00"
    }
  ]
}
```

`classificationSource` is `Ai`, `Fallback` (the model failed or answered something invalid) or `Manual`.

### Query expenses

```bash
curl "http://localhost:8080/api/expenses?page=1&pageSize=10&category=food&from=2026-09-01&to=2026-09-30"
```

```json
{
  "items": [ { "id": "…", "date": "2026-09-28", "description": "Supermarket fruit and vegetables", "amount": 23.65, "category": "Food", "classificationSource": "Ai", "importedAt": "…" } ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 7,
  "totalPages": 1,
  "hasNextPage": false
}
```

### Summary per category

```bash
curl "http://localhost:8080/api/expenses/summary?from=2026-09-01&to=2026-09-30"
```

```json
{
  "totalAmount": 1156.14,
  "expenseCount": 30,
  "categories": [
    { "category": "Shopping", "expenseCount": 4, "totalAmount": 252.39, "share": 0.2183 },
    { "category": "Transport", "expenseCount": 6, "totalAmount": 214.25, "share": 0.1853 },
    { "category": "Food", "expenseCount": 7, "totalAmount": 205.70, "share": 0.1779 }
  ]
}
```

### Correct a category

```bash
curl -X PUT "http://localhost:8080/api/expenses/<expense-id>/category" \
     -H "Content-Type: application/json" \
     -d '{ "category": "Health" }'
```

Unknown categories return `400` with the list of valid ones; unknown expenses return `404`. Both as Problem Details:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found.",
  "status": 404,
  "detail": "Expense '3fa85f64-5717-4562-b3fc-2c963f66afa6' was not found.",
  "instance": "PUT /api/expenses/3fa85f64-5717-4562-b3fc-2c963f66afa6/category",
  "traceId": "00-…"
}
```

### Export to Excel

```bash
curl -o expenses.xlsx "http://localhost:8080/api/expenses/export?from=2026-09-01&to=2026-09-30"
```

The workbook contains:

- **Expenses** – one row per expense with typed dates and amounts, frozen header, auto-filter and a `SUM` totals row.
- **Summary** – count, total and share per category, with a totals row.

## Running the tests

```bash
dotnet test ExpenseClassifier.slnx
```

| Suite | What it covers | Requirements |
| --- | --- | --- |
| `ExpenseClassifier.UnitTests` | Domain rules, use cases (NSubstitute mocks), CSV parser, generic Excel exporter, LLM classifier with a mocked `IChatClient` (valid, invalid, partial, timeout and failing responses), options validation | none |
| `ExpenseClassifier.IntegrationTests` | Full HTTP pipeline through `WebApplicationFactory`, real MySQL 8.4 via Testcontainers, migrations, Problem Details, Excel output. The AI is replaced by a deterministic fake `IChatClient` | Docker running |

Run only the unit tests:

```bash
dotnet test tests/ExpenseClassifier.UnitTests
```

The GitHub Actions pipeline (`.github/workflows/ci.yml`) restores, builds (warnings as errors), runs both suites with coverage on every push and pull request, and builds the Docker image.

## Design decisions

### Why Clean Architecture?

The interesting part of this project, deciding what an expense *is*, should not depend on whether the data comes from a CSV, lives in MySQL or is classified by Llama or GPT. Keeping those details at the edges gives:

- **Testability** – use cases are tested with NSubstitute mocks of their ports; no database or LLM is needed.
- **Replaceable infrastructure** – the classifier, the parser and the exporter are interfaces in `Application`. Adding an `.xlsx` importer or a different LLM touches only `Infrastructure`.
- **Business rules in one place** – `Expense` guards its own invariants (positive amount, no future dates, description length) and rules such as *"an AI classification can never override a manual correction"*. Rows that break domain rules are reported per row, exactly like CSV format errors.

Small, focused use case classes (`ImportExpensesUseCase`, `GetExpensesUseCase`, …) are used instead of a mediator library to keep the flow explicit and dependency-free.

### Why `IChatClient` (Microsoft.Extensions.AI)?

`IChatClient` is the vendor-neutral abstraction for chat models in .NET. The classifier only knows `IChatClient`; a small factory decides which implementation to create from `AiOptions`:

- **Ollama** (`OllamaApiClient` from OllamaSharp) – free, private and offline; ideal for a demo that must run with `docker compose up`.
- **OpenAI** and **Azure OpenAI** (`OpenAIClient(...).AsIChatClient()`) – better quality when needed. Azure uses its OpenAI-compatible `v1` endpoint, so the same SDK serves both.

Because it is a standard abstraction, the pipeline also gets middleware for free (`.UseLogging()`), and tests can mock it with NSubstitute or replace it with a deterministic fake.

**Reliability with LLMs:**

- Expenses are sent in **batches** (`Ai:BatchSize`) to avoid one request per row.
- Every batch is sent with a **batch-specific JSON Schema** (`ChatResponseFormat.ForJsonSchema`, temperature `0`): the array must contain exactly one item per expense, `id` is restricted to the batch ids and `category` to the configured categories. Ollama compiles the schema into a grammar, so the model cannot loop or invent values. This was added after testing with the real `llama3.2`: with plain JSON mode a batch of 20 sometimes looped (`{"id":20,"category":"Other"}` repeated until the token limit) and timed out; with the schema the same 30 rows are classified 30/30.
- Output tokens are **capped per batch** (`MaxOutputTokens`), so a degenerate answer fails in seconds instead of waiting for the timeout.
- The response is **validated**: the JSON object is extracted even if wrapped in Markdown, unknown categories and missing or extra ids are detected, and category names are normalized case-insensitively.
- **Failures never break an import**: invalid JSON, HTTP errors or timeouts make the affected expenses fall back to `Uncategorized` (`classificationSource = Fallback`) and are logged as structured errors. Only a client-side cancellation is propagated.

### How the generic Excel generator works

The exporter is the reusable centerpiece of the project. It turns **any** `IEnumerable<T>` into a well-formatted worksheet, configured declaratively on the row type:

```csharp
[ExcelSheet("Expenses")]
public sealed record ExpenseExportRow
{
    [ExcelIgnore]
    public required Guid Id { get; init; }

    [ExcelColumn("Date", Order = 1, Format = "yyyy-mm-dd", Width = 12)]
    public required DateOnly Date { get; init; }

    [ExcelColumn("Amount", Order = 4, Format = "#,##0.00", Width = 14, Aggregate = ExcelAggregate.Sum)]
    public required decimal Amount { get; init; }
}
```

```csharp
var workbook = excelExporter.CreateWorkbook()
    .AddSheet(expenses.Select(ExpenseExportRow.From))
    .AddSheet(summary.Select(CategorySummaryExportRow.From))
    .Build();
```

Design points:

- **Abstractions live in `Application`** (`IExcelExporter`, `IExcelWorkbookBuilder` and the attributes), with no ClosedXML dependency. DTOs can be decorated without leaking infrastructure concerns; ClosedXML is an implementation detail.
- **Convention over configuration** – without attributes, every public property is exported in declaration order, headers are humanized (`TotalAmount` → `Total Amount`) and sensible formats are applied by type (dates, decimals). Even anonymous types work.
- **Attributes for everything else** – header text, order, number format, fixed width (or auto-fit with a cap) and an optional aggregate (`Sum`, `Average`, `Count`, `Min`, `Max`) that adds a totals row with real Excel formulas.
- **Reflection runs once per type** – `ExcelSheetLayout<T>` builds the column metadata and **compiles expression-tree getters** the first time a type is used, caching them in a static generic field (`Lazy<T>`). Writing rows then costs a delegate call per cell instead of reflection.
- **Typed cells** – a small converter maps `DateOnly`, `DateTimeOffset`, enums, numerics and nulls to native Excel values, so sorting and formulas work in the generated file.
- **Fluent, deferred builder** – `AddSheet<T>` validates the type immediately (fail fast) but writes nothing until `Build()`, which creates, fills and disposes the `XLWorkbook` in one place. Sheet names are sanitized to Excel rules (31 chars, no `[]:*?/\`) and de-duplicated.

### Other decisions

- **Minimal APIs with `TypedResults`** keep endpoints thin and make OpenAPI metadata precise.
- **Exceptions to Problem Details**: use cases throw meaningful exceptions (`RequestValidationException`, `NotFoundException`, `InvalidImportFileException`, `DomainException`); `ApplicationExceptionHandler` maps them to `400/404/422`, and `UnhandledExceptionHandler` logs anything else and returns a generic `500`.
- **Options pattern with validation** (`DataAnnotations` + a custom `IValidateOptions<AiOptions>`) so invalid provider settings stop the app at startup instead of at the first request.
- **`TimeProvider`** is injected for testable timestamps, and IDs are time-ordered `Guid.CreateVersion7` values for index-friendly inserts.
- **EF Core**: Fluent configurations, seed data for the default categories, `snake_case` table and column names, an explicit case-insensitive collation for category names, UTC `datetime(6)` timestamps, and migrations applied at startup (configurable).
- **MySQL provider**: the official `MySql.EntityFrameworkCore` provider is used because it already supports EF Core 10. Only `DependencyInjection.ConfigureDbContext` and the migrations are provider-specific, so moving to another relational database is a contained change.
- **Central Package Management**, analyzers and `TreatWarningsAsErrors` keep the build strict and versions consistent.

## Project structure

```text
.
├── .github/workflows/ci.yml
├── samples/                         # Example CSV files
├── scripts/mysql/                   # Local database and user creation
├── src/
│   ├── ExpenseClassifier.Domain/          # Entities and business rules
│   ├── ExpenseClassifier.Application/     # Use cases, ports, DTOs, Excel attributes
│   ├── ExpenseClassifier.Infrastructure/  # EF Core, CSV, AI, Excel
│   │   ├── Ai/
│   │   ├── Excel/
│   │   ├── Import/
│   │   └── Persistence/ (DbContext, configurations, repositories, migrations)
│   └── ExpenseClassifier.Api/             # Endpoints, error handling, Dockerfile
├── tests/
│   ├── ExpenseClassifier.UnitTests/
│   └── ExpenseClassifier.IntegrationTests/
├── docker-compose.yml
├── docker-compose.openai.yml
├── Directory.Build.props
└── Directory.Packages.props
```

## Roadmap

- Authentication and per-user expenses.
- Background processing (queue + status endpoint) for very large files.
- Caching of known merchant → category pairs to reduce LLM calls.
- Learning from manual corrections (few-shot examples in the prompt).
- Parallel batch classification for remote providers.
- OpenTelemetry traces and metrics.
