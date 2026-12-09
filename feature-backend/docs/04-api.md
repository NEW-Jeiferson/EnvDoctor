# Documentación de la API

**Responsable:** B  
**Versión:** 0.3  
**Fecha:** 2026-12-07

## URL base y autenticación

| Entorno | URL base | Cómo se inicia |
|---|---|---|
| Desarrollo | `http://localhost:5080` | `dotnet run --project feature-backend/src`, con `POSTGRES_PASSWORD` definida y Ollama en `http://localhost:11434` con el modelo descargado (`ollama pull qwen3:4b`) |
| Docker Compose | `http://127.0.0.1:5080` (servicio `api`, solo en 127.0.0.1) | `docker compose -f feature-infraestructura/docker/docker-compose.yml up --build -d` con `POSTGRES_PASSWORD` definida en la terminal. El Compose (RFC-008) incluye Ollama y le pasa a la API `Ai__Provider=ollama`, `Ai__BaseUrl=http://ollama:11434` y `Ai__Model=qwen3:4b` |

- **Autenticación:** no hay. La API debe publicarse solo en 127.0.0.1.
- **CORS:** los orígenes de `Cors:AllowedOrigins` (por defecto `http://127.0.0.1:8080` y `http://localhost:8080`), con los métodos GET, POST, PUT y DELETE y la cabecera `Content-Type`.
- **Formato:** JSON en camelCase. Los errores usan ProblemDetails (RFC 9457): `type`, `title`, `status`, `detail` y, en los errores de validación, `errors` por campo.
- **Límites:** el cuerpo de cualquier petición es de 1 MB como máximo (413 si se supera).
- **Configuración del asistente (RFC-009):** la IA es local, con Ollama; no hace falta clave y ningún dato sale del equipo. Sección `Ai` de appsettings, que se puede sobrescribir con variables de entorno (`Ai__Provider`, `Ai__BaseUrl`, `Ai__Model`, etc.):

  | Clave | Por defecto | Uso |
  |---|---|---|
  | `Ai:Provider` | `ollama` | Único proveedor soportado. Con otro valor el asistente responde 503 |
  | `Ai:BaseUrl` | `http://localhost:11434` | URL de Ollama (`http://ollama:11434` dentro del Compose). Vacía o inválida: 503 |
  | `Ai:Model` | `qwen3:4b` | Modelo de Ollama; debe estar descargado |
  | `Ai:MaxTokens` | 4000 | Máximo de tokens de la respuesta (`num_predict`) |
  | `Ai:TimeoutSeconds` | 300 | Tiempo máximo de espera de la respuesta (en CPU el modelo tarda) |

  Desde la Fase 3 ya no se usan `AI_API_KEY` ni el SDK de Gemini.
- **Consentimiento y cambio de proveedor:** el consentimiento se guarda por proveedor. Los consentimientos dados para `gemini` en la Fase 2 se conservan en la tabla `consents` pero ya no valen: con `ollama` el asistente responde 403 hasta que el usuario vuelva a dar su consentimiento (`GET /consent` muestra `provider: "gemini"` y `currentProvider: "ollama"`).

## Endpoints

| Método | Ruta | Entrada | Salida | Errores |
|---|---|---|---|---|
| POST | `/api/scans` | Informe del [contrato 0.1](../../docs/03-contrato-informe.md) | 201 `ScanCreated` y cabecera Location | 400, 413, 415 |
| GET | `/api/scans` | Consulta: `project` (opcional), `page` ≥ 1 (1 por defecto), `pageSize` de 1 a 100 (20 por defecto) | 200 `{ items: ScanSummary[], page, pageSize, total }`, del más reciente al más antiguo | 400 |
| GET | `/api/scans/{id}` | — | 200 informe del contrato 0.1 más `id` y `receivedAt`; hallazgos ordenados por gravedad | 404 |
| GET | `/api/projects` | — | 200 `Project[]` | — |
| GET | `/api/projects/{id}/consent` | — | 200 `Consent` | 404 |
| PUT | `/api/projects/{id}/consent` | Sin cuerpo | 200 `Consent` (otorgado para el proveedor configurado) | 404 |
| DELETE | `/api/projects/{id}/consent` | — | 200 `Consent` (revocado) | 404 |
| POST | `/api/scans/{id}/assistant` | `{ "question": "..." }` de 3 a 1000 caracteres | 200 `AssistantAnswer` | 400, 403, 404, 429, 502, 503 |
| GET | `/health` | — | 200 `Healthy` o 503 `Unhealthy` (según la base de datos) | — |

### Validación de `POST /api/scans` (400)

