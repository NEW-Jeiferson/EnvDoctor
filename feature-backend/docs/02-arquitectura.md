# Arquitectura

**Responsable:** B (con A y C)  
**Versión:** 0.2  
**Fecha:** 2026-12-02

## Vista general

```mermaid
flowchart LR
    CLI["CLI envdoctor<br/>(A, .NET 10)"]
    WEB["Web<br/>(C, 127.0.0.1:8080)"]
    API["API EnvDoctor.Api<br/>(B, ASP.NET Core .NET 10)"]
    DB[("PostgreSQL 18")]
    IA["Proveedor de IA<br/>(Gemini, nivel gratuito, Fase 2)"]

    CLI -- "POST /api/scans<br/>informe JSON 0.1" --> API
    WEB -- "historial, informe,<br/>consentimiento y chat (CORS)" --> API
    API -- "EF Core + Npgsql" --> DB
    API -- "solo hallazgos enmascarados,<br/>con consentimiento" --> IA
```

## Componentes

| Componente | Responsable | Responsabilidad |
|---|---|---|
| CLI (`feature-infraestructura/src/EnvDoctor.Cli`) | A | Recorre la carpeta elegida sin salir de ella, detecta archivos de configuración y genera el informe según el [contrato 0.1](../../docs/03-contrato-informe.md) |
| API (`feature-backend/src`) | B | Valida y guarda informes, expone el historial y el detalle; en la Fase 2 conversa con la IA |
| Web (`feature-frontend`) | C | Muestra el historial, el informe y sus hallazgos; en la Fase 2, el chat con consentimiento |
| PostgreSQL 18 (Compose `db`) | A | Persistencia de proyectos, escaneos, archivos y hallazgos |
| Proveedor de IA | B (Fase 2) | Explica hallazgos y sugiere soluciones a partir de datos enmascarados |

Capas de la API:

| Carpeta | Contenido |
|---|---|
| `Controllers` | `ScansController`, `ProjectsController` (con el consentimiento) y `AssistantController` |
| `Contracts` | DTOs del contrato 0.1, del consentimiento y del asistente |
| `Validation` | Reglas de ruta relativa segura y nombre de proyecto |
| `Services` | `ScanService`, `ProjectService`, `ConsentService` y `AssistantService` |
| `Data` | `AppDbContext`, entidades, cadena de conexión y migraciones |
| `Security` | `SecretMasker` (enmascarado) y `SensitiveFiles` (exclusiones), RFC-006 |
| `Ai` | `IAiClient`, `AiClient` (SDK oficial de Google, `Google.GenAI`, para Gemini) y `AiOptions`, RFC-006 |
| `Health` | Comprobación de la base de datos para `/health` |

## Flujo de datos

1. El usuario ejecuta el CLI sobre la carpeta de su proyecto; el CLI genera el informe JSON (contrato 0.1) en su equipo.
2. El CLI (o el usuario) envía el informe a `POST /api/scans`.
3. La API rechaza con 400 (ProblemDetails) lo que no cumpla el contrato: versión distinta de "0.1", gravedad o tipo de archivo no permitidos, campos vacíos, rutas absolutas o con `..`, textos demasiado largos o cuerpo mayor de 1 MB.
4. La API enmascara los secretos de los hallazgos, busca o crea el proyecto por nombre, guarda el escaneo con sus archivos y hallazgos, actualiza `LastScanAt` y responde 201 con el id y la cabecera Location.
5. La web consulta `GET /api/scans` (historial, filtrable por proyecto) y `GET /api/scans/{id}` (informe completo, hallazgos ordenados por gravedad).
6. Para usar el asistente, la web muestra el diálogo de consentimiento y llama a `PUT /api/projects/{id}/consent`.
7. La web envía la pregunta a `POST /api/scans/{id}/assistant`. La API comprueba el consentimiento (403 si falta) y la clave (503 si falta), arma el prompt solo con hallazgos enmascarados (sin el detalle de archivos sensibles), llama al proveedor con salida JSON estructurada y devuelve la respuesta con solo las citas que existen en el escaneo.

Detalle de seguridad en [08-seguridad-privacidad.md](08-seguridad-privacidad.md) y de los endpoints en [04-api.md](04-api.md).

## Modelo de datos

