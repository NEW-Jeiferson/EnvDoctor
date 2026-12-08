# Plan de pruebas

**Responsable:** Cada quien su parte  
**Versión:** _  
**Fecha:** _

## Alcance

<!-- Qué se prueba -->

### Backend (B, RFC-009)

- **API** (`feature-backend/src`):
  - recepción y validación del informe (contrato 0.1);
  - enmascarado de secretos y exclusión de archivos sensibles;
  - consentimiento por proyecto y proveedor;
  - asistente con IA local (Ollama, `qwen3:4b`) y sus errores (403, 502 y 503).
- **Pruebas automáticas:** `feature-backend/tests/EnvDoctor.Api.Tests`, con xUnit, EF InMemory, WebApplicationFactory, un cliente de IA falso y un manejador HTTP falso para Ollama. No necesitan PostgreSQL ni Ollama, y corren en el CI (`build-dotnet`).
- **Pruebas manuales:**
  - con PostgreSQL 18 y Ollama reales, primero sin Docker;
  - después con el Compose de A (RFC-008) y sin internet.

## Casos

<!-- 
| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Responsable |
|---|---|---|---|---|---|
|   |   |   |   |   |   |
 -->

### Backend (B)

| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Responsable |
|---|---|---|---|---|---|
| B-01 | Pruebas automáticas de la API | `dotnet test EnvDoctor.sln` | Todas en verde | 137 correctas: 108 de la API y 29 del CLI (2026-12-07) | B |
| B-02 | Petición a Ollama | `OllamaClientTests` | `POST /api/chat` con `stream` y `think` en false, mensajes system y user, `format` con el esquema y `options` | Correcto | B |
| B-03 | Errores de Ollama | `OllamaClientTests`: `done_reason: "length"`, respuesta vacía, cuerpo que no es JSON, 404 (modelo ausente), 500, conexión rechazada, tiempo agotado | `AiUnavailableException` (502), sin reintentos; la cancelación del cliente se propaga | Correcto | B |
| B-04 | JSON inválido del modelo | `OllamaClientTests` y `AssistantApiTests` | Se devuelve el texto sin citas | Correcto | B |
| B-05 | Consentimiento de la Fase 2 | `AssistantApiTests`: consentimiento dado con `gemini` y proveedor actual `ollama` | 403 sin llamar a la IA; `provider: gemini` y `currentProvider: ollama` | Correcto | B |
| B-06 | Asistente con Ollama real, sin Docker | PostgreSQL 18 en Docker, API con `Ai:BaseUrl=http://localhost:11434`, informe real del CLI (RutaCompartida); pregunta sin consentimiento, con consentimiento y tras revocar | 403, después 200 con citas válidas y después 403 | 403, 200 en 108,5 s con 3 citas DEP007 válidas (0 descartadas) y 403 (2026-12-07) | B |
| B-07 | Ollama apagado | API con `Ai:BaseUrl` sin servicio; pregunta con consentimiento | 502 en pocos segundos | 502 en 2,3 s (conexión rechazada) | B |
| B-08 | Registros sin contenido | Revisar la salida de la API en B-06 y B-07 | Sin la pregunta, los hallazgos, la respuesta ni la contraseña | Correcto: solo aparecen la URL, el código HTTP y el tipo de error | B |
| B-09 | De punta a punta con Docker | `docker compose up --build` con el Compose del RFC-008; después, con los servicios en una red interna sin salida a internet: informe, consentimiento y pregunta | 200 con citas válidas | Correcto (2026-12-07): informe 201; sin consentimiento 403; con consentimiento 200 en 53,165 s, 3 citas válidas y 0 descartadas; tras revocar 403; con Ollama apagado 502 en 0,061 s | B |

## Evidencias

<!-- Capturas o enlaces a ejecuciones -->

### Backend (B)

**B-06, B-07 y B-08: prueba real sin Docker** (2026-12-07, de 16:28 a 16:30, UTC-4)

- **Entorno:** Windows 11, Ollama 0.40.5 con `qwen3:4b` en CPU, PostgreSQL 18 (`postgres:18-alpine`) y la API en Release con las migraciones aplicadas al iniciar.
- **Informe:** el CLI analizó RutaCompartida, un proyecto real sin datos privados: 6 archivos y 3 hallazgos DEP007 (versiones flotantes de NuGet).
- **Pregunta:** "¿Qué problemas tiene este proyecto y cómo los resuelvo?"

| Paso | Resultado |
|---|---|
| `POST /api/scans` | 201, 3 hallazgos |
| Asistente sin consentimiento | 403 |
| `PUT /consent` | 200, `provider: ollama` |
| Asistente con consentimiento | 200 en 108,5 s |
| `DELETE /consent` | 200 |
| Asistente tras revocar | 403 |
| Asistente con `Ai:BaseUrl` sin Ollama | 502 en 2,3 s |

Respuesta de Ollama (resumida):