- `schemaVersion` debe ser `"0.1"`.
- Obligatorios y no vacíos: `schemaVersion`, `projectName`, `generatedAt`, `files`, `findings`, `files[].path`, `files[].type`, `findings[].id`, `findings[].severity`, `findings[].category` y `findings[].message`.
- `findings[].severity`: `info`, `warning` o `error`.
- `files[].type`: `dotnet-project`, `dotnet-solution`, `dotnet-sdk`, `node`, `node-lock`, `python`, `dockerfile` o `compose`.
- `projectName`: solo el nombre de la carpeta (sin `/`, `\`, `:` ni `..`), máximo 200 caracteres.
- `files[].path` y `findings[].file`: rutas relativas con `/`, sin raíz, unidad, `\`, `:` ni segmentos `.` o `..`; máximo 500 caracteres.
- Máximos: `findings[].id` 64, `category` 100, `message` 2000 y `recommendation` 2000 caracteres; 5000 archivos y 2000 hallazgos por informe.
- Antes de guardar, los secretos de `category`, `message` y `recommendation` se reemplazan por `[OCULTO]` (ver [08-seguridad-privacidad.md](08-seguridad-privacidad.md)).

### Errores del asistente

| Código | Cuándo |
|---|---|
| 400 | Falta la pregunta, tiene menos de 3 caracteres o más de 1000 |
| 403 | El proyecto no tiene consentimiento vigente para el proveedor configurado. No se llama a la IA |
| 404 | El escaneo no existe |
| 429 | Reservado: el proveedor rechazó la consulta por límite de uso. Ollama no tiene cuota, así que en la Fase 3 no se espera; el código se mantiene para no cambiar el contrato con la web |
| 502 | La IA local no respondió: Ollama apagado o inalcanzable (conexión rechazada, falla en unos 5 s), el modelo no está descargado (Ollama responde 404), Ollama respondió con otro error, la respuesta quedó cortada (`done_reason: "length"`), llegó vacía o no se completó dentro de `Ai:TimeoutSeconds`. No hay reintentos automáticos |
| 503 | El asistente no está configurado: `Ai:Provider` no es `ollama` o `Ai:BaseUrl` está vacía o no es una URL válida |

### Tipos

| Tipo | Campos |
|---|---|
| `ScanCreated` | `id`, `projectName`, `receivedAt`, `findingCount` |
| `ScanSummary` | `id`, `projectName`, `schemaVersion`, `generatedAt`, `receivedAt`, `fileCount`, `errorCount`, `warningCount`, `infoCount` |
| `Project` | `id`, `name`, `createdAt`, `lastScanAt`, `scanCount` |
| `Consent` | `projectId`, `granted`, `provider` (para el que se otorgó, o null), `currentProvider`, `grantedAt`, `revokedAt` |
| `AssistantAnswer` | `answer`, `citations: [{ findingId, file }]`, `discardedCitations` (citas propuestas por la IA que no existían en el escaneo o estaban repetidas) |

`granted` solo es verdadero si el consentimiento está vigente **y** se dio para el proveedor configurado ahora (`currentProvider`). Si se cambia de proveedor, hay que volver a consentir.

## Ejemplos

### Guardar un informe

```http
POST /api/scans
Content-Type: application/json

{
  "schemaVersion": "0.1",
  "projectName": "mi-proyecto",
  "generatedAt": "2026-11-27T22:00:00+00:00",
  "files": [{ "path": "src/App.csproj", "type": "dotnet-project" }],
  "findings": [
    {
      "id": "SCAN001",
      "severity": "warning",
      "category": "escaneo",
      "message": "No se encontraron archivos de configuración compatibles.",
      "file": null,
      "recommendation": "Verifica que elegiste la carpeta raíz del proyecto."
    }
  ]
}
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5080/api/scans/30b0c3cb-8379-4dc6-86fa-f30b520fc7bf

{ "id": "30b0c3cb-8379-4dc6-86fa-f30b520fc7bf", "projectName": "mi-proyecto", "receivedAt": "2026-12-02T17:22:25.86+00:00", "findingCount": 1 }
```

### Error de validación

```http
HTTP/1.1 400 Bad Request

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Findings[0].Severity": ["severity debe ser info, warning o error."] }
}
```

### Historial

```http
GET /api/scans?project=mi-proyecto&page=1&pageSize=20
```

```json
{
  "items": [
    {
      "id": "30b0c3cb-8379-4dc6-86fa-f30b520fc7bf",
      "projectName": "mi-proyecto",
      "schemaVersion": "0.1",
      "generatedAt": "2026-11-27T22:00:00+00:00",
      "receivedAt": "2026-12-02T17:22:25.86+00:00",
      "fileCount": 1,
      "errorCount": 0,
      "warningCount": 1,
      "infoCount": 0
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

### Consentimiento

```http
PUT /api/projects/0bfe1944-4b63-45a5-bed8-2986c49b72b2/consent
```

```json
{
  "projectId": "0bfe1944-4b63-45a5-bed8-2986c49b72b2",
  "granted": true,
  "provider": "ollama",
  "currentProvider": "ollama",
  "grantedAt": "2026-12-02T19:30:00+00:00",
  "revokedAt": null
}
```

### Pregunta al asistente

```http
POST /api/scans/30b0c3cb-8379-4dc6-86fa-f30b520fc7bf/assistant
Content-Type: application/json

{ "question": "¿Por qué no compila el proyecto?" }
```

```json
{
  "answer": "El proyecto pide un SDK de .NET que no está instalado (DOTNET001)...",
  "citations": [{ "findingId": "DOTNET001", "file": "global.json" }],
  "discardedCitations": 0
}
```

Sin consentimiento:

```http
HTTP/1.1 403 Forbidden

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Falta el consentimiento",
  "status": 403,
  "detail": "El proyecto no ha dado consentimiento para enviar sus hallazgos al proveedor de IA configurado. Usa PUT /api/projects/{id}/consent."
}
```

Hay más ejemplos listos para ejecutar en `feature-backend/src/EnvDoctor.Api.http`.
