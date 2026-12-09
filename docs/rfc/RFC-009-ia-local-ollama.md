# RFC-009: asistente con IA local (Ollama) y revisión final del backend (Fase 3)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-009 |
| Solicitante | Luis Alejandro Bravo Bello (B) |
| Fecha | 2026-12-07 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 3 |
| Rama y pull request | feature/backend hacia develop — [PR #23](https://github.com/NEW-Jeiferson/EnvDoctor/pull/23) |

## 2. Descripción del cambio

- **Proveedor de IA local:** se reemplaza Gemini por **Ollama** (modelo `qwen3:4b`) a través de la misma interfaz `IAiClient`. El nuevo `OllamaClient` (`feature-backend/src/Ai/OllamaClient.cs`):
  - llama a `POST {Ai:BaseUrl}/api/chat` sin streaming y con `think: false`;
  - envía las instrucciones como mensaje `system` y la pregunta con los hallazgos como mensaje `user`;
  - pide salida estructurada con el mismo esquema `{answer, citations}` (campo `format`), con `num_predict` igual a `Ai:MaxTokens` y `temperature` 0.2;
  - se registra en `Program.cs` como HttpClient tipado (`AddHttpClient`), con tiempo de conexión de 5 s para fallar rápido si Ollama está apagado.
- **Respuesta y errores:**
  - Lee `message.content` y `done_reason`. Si la respuesta no es JSON válido, se devuelve el texto sin citas (`AiAnswer.Parse`).
  - Dan **502**, sin reintentos:
    - Ollama apagado o inalcanzable;
    - modelo sin descargar (Ollama responde 404) u otro error HTTP;
    - respuesta cortada (`done_reason: "length"`), vacía o que no es JSON;
    - tiempo agotado (`Ai:TimeoutSeconds`, 300 s).
  - Da **503** si el proveedor no es `ollama` o `Ai:BaseUrl` está vacía o no es una URL válida.
  - El 429 queda definido en el contrato, pero Ollama no lo produce.
- **Se quita Gemini:**
  - se borran el cliente de Gemini (`AiClient.cs`) y sus pruebas, y el paquete `Google.GenAI`;
  - se quitan `AI_API_KEY` y `Ai:ApiKey`; ya no hay ninguna clave de IA;
  - el esquema y la lectura de la respuesta pasan a `AiAnswer.cs`, que ahora también tolera un JSON que no es un objeto.
- **`AiOptions`:** `Provider` = `ollama`, `BaseUrl` = `http://localhost:11434`, `Model` = `qwen3:4b`, `MaxTokens` = 4000 y `TimeoutSeconds` = 300. En el Compose (RFC-008) se sobrescriben con `Ai__Provider`, `Ai__BaseUrl=http://ollama:11434` y `Ai__Model`.
- **Consentimiento:**
  - El proveedor pasa a ser `ollama`.
  - Los consentimientos de `gemini` de la Fase 2 se conservan en la tabla `consents`, pero dejan de valer porque se comparan por proveedor. El asistente responde 403 hasta que se vuelva a dar.
  - No hay migración de base de datos.
- **Revisión de secretos y registros:**
  - Los logs del cliente solo incluyen el tipo de error y el código HTTP; nunca la pregunta, los hallazgos ni la respuesta.
  - No quedan claves en appsettings, launchSettings ni user-secrets: el proyecto no tiene `UserSecretsId`.
- **Mensajes de la API:** el 503 ya no menciona `AI_API_KEY` y el 502 explica que la IA local puede estar apagada, sin el modelo o tardando.
- **Pruebas:**
  - Nuevo `OllamaClientTests`, con un `HttpMessageHandler` falso.
  - En `AssistantApiTests`, una prueba nueva comprueba que un consentimiento de `gemini` no vale con `ollama`.
- **Documentación:**
  - `feature-backend/docs/02-arquitectura.md`, `04-api.md` y `08-seguridad-privacidad.md`;
  - la parte de B de `docs/09-plan-pruebas.md`.

## 3. Justificación

El profesor pide que el proyecto funcione totalmente en local. Con Ollama:

- los hallazgos no salen del equipo;
- no hace falta clave;
- desaparecen el límite de uso y las condiciones de privacidad del nivel gratuito de Gemini (revisores humanos).

La guía de la Fase 3 asigna a B el cambio del cliente de IA, la revisión de secretos y registros, la integración con el Compose de A y la documentación.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Cliente Ollama | feature-backend/src/Ai/OllamaClient.cs | Crear |
| Esquema y lectura de la respuesta | feature-backend/src/Ai/AiAnswer.cs | Crear (sale de AiClient.cs) |
| Cliente Gemini | feature-backend/src/Ai/AiClient.cs | Eliminar |
| Opciones de IA | feature-backend/src/Ai/AiOptions.cs | Modificar |
| Interfaz de IA | feature-backend/src/Ai/IAiClient.cs | Modificar (solo comentarios) |
| Mensajes del asistente | feature-backend/src/Controllers/AssistantController.cs | Modificar |
| Registro de servicios | feature-backend/src/Program.cs | Modificar |
| Dependencias | feature-backend/src/EnvDoctor.Api.csproj | Modificar (quitar Google.GenAI) |
| Configuración | feature-backend/src/appsettings.json | Modificar |
| Pruebas | feature-backend/tests/EnvDoctor.Api.Tests (OllamaClientTests.cs nuevo, AiClientTests.cs eliminado, AssistantApiTests.cs y Support/FakeAiClient.cs) | Crear, modificar y eliminar |
| Documentación | feature-backend/docs/02-arquitectura.md, 04-api.md y 08-seguridad-privacidad.md | Modificar |
| Plan de pruebas | docs/09-plan-pruebas.md (parte de B) | Modificar |
| Evidencias de pruebas | docs/evidencias/rfc009/ (registros, resultados JSON, script, captura de CI e índice) | Crear |
| Este RFC | docs/rfc/RFC-009-ia-local-ollama.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Cliente de IA de la API. No cambian el contrato del informe (0.1), los endpoints ni los códigos que usa la web (403, 502 y 503) |
| Cronograma | RFC-008 integrado desde develop (`1a29809`). Compilación y 137 pruebas correctas; integración HTTP con el Compose y consulta sin internet verificadas el 2026-12-07 (B-09, doc 09) |
| Otros integrantes | **A** aporta el Compose con los servicios `ollama` y `ollama-pull` y las variables `Ai__*` (RFC-008), y quita `AI_API_KEY` del Compose y de sus documentos. **C** actualiza el aviso de consentimiento (análisis local) y los mensajes de 502 y 503 (RFC-010). Ambos deben saber que el consentimiento de la Fase 2 deja de valer y la web lo vuelve a pedir |
| Seguridad | Mejora: ningún dato sale del equipo y ya no hay clave de IA que proteger. Se mantienen el enmascarado, las exclusiones y el consentimiento. Los logs siguen sin incluir contenido |
| Costos | Ninguno. A cambio, el modelo usa CPU y memoria del equipo (unos 2,5 GB de disco para `qwen3:4b`) y responde más lento |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El modelo no devuelve JSON válido | Media | Medio | `format` con el esquema y `AiAnswer.Parse` con respaldo: se muestra el texto sin citas |
| Respuestas lentas en CPU | Alta | Medio | Tiempo de espera de 300 s y `think: false`; C muestra un estado de espera. Plan alterno de la guía: un modelo más chico con `Ai__Model` |
| Consentimientos viejos de gemini | Alta | Bajo | Se vuelve a pedir el consentimiento; documentado en 04 y 08 |
| Ollama apagado o sin el modelo | Media | Medio | 502 inmediato con mensaje claro; en el Compose, `ollama-pull` descarga el modelo antes |
| `Ai:BaseUrl` apunta a un servidor fuera del equipo | Baja | Medio | Por defecto `localhost` u `ollama`; documentado en 08; el enmascarado y el consentimiento siguen activos |

## 7. Plan de implementación

1. Crear `OllamaClient` y sus pruebas con un manejador HTTP falso.
2. Ajustar `AiOptions`, `Program.cs` y `appsettings.json`; quitar Gemini.
3. Probar con Ollama real en local (sin Docker) y, cuando el RFC-008 esté en develop, con `docker compose up --build`.
4. Revisar logs y secretos.
5. Actualizar los documentos y abrir el pull request `RFC-009: ...` hacia develop.

## 8. Plan de pruebas y criterios de aceptación

- Pruebas de `OllamaClient`:
  - petición correcta (`/api/chat`, `stream` y `think` en false, mensajes, `format` y `options`);
  - respuesta válida;
  - JSON inválido: se devuelve el texto sin citas;
  - `done_reason: "length"`, respuesta vacía y cuerpo que no es JSON: 502;
  - errores HTTP (404 por modelo ausente, 500 y 400) sin reintentos: 502;
  - conexión rechazada y tiempo agotado: 502;
  - la cancelación del cliente se propaga;
  - `IsConfigured` y los valores por defecto.
- `AssistantApiTests` siguen en verde, más la prueba del consentimiento de gemini que no vale con ollama.
- `dotnet build` sin errores ni advertencias y `dotnet test` en verde (CI build-dotnet).
- Con Ollama local (sin Docker): una pregunta sobre un informe real del CLI devuelve una respuesta con citas válidas, y con Ollama apagado la API responde 502 rápido.
- Con el Compose de A y sin internet (modelo ya descargado): informe, consentimiento y pregunta funcionan por HTTP. Verificado con los servicios aislados en una red interna: 200 en 53,165 s, 3 citas válidas y 0 descartadas; 403 antes del consentimiento y tras revocar; 502 en 0,061 s con Ollama detenido. No se probó el arranque completo sin internet ni la interacción visual del navegador.
- Ningún log contiene la pregunta, los hallazgos ni la respuesta.
- Evidencias en `docs/09-plan-pruebas.md`.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert) o volver a la etiqueta v0.2.0 y restaurar `AI_API_KEY`. No hay migración de base de datos; los consentimientos de gemini siguen en la tabla y vuelven a valer si se regresa a Gemini.