```mermaid
erDiagram
    projects ||--o{ scans : "tiene"
    scans ||--o{ scanned_files : "detectó"
    scans ||--o{ findings : "produjo"
    projects ||--o| consents : "autoriza la IA"

    projects {
        uuid Id PK
        varchar Name "único, máx. 200"
        timestamptz CreatedAt
        timestamptz LastScanAt "nulo"
    }
    scans {
        uuid Id PK
        uuid ProjectId FK
        varchar SchemaVersion
        timestamptz GeneratedAt "del CLI"
        timestamptz ReceivedAt "de la API"
    }
    scanned_files {
        uuid Id PK
        uuid ScanRecordId FK
        varchar Path "relativa, máx. 500"
        varchar Type
    }
    findings {
        uuid Id PK
        uuid ScanRecordId FK
        varchar RuleId "findings[].id"
        varchar Severity "info, warning, error"
        varchar Category
        varchar Message
        varchar File "nulo"
        varchar Recommendation "nulo"
    }
    consents {
        uuid Id PK
        uuid ProjectId FK "único"
        boolean Granted
        varchar Provider
        timestamptz GrantedAt "nulo"
        timestamptz RevokedAt "nulo"
        timestamptz UpdatedAt
    }
```

- Borrado en cascada: proyecto → escaneos → archivos y hallazgos; proyecto → consentimiento.
- Índices: `projects(Name)` único, `scans(ReceivedAt)`, `scans(ProjectId, ReceivedAt)`, `findings(ScanRecordId, Severity)`, `scanned_files(ScanRecordId)`, `consents(ProjectId)` único.
- Migraciones (`feature-backend/src/Data/Migrations`): `InicialRfc003` y `Rfc006ConsentimientoIa`.

## Endpoints

| Método | Ruta | Respuesta | Errores |
|---|---|---|---|
| POST | `/api/scans` | 201 `{ id, projectName, receivedAt, findingCount }` y Location | 400, 413, 415 |
| GET | `/api/scans?project=&page=1&pageSize=20` | 200 `{ items, page, pageSize, total }` | 400 |
| GET | `/api/scans/{id}` | 200 informe del contrato 0.1 con `id` y `receivedAt` | 404 |
| GET | `/api/projects` | 200 `[{ id, name, createdAt, lastScanAt, scanCount }]` | — |
| GET, PUT, DELETE | `/api/projects/{id}/consent` | 200 `{ projectId, granted, provider, currentProvider, grantedAt, revokedAt }` | 404 |
| POST | `/api/scans/{id}/assistant` | 200 `{ answer, citations, discardedCitations }` | 400, 403, 404, 429, 502, 503 |
| GET | `/health` | 200 `Healthy` / 503 `Unhealthy` | — |

Configuración:

| Clave | Valor por defecto | Uso |
|---|---|---|
| `ConnectionStrings:Default` | `Host=localhost;Port=5432;Database=envdoctor;Username=envdoctor` | Sin contraseña |
| Variable `POSTGRES_PASSWORD` | — | Contraseña de la base de datos (solo por entorno) |
| `Cors:AllowedOrigins` | `http://127.0.0.1:8080`, `http://localhost:8080` | Orígenes de la web |
| `Database:MigrateOnStartup` | `false` (`true` en Development) | Aplicar migraciones al iniciar |
| `Ai:Provider`, `Ai:Model`, `Ai:BaseUrl`, `Ai:MaxTokens`, `Ai:TimeoutSeconds` | `gemini`, `gemini-3.5-flash-lite`, vacía, 4000, 120 | Proveedor y modelo del asistente (nivel gratuito de Gemini) |
| Variable `AI_API_KEY` | — | Clave del proveedor (solo por entorno o user-secrets); sin ella el asistente responde 503 |

URL de desarrollo: `http://localhost:5080` (`dotnet run --project feature-backend/src`).

## Decisiones

- [RFC-003: API, modelo de datos y endpoints](../../docs/rfc/RFC-003-api-y-datos.md)
- [RFC-006: IA, enmascarado de secretos y consentimiento](../../docs/rfc/RFC-006-ia-secretos-consentimiento.md)
- [Contrato del informe 0.1](../../docs/03-contrato-informe.md)
- ADR pendientes (plantilla en [docs/11-adr-plantilla.md](../../docs/11-adr-plantilla.md)): PostgreSQL con EF Core y Npgsql; archivos del escaneo en tabla propia (`scanned_files`) en lugar de jsonb; sin autenticación en la Fase 1.
