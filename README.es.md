# AI Expense Classifier

[🇬🇧 English](README.md) | **🇪🇸 Español**

[![CI](https://github.com/19Emiliano98/ai-expense-classifier/actions/workflows/ci.yml/badge.svg)](https://github.com/19Emiliano98/ai-expense-classifier/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![MySQL](https://img.shields.io/badge/MySQL-8.4-4479A1)

Una aplicación en .NET 10 que importa gastos bancarios desde un archivo CSV, **clasifica cada gasto con un modelo de lenguaje (LLM)**, guarda los resultados en MySQL y exporta un reporte de Excel con un resumen por categoría. Incluye una **API REST (controllers de ASP.NET Core MVC)** y una **interfaz web en Blazor** para subir archivos, revisar lo que decidió la IA y corregirlo.

Es un proyecto de portfolio enfocado en buenas prácticas de ingeniería: Clean Architecture, SOLID, una integración con IA independiente del proveedor, manejo de errores resiliente, tests automatizados (unitarios, de componentes y de integración contra una base MySQL real), Docker y CI.

> **▶ ¿Querés probarlo?** Seguí la **[guía de demo paso a paso](docs/DEMO.es.md)**: corre en tu propia computadora, gratis, con un solo comando. No hace falta saber programar ni tener API keys.

![Dashboard](docs/images/dashboard.jpg)

---

## Contenido

- [El problema](#el-problema)
- [Funcionalidades](#funcionalidades)
- [Demo](#demo)
- [Stack tecnológico](#stack-tecnológico)
- [Arquitectura](#arquitectura)
- [Cómo empezar](#cómo-empezar)
- [Usar OpenAI o Azure OpenAI](#usar-openai-o-azure-openai)
- [Uso de la API](#uso-de-la-api)
- [Ejecutar los tests](#ejecutar-los-tests)
- [Decisiones de diseño](#decisiones-de-diseño)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Próximos pasos](#próximos-pasos)

---

## El problema

Los extractos bancarios dicen *qué* pagaste ("UBER *TRIP 4471", "CARREFOUR EXPRESS 0231") pero no *en qué*. Categorizar cientos de filas a mano es tedioso, y las reglas fijas se rompen con cada comercio nuevo.

Esta API deja que un LLM haga la categorización:

1. Subís un CSV con `Date`, `Description` y `Amount`.
2. Cada fila se valida; las filas inválidas se informan sin cortar la importación.
3. Los gastos válidos se envían al LLM **en lotes** y se les asigna una de las categorías configuradas.
4. Si el modelo falla o responde algo inválido, el gasto se guarda como `Uncategorized` en lugar de romper la importación.
5. Podés revisar, corregir y exportar los resultados a Excel, desde la interfaz web o desde la API.

## Funcionalidades

### Interfaz web (Blazor)

| Página | Qué podés hacer |
| --- | --- |
| **Dashboard** (`/`) | Total gastado, cantidad de gastos, categoría principal y el desglose del gasto por categoría, con filtro por fechas. Exportación a Excel. |
| **Import CSV** (`/import`) | Subir un archivo y ver, fila por fila, la categoría que asignó la IA, además de las filas rechazadas y el motivo. |
| **Expenses** (`/expenses`) | Listado paginado con filtros por categoría y fechas. Cambiar cualquier categoría desde la misma tabla: la corrección se guarda y queda marcada como `Manual`. Exportación a Excel. |

### API REST

| Funcionalidad | Endpoint |
| --- | --- |
| Importar un CSV y clasificarlo con IA | `POST /api/expenses/import` |
| Listado paginado con filtros por categoría y fechas | `GET /api/expenses` |
| Total por categoría | `GET /api/expenses/summary` |
| Corrección manual de la categoría asignada por la IA | `PUT /api/expenses/{id}/category` |
| Exportación a Excel (hojas de detalle y resumen) | `GET /api/expenses/export` |
| Categorías disponibles | `GET /api/categories` |
| Health check (base de datos) | `GET /health` |
| Documentación interactiva de la API (Scalar) | `GET /scalar` |

Puntos destacados:

- **Validación por fila** con CsvHelper: formatos incorrectos, columnas faltantes y valores inválidos se informan por fila (`rowNumber` + mensajes de error).
- **Proveedor de IA intercambiable** mediante `Microsoft.Extensions.AI` (`IChatClient`): Ollama (por defecto, corre en tu máquina), OpenAI o Azure OpenAI, elegido por configuración.
- **Clasificación por lotes** con respuestas JSON estructuradas, validadas antes de usarse, y un respaldo a `Uncategorized` que nunca rompe la importación.
- **Generador de Excel genérico** basado en atributos (`[ExcelColumn]`, `[ExcelIgnore]`, `[ExcelSheet]`) capaz de exportar *cualquier* colección.
- **Problem Details (RFC 7807)** para todos los errores, generados por implementaciones de `IExceptionHandler`.
- **Logging estructurado** con Serilog y métodos `LoggerMessage` generados en compilación.

## Demo

**Importación:** cada fila válida la clasifica la IA; las filas inválidas se informan con el motivo y no cortan la importación.

![Resultado de la importación](docs/images/import.jpg)

**Gastos:** revisá las decisiones de la IA y corregilas desde la tabla. Las correcciones quedan marcadas como `Manual` y la IA nunca las pisa.

![Gastos](docs/images/expenses.jpg)

## Stack tecnológico

| Área | Tecnología |
| --- | --- |
| Runtime | .NET 10, C# (última versión), controllers de ASP.NET Core MVC (API REST) |
| Interfaz de usuario | Blazor Web App (Interactive Server), CSS propio, `HttpClient` tipado hacia la API |
| IA | Microsoft.Extensions.AI (`IChatClient`), OllamaSharp, SDK de OpenAI para .NET |
| Modelo por defecto | `llama3.2` corriendo en Ollama |
| Persistencia | EF Core 10, MySql.EntityFrameworkCore (proveedor oficial de Oracle), MySQL 8.4, nombres en snake_case |
| CSV | CsvHelper |
| Excel | ClosedXML |
| Logging | Serilog |
| Documentación de la API | OpenAPI (Microsoft.AspNetCore.OpenApi) + Scalar |
| Testing | NUnit, NSubstitute, bUnit, WebApplicationFactory, Testcontainers |
| DevOps | Docker (multi-stage), Docker Compose, GitHub Actions |
| Calidad de compilación | Central Package Management, `TreatWarningsAsErrors`, analizadores de .NET, `.editorconfig` |

## Arquitectura

La solución sigue **Clean Architecture**: las dependencias siempre apuntan hacia adentro y el dominio no sabe nada de bases de datos, HTTP ni proveedores de IA.

```mermaid
flowchart LR
    user([Navegador]) --> web
    client([Cliente HTTP]) --> api

    subgraph web [ExpenseClassifier.Web]
        pages[Páginas Blazor<br/>Dashboard · Import · Expenses]
        apiclient[HttpClient tipado]
    end

    subgraph api [ExpenseClassifier.Api]
        endpoints[Controllers MVC]
        errors[IExceptionHandler + ProblemDetails]
    end

    pages --> apiclient
    apiclient -- REST / JSON --> endpoints

    subgraph app [ExpenseClassifier.Application]
        usecases[Casos de uso<br/>Importar · Consultar · Resumen · Corregir · Exportar]
        ports[Puertos<br/>IExpenseClassifier · IExpenseRepository<br/>IExpenseFileParser · IExcelExporter]
    end

    subgraph domain [ExpenseClassifier.Domain]
        entities[Expense · Category<br/>reglas de negocio]
    end

    subgraph infra [ExpenseClassifier.Infrastructure]
        ef[EF Core + proveedor MySQL]
        csv[Parser CsvHelper]
        ai[Clasificador LLM<br/>IChatClient]
        excel[Exportador genérico ClosedXML]
    end

    endpoints --> usecases
    usecases --> ports
    usecases --> entities
    infra -. implementa .-> ports
    ef --> db[(MySQL)]
    ai --> llm{{Ollama / OpenAI / Azure OpenAI}}
```

Flujo de importación:

```mermaid
sequenceDiagram
    participant C as Cliente
    participant UC as ImportExpensesUseCase
    participant P as Parser CSV
    participant D as Dominio (Expense)
    participant AI as Clasificador LLM
    participant DB as MySQL

    C->>UC: POST /api/expenses/import (CSV)
    UC->>P: Parsear filas
    P-->>UC: Filas válidas + errores por fila
    UC->>D: Expense.Create(...) por fila
    D-->>UC: Gastos (los errores de dominio pasan a errores por fila)
    loop cada lote de N gastos
        UC->>AI: Clasificar lote (JSON de entrada / JSON de salida)
        AI-->>UC: Categorías o respaldo Uncategorized
    end
    UC->>DB: Guardar gastos
    UC-->>C: Resumen de la importación + filas fallidas
```

| Proyecto | Responsabilidad | Depende de |
| --- | --- | --- |
| `ExpenseClassifier.Domain` | Entidades (`Expense`, `Category`), invariantes y reglas de dominio | nada |
| `ExpenseClassifier.Application` | Casos de uso, puertos (interfaces), DTOs, validación, atributos de Excel | Domain |
| `ExpenseClassifier.Infrastructure` | EF Core, lectura de CSV, cliente de IA, generación de Excel, opciones | Application |
| `ExpenseClassifier.Api` | API REST con controllers MVC, manejo de errores, OpenAPI, logging, health checks | Application, Infrastructure |
| `ExpenseClassifier.Web` | Interfaz de usuario en Blazor; se comunica con la API solo por HTTP | nada (el contrato de la API) |
| `ExpenseClassifier.UnitTests` | Dominio, casos de uso, parser, generador de Excel, clasificador | todos los proyectos del back-end en `src` |
| `ExpenseClassifier.Web.Tests` | Componentes y páginas de Blazor (bUnit), cliente de la API | Web |
| `ExpenseClassifier.IntegrationTests` | Tests HTTP de punta a punta contra un contenedor MySQL real | Api |

## Cómo empezar

### Requisitos

- [Docker](https://www.docker.com/) con Docker Compose v2.24 o superior
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (solo para correr la API sin Docker o para ejecutar los tests)

### Levantar todo con Docker

```bash
docker compose up --build
```

Esto inicia:

| Servicio | Descripción | Puerto |
| --- | --- | --- |
| `web` | La interfaz de usuario en Blazor | `8081` |
| `api` | La API REST (aplica las migraciones de EF Core al iniciar) | `8080` |
| `mysql` | MySQL 8.4 (publicado en el puerto `3307` del host para no chocar con un MySQL local) | `3307` |
| `ollama` | Servidor local del LLM | `11434` |
| `ollama-model` | Tarea única que descarga `llama3.2` si todavía no está instalado (después funciona sin internet) | – |

> El primer arranque descarga el modelo (~2 GB), así que puede tardar unos minutos. Después queda guardado en un volumen de Docker.

Abrí **http://localhost:8081** para usar la aplicación: entrá a **Import CSV** y subí [`samples/expenses.csv`](samples/expenses.csv). La referencia de la API está en **http://localhost:8080/scalar**, y la misma importación funciona desde la línea de comandos:

```bash
curl -F "file=@samples/expenses.csv" http://localhost:8080/api/expenses/import
```

### Correr desde Visual Studio

Abrí `ExpenseClassifier.slnx` (la solución, no la carpeta) y elegí el perfil de inicio **API + Web** al lado del botón ▶: arranca los dos proyectos. La API escucha en `http://localhost:5080` y la interfaz en `http://localhost:5090`. MySQL y Ollama pueden correr en Docker con `docker compose up -d mysql ollama ollama-model` (ver la cadena de conexión más abajo).

### Correr la API localmente con `dotnet run`

La configuración de desarrollo espera un MySQL 8.x local en `localhost:3306` (por ejemplo el que trae Laragon o MySQL Installer) y Ollama en `localhost:11434`.

1. Creá la base de datos y un usuario dedicado ejecutando [`scripts/mysql/create-database.sql`](scripts/mysql/create-database.sql) como administrador (MySQL Workbench o la CLI `mysql`). Crea la base `expense_classifier` y el usuario `expense_app` que usa `appsettings.Development.json`. Estas credenciales son solo para desarrollo local.
2. Iniciá Ollama y descargá el modelo:

```bash
ollama pull llama3.2
```

3. Corré la API (las migraciones se aplican automáticamente al iniciar):

```bash
dotnet run --project src/ExpenseClassifier.Api
```

La API escucha en `http://localhost:5080` (interfaz de Scalar en `/scalar`). Iniciá la interfaz en otra terminal; toma la dirección de la API de `Api:BaseUrl`:

```bash
dotnet run --project src/ExpenseClassifier.Web
```

Para usar otro servidor MySQL, sobrescribí la cadena de conexión con user secrets en lugar de editar `appsettings.Development.json`:

```bash
dotnet user-secrets set "Database:ConnectionString" "Server=<host>;Port=3306;Database=expense_classifier;User=<usuario>;Password=<contraseña>" --project src/ExpenseClassifier.Api
```

Como alternativa, levantá solo la infraestructura en Docker (`mysql` se expone en el puerto `3307`) y apuntá la API hacia ella:

```bash
docker compose up -d mysql ollama ollama-model
```

```bash
dotnet user-secrets set "Database:ConnectionString" "Server=localhost;Port=3307;Database=expense_classifier;User=expense_app;Password=expense_app;AllowPublicKeyRetrieval=True" --project src/ExpenseClassifier.Api
```

### Configuración

Toda la configuración usa el patrón Options y se valida al iniciar (`ValidateOnStart`), así que un proveedor mal configurado falla de inmediato.

| Setting | Valor por defecto | Descripción |
| --- | --- | --- |
| `Database:ConnectionString` | – | Cadena de conexión a MySQL (obligatoria) |
| `Database:ApplyMigrationsOnStartup` | `true` | Aplica las migraciones pendientes al iniciar la API |
| `Ai:Provider` | `Ollama` | `Ollama`, `OpenAI` o `AzureOpenAI` |
| `Ai:Model` | `llama3.2` | Nombre del modelo (o del deployment en Azure) |
| `Ai:Endpoint` | `http://localhost:11434` | URL de Ollama, del recurso de Azure o de un endpoint compatible con OpenAI |
| `Ai:ApiKey` | – | Obligatoria para OpenAI y Azure OpenAI |
| `Ai:BatchSize` | `20` | Gastos enviados al modelo por cada pedido |
| `Ai:RequestTimeout` | `00:02:00` | Tiempo máximo por lote; si se agota, el lote pasa a `Uncategorized` |
| `Import:MaxFileSizeBytes` | `5242880` | Tamaño máximo del CSV (5 MB) |
| `Api:BaseUrl` (interfaz web) | `http://localhost:5080/` | Dirección de la API REST que usa la interfaz en Blazor |
| `Api:Timeout` (interfaz web) | `00:05:00` | Espera máxima para una llamada a la API; las importaciones pueden tardar con un modelo local |

Las variables de entorno usan doble guion bajo, por ejemplo `Ai__Provider=OpenAI`.

## Usar OpenAI o Azure OpenAI

El clasificador depende solo de `IChatClient`, así que cambiar de proveedor es pura configuración. Ollama es gratuito y corre localmente; OpenAI y Azure OpenAI son servicios pagos opcionales.

### OpenAI con Docker Compose

`docker-compose.openai.yml` sobrescribe la configuración de IA y elimina la dependencia de Ollama:

```bash
cp .env.example .env
```

Completá `OPENAI_API_KEY` (y opcionalmente `OPENAI_MODEL`) en `.env` y levantá solo la API y su base de datos:

```bash
docker compose -f docker-compose.yml -f docker-compose.openai.yml up --build api
```

### OpenAI corriendo localmente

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
dotnet user-secrets set "Ai:ApiKey" "<tu-api-key-de-openai>" --project src/ExpenseClassifier.Api
```

### Azure OpenAI

Azure OpenAI se consume a través de su endpoint `v1` compatible con OpenAI, así que no hace falta otro SDK:

| Setting | Valor |
| --- | --- |
| `Ai:Provider` | `AzureOpenAI` |
| `Ai:Endpoint` | `https://<tu-recurso>.openai.azure.com/` |
| `Ai:Model` | El nombre de tu deployment |
| `Ai:ApiKey` | Tu clave de Azure OpenAI |

## Uso de la API

> Los mensajes de la API (errores de validación, Problem Details) están en inglés.

### Importar un CSV

El archivo debe tener las columnas `Date`, `Description` y `Amount` (en cualquier orden, sin distinguir mayúsculas, con `,` o `;` como separador). Formatos de fecha soportados: `yyyy-MM-dd`, `dd/MM/yyyy`, `d/M/yyyy`.

```bash
curl -F "file=@samples/expenses-with-errors.csv" http://localhost:8080/api/expenses/import
```

Respuesta de ejemplo (resumida):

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

`classificationSource` puede ser `Ai`, `Fallback` (el modelo falló o respondió algo inválido) o `Manual`.

### Consultar gastos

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

### Resumen por categoría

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

### Corregir una categoría

```bash
curl -X PUT "http://localhost:8080/api/expenses/<id-del-gasto>/category" \
     -H "Content-Type: application/json" \
     -d '{ "category": "Health" }'
```

Una categoría desconocida devuelve `400` con la lista de categorías válidas; un gasto inexistente devuelve `404`. Ambos como Problem Details:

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

### Exportar a Excel

```bash
curl -o expenses.xlsx "http://localhost:8080/api/expenses/export?from=2026-09-01&to=2026-09-30"
```

El libro contiene:

- **Expenses**: una fila por gasto con fechas y montos tipados, encabezado fijo, autofiltro y una fila de totales con `SUM`.
- **Summary**: cantidad, total y participación por categoría, con una fila de totales.

## Ejecutar los tests

```bash
dotnet test ExpenseClassifier.slnx
```

| Suite | Qué cubre | Requisitos |
| --- | --- | --- |
| `ExpenseClassifier.UnitTests` | Reglas de dominio, casos de uso (mocks con NSubstitute), parser de CSV, exportador genérico de Excel, clasificador LLM con un `IChatClient` simulado (respuestas válidas, inválidas, parciales, timeouts y fallas), validación de opciones | ninguno |
| `ExpenseClassifier.Web.Tests` | Páginas y componentes de Blazor renderizados con bUnit contra una API simulada (resultado de la importación, corrección en la tabla, filtros, errores), y el cliente tipado de la API contra un handler HTTP falso | ninguno |
| `ExpenseClassifier.IntegrationTests` | Pipeline HTTP completo con `WebApplicationFactory`, MySQL 8.4 real con Testcontainers, migraciones, Problem Details, archivo Excel generado. La IA se reemplaza por un `IChatClient` falso y determinístico | Docker en ejecución |

Ejecutar solo los tests unitarios:

```bash
dotnet test tests/ExpenseClassifier.UnitTests
```

El pipeline de GitHub Actions (`.github/workflows/ci.yml`) restaura, compila (con advertencias tratadas como errores), ejecuta las tres suites con cobertura en cada push y pull request, y construye las imágenes de Docker de la API y de la interfaz web.

## Decisiones de diseño

### ¿Por qué Clean Architecture?

La parte interesante del proyecto, decidir *qué es* un gasto, no debería depender de si los datos vienen de un CSV, viven en MySQL o los clasifica Llama o GPT. Mantener esos detalles en los bordes da:

- **Testeabilidad**: los casos de uso se prueban con mocks de NSubstitute de sus puertos; no hace falta base de datos ni LLM.
- **Infraestructura reemplazable**: el clasificador, el parser y el exportador son interfaces en `Application`. Agregar un importador de `.xlsx` u otro LLM solo toca `Infrastructure`.
- **Reglas de negocio en un solo lugar**: `Expense` protege sus propias invariantes (monto positivo, sin fechas futuras, largo de la descripción) y reglas como *"una clasificación de la IA nunca pisa una corrección manual"*. Las filas que rompen reglas de dominio se informan por fila, igual que los errores de formato del CSV.

Se usan clases de casos de uso pequeñas y enfocadas (`ImportExpensesUseCase`, `GetExpensesUseCase`, …) en lugar de una librería mediadora, para que el flujo sea explícito y sin dependencias.

### ¿Por qué `IChatClient` (Microsoft.Extensions.AI)?

`IChatClient` es la abstracción estándar y neutral para modelos de chat en .NET. El clasificador solo conoce `IChatClient`; una pequeña fábrica decide qué implementación crear a partir de `AiOptions`:

- **Ollama** (`OllamaApiClient` de OllamaSharp): gratuito, privado y sin conexión; ideal para una demo que tiene que funcionar con `docker compose up`.
- **OpenAI** y **Azure OpenAI** (`OpenAIClient(...).AsIChatClient()`): mejor calidad cuando hace falta. Azure se usa a través de su endpoint `v1` compatible con OpenAI, así que el mismo SDK sirve para ambos.

Al ser una abstracción estándar, el pipeline también obtiene middleware sin esfuerzo (`.UseLogging()`), y los tests pueden simularlo con NSubstitute o reemplazarlo por un fake determinístico.

**Confiabilidad con LLMs:**

- Los gastos se envían en **lotes** (`Ai:BatchSize`) para no hacer un pedido por fila.
- Cada lote va con un **JSON Schema específico del lote** (`ChatResponseFormat.ForJsonSchema`, temperatura `0`): el array debe tener exactamente un ítem por gasto, el `id` está restringido a los del lote y `category` a las categorías configuradas. Ollama compila el esquema en una gramática, así que el modelo no puede entrar en bucles ni inventar valores. Esto se agregó después de probar con el `llama3.2` real: con el modo JSON simple, un lote de 20 a veces entraba en bucle (`{"id":20,"category":"Other"}` repetido hasta el límite de tokens) y se agotaba el tiempo; con el esquema, las mismas 30 filas se clasifican 30 de 30.
- Los tokens de salida tienen un **límite por lote** (`MaxOutputTokens`), así que una respuesta degenerada falla en segundos en lugar de esperar al timeout.
- La respuesta se **valida**: el objeto JSON se extrae aunque venga dentro de Markdown, se detectan categorías desconocidas e ids faltantes o sobrantes, y los nombres de categoría se normalizan sin distinguir mayúsculas.
- **Las fallas nunca rompen una importación**: JSON inválido, errores HTTP o timeouts hacen que los gastos afectados pasen a `Uncategorized` (`classificationSource = Fallback`) y se registran como errores estructurados. Solo se propaga la cancelación pedida por el cliente.

### Cómo funciona el generador de Excel genérico

El exportador es la pieza central reutilizable del proyecto. Convierte **cualquier** `IEnumerable<T>` en una hoja bien formateada, configurada de forma declarativa sobre el tipo de fila:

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

Puntos de diseño:

- **Las abstracciones viven en `Application`** (`IExcelExporter`, `IExcelWorkbookBuilder` y los atributos), sin depender de ClosedXML. Los DTOs se pueden decorar sin filtrar detalles de infraestructura; ClosedXML es un detalle de implementación.
- **Convención sobre configuración**: sin atributos, se exportan todas las propiedades públicas en orden de declaración, los encabezados se vuelven legibles (`TotalAmount` → `Total Amount`) y se aplican formatos razonables según el tipo (fechas, decimales). Incluso funciona con tipos anónimos.
- **Atributos para todo lo demás**: texto del encabezado, orden, formato numérico, ancho fijo (o ajuste automático con un tope) y un agregado opcional (`Sum`, `Average`, `Count`, `Min`, `Max`) que agrega una fila de totales con fórmulas reales de Excel.
- **La reflexión corre una sola vez por tipo**: `ExcelSheetLayout<T>` arma los metadatos de las columnas y **compila getters con expression trees** la primera vez que se usa un tipo, guardándolos en un campo estático genérico (`Lazy<T>`). Escribir filas cuesta entonces una llamada a un delegado por celda en lugar de reflexión.
- **Celdas tipadas**: un pequeño conversor transforma `DateOnly`, `DateTimeOffset`, enums, números y nulos en valores nativos de Excel, así que ordenar y usar fórmulas funciona en el archivo generado.
- **Builder fluido y diferido**: `AddSheet<T>` valida el tipo de inmediato (falla rápido) pero no escribe nada hasta `Build()`, que crea, llena y libera el `XLWorkbook` en un único lugar. Los nombres de hoja se ajustan a las reglas de Excel (31 caracteres, sin `[]:*?/\`) y se evitan duplicados.

### Presentación: controllers MVC y una interfaz en Blazor

- **La API REST usa controllers de ASP.NET Core MVC** (`ExpensesController`, `CategoriesController`) con `[ApiController]`: rutas por atributos, validación automática del modelo y metadata `ProducesResponseType` para OpenAPI. Cada acción recibe su caso de uso con `[FromServices]`, así que los controllers quedan finos y sin lógica propia. Como el resto de la solución sigue Clean Architecture, pasar de Minimal APIs a controllers solo tocó el proyecto `Api`, y los tests de integración pasaron sin cambios.
- **La interfaz es una Blazor Web App (Interactive Server)** en su propio proyecto. Nunca referencia los ensamblados del back-end: consume la API REST pública mediante un `HttpClient` tipado (`IExpenseApiClient`) con sus propios modelos, exactamente como lo haría un tercero. La interfaz se puede desplegar, escalar o reemplazar de forma independiente, y demuestra que el contrato de la API alcanza para construir sobre él.
- **Los errores le llegan al usuario**: el cliente convierte las respuestas `ProblemDetails` en mensajes legibles (incluyendo cada error de validación), y un pequeño `ApiComponentBase` centraliza el estado de carga, la cancelación y el manejo de errores de todas las páginas.
- **Los componentes se prueban con bUnit**, renderizando las páginas reales contra un cliente de la API simulado.

### Otras decisiones
- **Excepciones a Problem Details**: los casos de uso lanzan excepciones con significado (`RequestValidationException`, `NotFoundException`, `InvalidImportFileException`, `DomainException`); `ApplicationExceptionHandler` las traduce a `400/404/422`, y `UnhandledExceptionHandler` registra cualquier otra y devuelve un `500` genérico.
- **Patrón Options con validación** (`DataAnnotations` + un `IValidateOptions<AiOptions>` propio) para que una configuración de proveedor inválida frene la app al iniciar y no en el primer pedido.
- **`TimeProvider`** se inyecta para tener fechas testeables, y los IDs son `Guid.CreateVersion7` ordenados por tiempo, más eficientes para los índices.
- **EF Core**: configuraciones Fluent, datos iniciales para las categorías por defecto, tablas y columnas en `snake_case`, una collation explícita sin distinción de mayúsculas para los nombres de categoría, fechas UTC en `datetime(6)` y migraciones aplicadas al iniciar (configurable).
- **Proveedor de MySQL**: se usa el proveedor oficial `MySql.EntityFrameworkCore` porque ya soporta EF Core 10. Solo `DependencyInjection.ConfigureDbContext` y las migraciones dependen del proveedor, así que pasar a otra base relacional es un cambio acotado.
- **Central Package Management**, analizadores y `TreatWarningsAsErrors` mantienen la compilación estricta y las versiones consistentes.

## Estructura del proyecto

```text
.
├── .github/workflows/ci.yml
├── docs/images/                     # Capturas usadas en este README
├── samples/                         # Archivos CSV de ejemplo
├── scripts/mysql/                   # Creación de la base y el usuario locales
├── src/
│   ├── ExpenseClassifier.Domain/          # Entidades y reglas de negocio
│   ├── ExpenseClassifier.Application/     # Casos de uso, puertos, DTOs, atributos de Excel
│   ├── ExpenseClassifier.Infrastructure/  # EF Core, CSV, IA, Excel
│   │   ├── Ai/
│   │   ├── Excel/
│   │   ├── Import/
│   │   └── Persistence/ (DbContext, configuraciones, repositorios, migraciones)
│   ├── ExpenseClassifier.Api/             # Controllers MVC, manejo de errores, Dockerfile
│   └── ExpenseClassifier.Web/             # Interfaz Blazor, cliente tipado de la API, Dockerfile
│       ├── Api/ (IExpenseApiClient, modelos del cliente, manejo de ProblemDetails)
│       ├── Components/ (layout, páginas, componentes reutilizables)
│       └── wwwroot/ (estilos, scripts)
├── tests/
│   ├── ExpenseClassifier.UnitTests/
│   ├── ExpenseClassifier.Web.Tests/
│   └── ExpenseClassifier.IntegrationTests/
├── docker-compose.yml
├── docker-compose.openai.yml
├── ExpenseClassifier.slnx
├── ExpenseClassifier.slnLaunch        # Perfil de Visual Studio que inicia API + Web
├── Directory.Build.props
└── Directory.Packages.props
```

## Próximos pasos

- Autenticación y gastos por usuario.
- Procesamiento en segundo plano (cola + endpoint de estado) para archivos muy grandes.
- Caché de pares comercio → categoría conocidos para reducir llamadas al LLM.
- Aprender de las correcciones manuales (ejemplos few-shot en el prompt).
- Clasificación de lotes en paralelo para proveedores remotos.
- Trazas y métricas con OpenTelemetry.