```json
{
  "answer": "El proyecto tiene 3 problemas de dependencias que generan versiones flotantes en los paquetes NuGet... Para resolverlos, usa una versión exacta de cada paquete en los archivos de proyecto...",
  "citations": [
    { "findingId": "DEP007", "file": "RutaCompartida.Maui/RutaCompartida.Maui.csproj" },
    { "findingId": "DEP007", "file": "RutaCompartida.Api/RutaCompartida.Api.csproj" },
    { "findingId": "DEP007", "file": "RutaCompartida.Tests/RutaCompartida.Tests.csproj" }
  ],
  "discardedCitations": 0
}
```

**Registros de la API:**

- No contienen la pregunta, los hallazgos, la respuesta ni la contraseña de PostgreSQL.
- Con Ollama: solo `POST http://localhost:11434/api/chat` y el código 200.
- Con Ollama apagado: solo `Fallo al llamar a Ollama: HttpRequestException.`

**Verificación tras integrar RFC-008:** `feature/backend` incorpora `origin/develop` hasta `1a29809` mediante fast-forward, sin conflictos y conservando los cambios locales del RFC-009. `dotnet build EnvDoctor.sln --no-restore` terminó sin errores ni advertencias; `dotnet test EnvDoctor.sln --no-build --no-restore` pasó las 137 pruebas (108 de la API y 29 del CLI).

**B-09: integración con Docker y consulta sin internet** (2026-12-07, UTC-4)

- Se trasladó el disco de datos de Docker Desktop a `D:\DockerDesktop\DockerDesktopWSL` desde su configuración, conservando los contenedores y volúmenes existentes. Esto resolvió la falta de espacio de C:.
- `docker compose -f feature-infraestructura/docker/docker-compose.yml config --quiet` y `up --build -d` terminaron correctamente. La API y la web se construyeron; PostgreSQL 18 y Ollama quedaron disponibles; `ollama-pull` terminó con código 0.
- Entorno: Ollama 0.40.21, `qwen3:4b` en CPU; imagen `ollama/ollama@sha256:8079c3b9ed3c128e1eb2f5f59157f5ad895b7050eb8a9fcd4c06f496b282c3fd`. Se reutilizó el modelo instalado en Windows, copiándolo al volumen de Docker; Ollama verificó su digest.
- Tras preparar el entorno con internet, se conectaron `db`, `api`, `web` y `ollama` únicamente a una red Docker `--internal`, con sus alias de servicio. Se comprobó `Internal: true`, ausencia de ruta por defecto y error `ENETUNREACH` al intentar salir a internet. Las peticiones de prueba se ejecutaron desde un contenedor Node en esa misma red; no se desconectó el equipo ni los demás proyectos.
- En esa red, la web respondió HTTP 200 y la API pasó `/health`. Se envió el mismo informe real del CLI, con un nombre de proyecto de prueba único. Se validó cada cita contra los hallazgos del informe.

| Paso en Docker | Resultado |
|---|---|
| `POST /api/scans` | 201, informe guardado |
| Consulta del informe y proyectos | 200 |
| Asistente sin consentimiento | 403 |
| Otorgar consentimiento | 200, `provider: ollama` |
| Asistente con consentimiento, sin internet | 200 en 53,165 s; 3 citas válidas y 0 descartadas |
| Revocar consentimiento y volver a preguntar | 200 al revocar; después 403 |
| Otorgar consentimiento y preguntar con Ollama detenido | 502 en 0,061 s |
| Registros de la API | No contienen la pregunta, los mensajes de los hallazgos, la respuesta ni la contraseña |

La red normal del Compose se restauró al finalizar, se reiniciaron la API y la web para renovar las conexiones y Ollama volvió a arrancar. Se verificó HTTP 200 tanto en `/health` de la API como en la web desde el equipo. Esta prueba verifica la integración por HTTP y la consulta sin internet con el entorno ya preparado; no comprueba un arranque completo sin internet ni la interacción visual del navegador.

Las evidencias de B-09 se incluyen en [docs/evidencias/rfc009](evidencias/rfc009/README.md): registros de construcción y arranque, resultados HTTP, aislamiento de red, respuesta con citas, revisión de logs y script de prueba. Los registros originales adicionales se conservan en la carpeta local `evidencias-rfc009/`, en la carpeta superior del checkout.

**CI del PR #23:** la ejecución [47979078375](https://github.com/NEW-Jeiferson/EnvDoctor/actions/runs/47979078375), correspondiente al commit `4011f50`, terminó correctamente. El [log de build-dotnet](evidencias/rfc009/ci-dotnet.txt) contiene 108 pruebas API y 29 CLI aprobadas, sin errores de compilación. La siguiente es una captura real de GitHub tomada el 2026-12-08; los registros Docker anteriores son archivos de ejecución, no capturas de terminal.

![CI del RFC-009 completado correctamente en GitHub](evidencias/rfc009/ci-github.jpg)