## 10. Aprobaciones

Jeiferson aceptó el cambio mediante la revisión «Aprobado» del PR #23 el 2026-12-08. El PR se integró a develop ese mismo día; este cierre registra esa aprobación y la implementación, siguiendo el formato del RFC-006.

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson (NEW-Jeiferson) | A | Aprobado | 2026-12-08 | Revisión «Aprobado» del [PR #23](https://github.com/NEW-Jeiferson/EnvDoctor/pull/23#pullrequestreview-6244061452) sobre el commit 59c4e12 |
| Luis Alejandro Bravo Bello | B | Solicitante | 2026-12-07 | Implementación y evidencias del RFC-009 |
| | C | | | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-08 |
| Resultado | Aceptado por Jeiferson e integrado a develop mediante el [PR #23](https://github.com/NEW-Jeiferson/EnvDoctor/pull/23), commit de integración 99a7b2c. CI build-dotnet, build-frontend, validar-rfc y GitGuardian en verde. 137 pruebas correctas (108 API y 29 CLI). Integración con el Compose del RFC-008: informe 201; asistente 403 sin consentimiento, 200 en 53,165 s con 3 citas válidas y 0 descartadas en una red Docker sin salida a internet, 403 al revocar y 502 en 0,061 s con Ollama detenido. Evidencias en docs/09-plan-pruebas.md y docs/evidencias/rfc009/. |
| Versión o etiqueta | Previsto para v1.0.0 (BL-3); publicación y cierre de la fase pendientes de A |
