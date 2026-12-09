# Plan de pruebas

**Responsable:** Cada quien su parte  
**Versión:** 1.0  
**Fecha:** 2026-12-09

## Alcance

<!-- Qué se prueba -->

### Infraestructura (A, RFC-011)

- **CLI y reglas** (`feature-infraestructura/src`): detección de archivos, versiones, dependencias, Docker y puertos.
- **Pruebas automáticas:** `feature-infraestructura/tests/EnvDoctor.Cli.Tests` (xUnit), en el CI.
- **Pruebas manuales:** el CLI contra proyectos rotos creados a propósito; el Compose completo con y sin internet; revisión de seguridad (secretos, lectura limitada a la carpeta).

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

### Frontend (C, RFC-010)

- **Web** (`feature-frontend`): historial, informe por gravedad, consentimiento para la IA local, chat con estado de espera y mensajes de error (403, 502, 503 y sin conexión).
- **Pruebas automáticas:** `tsc --noEmit` en modo `strict` (job `build-frontend` del CI).
- **Pruebas manuales:** en el navegador contra el Compose de A (RFC-008) con la API de B (RFC-009) y Ollama real, a tres anchos de pantalla (360, 768 y 1280 px) y con teclado. Las capturas van en `docs/evidencias/rfc010/`.

## Casos

<!-- 
| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Responsable |
|---|---|---|---|---|---|
|   |   |   |   |   |   |
 -->

### Infraestructura (A)

"Pendiente" significa que el caso aún no se ejecutó en el equipo de A; se completa con la fecha y el resultado real.

| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Responsable |
|---|---|---|---|---|---|
| A-01 | Pruebas automáticas | `dotnet test EnvDoctor.sln` | Todas en verde | Correcto (2026-12-09, 9:53): 137 pruebas, 0 fallidas, 0 omitidas; compilación correcta en 27,2 s | A |
| A-02 | Carpeta vacía | CLI sobre una carpeta sin archivos de configuración | `SCAN001` (advertencia) y ningún archivo | Correcto (2026-12-09): `SCAN001` y 0 archivos | A |
| A-03 | Node sin archivo de bloqueo y motor imposible | `package.json` con dependencias y `engines.node >=99` | `DEP002` y `NODE002` | Correcto (2026-12-09): `DEP002` y `NODE002` | A |
| A-04 | .NET roto | `global.json` con SDK 1.0.100, `net99.0` y paquete con versión `13.*` | `NET002`, `NET003` (error) y `DEP007` | Correcto (2026-12-09): los tres hallazgos | A |
| A-05 | Python imposible | `pyproject.toml` con `>=3.99` y `requirements.txt` sin versiones | `PY002` y `DEP005` | Correcto (2026-12-09): ambos hallazgos | A |
| A-06 | Docker y puertos | Compose con el puerto 8080 repetido y contraseña escrita; `Dockerfile` con `node:latest` | `PORT001` (error), `DOCK004` y `DOCK005` | Correcto (2026-12-09): los tres. `DOCK004` lista `node:latest` del Dockerfile; no lista `postgres:latest` ni `nginx` del Compose | A |
| A-07 | Archivo sensible | Carpeta con `.env` (`API_KEY=...`) y `package.json` | `.env` no aparece en el informe y su contenido tampoco | Correcto (2026-12-09): solo aparece `package.json`; el valor del `.env` no está en el JSON | A |
| A-08 | Carpeta inexistente | `envdoctor /no/existe` | Mensaje claro y código de salida distinto de 0 | Correcto (2026-12-09): "La carpeta no existe" y código 1 | A |
| A-09 | Compose sin internet | Con el modelo ya descargado y sin red: `docker compose ... up -d` | `ollama-pull` termina sin descargar y la API inicia | Correcto (2026-12-09, 9:51): con el wifi apagado, `down` y `up -d` sin `--build`; `ollama-pull` terminó en `Exited (0)` con el mensaje "Modelo qwen3:4b ya descargado: no se necesita internet."; db y ollama `healthy`; API y web arriba | A |
| A-10 | Compose desde cero | Volumen `ollama-data` vacío, con internet: `up --build -d` | `ollama-pull` descarga el modelo y termina con éxito | No ejecutado con el script nuevo: exige borrar el volumen y bajar 2,5 GB. Con internet y el modelo presente, `up --build -d` terminó con `ollama-pull` en `Exited (0)` (2026-12-09, 9:41). La descarga desde cero con `ollama pull` se comprobó en el RFC-008 | A |
| A-11 | De punta a punta | Informe del CLI a la API, consentimiento y pregunta al asistente desde la web | Respuesta con citas válidas | Correcto (2026-12-09, 9:43 a 9:46): con el wifi apagado, informe de EnvDoctor en el historial, consentimiento para la IA local aceptado y pregunta "¿Cómo resuelvo ese problema?"; el asistente respondió con "Basado en: DOCK001". Observación: el texto de la respuesta incluye "(citations: DOCK001)" escrito por el modelo | A |
| A-12 | Imágenes y CLI publicados | Etiqueta `v1.0.0`: workflow `Publicar imagenes` | Imágenes en GHCR y `envdoctor-v1.0.0-win-x64.zip` y `-linux-x64.zip` en el Release | Correcto (2026-12-09, 11:00): al crear `v1.0.0` sobre `main` (`cd676d0`), el workflow `Publicar imagenes` #4 terminó en verde en 56 s; el Release `v1.0.0` incluye `envdoctor-v1.0.0-win-x64.zip` y `envdoctor-v1.0.0-linux-x64.zip` | A |

Los casos A-02 a A-08 se ejecutaron con el CLI compilado de `develop` (`daf7ff2`) en un entorno Linux; los proyectos de prueba se crearon a propósito y no contienen datos reales. En ese entorno Docker no estaba disponible, por eso `DOCK002` informó que el servicio de Docker no respondía.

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

### Frontend (C)

"Pendiente" significa que el caso aún no se ha ejecutado; se completa con la fecha, el resultado real y la captura.

| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Responsable |
|---|---|---|---|---|---|
| C-01 | Compilación estricta | `npx -p typescript@5 tsc --noEmit -p feature-frontend/tsconfig.json` | Sin errores | Correcto (2026-12-08) | C |
| C-02 | Sin HTML inseguro ni almacenamiento | `git grep -n "innerHTML\|localStorage" feature-frontend/src` | Solo aparecen en comentarios | Correcto (2026-12-08) | C |
| C-03 | Historial y filtro, 1280 px | Compose levantado, informe real del CLI enviado; abrir la web a 1280 px y filtrar por proyecto | Tres columnas; el informe aparece primero y el filtro funciona | Correcto (2026-12-08): informe real del CLI (`demo-tienda`, 7 hallazgos) y el del propio EnvDoctor; tres columnas sin desborde; filtro por EnvDoctor muestra "1 de 1" | C |
| C-04 | Informe por gravedad, 768 px | Abrir el informe a 768 px | Dos columnas; grupos error → advertencia → información con ícono y texto; acentos correctos | Correcto (2026-12-08): dos columnas, sin desborde horizontal (`scrollWidth` 768); grupos con ícono y texto; acentos correctos | C |
| C-05 | Informe y tabla, 360 px | Abrir el informe a 360 px | Una columna sin desbordes; la tabla de archivos se desplaza en horizontal dentro de su recuadro | Correcto (2026-12-08): una columna sin desborde; la tabla se desplaza dentro de su recuadro (416 px de contenido en 294 px) | C |
| C-06 | Botones táctiles | Medir botones, filtro e informes del historial con las herramientas del navegador a 360 px | Alto de al menos 44 px | Correcto (2026-12-08): medido con script en Chrome a 360, 768 y 1280 px; ningún botón, enlace ni selector visible mide menos de 44 px | C |
| C-07 | Consentimiento con IA local | Abrir "Revisar y aceptar…" | Aviso de modelo local (sin texto de Gemini); "Acepto" inactivo hasta marcar la casilla | Correcto (2026-12-08): aviso de modelo local sin texto de Gemini; "Acepto y continuar" inactivo hasta marcar la casilla | C |
| C-08 | Diálogo con teclado | Abrir el diálogo con `Enter`, recorrerlo con `Tab` y cerrarlo con `Esc` | Foco visible; se cierra con Esc y el foco vuelve al botón que lo abrió | Correcto (2026-12-08): al abrir, el foco va a la casilla; Esc cierra y el foco vuelve a "Revisar y aceptar…" con contorno visible de 3 px; con Tab el foco recorre casilla y "Cancelar" (y sale a la barra del navegador, comportamiento normal de `showModal`) | C |
| C-09 | Consentimiento de la Fase 2 | Proyecto con consentimiento previo para `gemini` | La web indica que hay que volver a aceptarlo para la IA local | Correcto (2026-12-08): consentimiento `gemini` insertado en la base local para EnvDoctor; la web pide volver a aceptarlo para la IA local y bloquea la pregunta | C |
| C-10 | Chat esperando | Con consentimiento, enviar una pregunta | "El modelo local está pensando, puede tardar…" con segundos; botón "Esperando…" bloqueado | Correcto (2026-12-08): texto de espera con segundos, botón "Esperando…" deshabilitado, `aria-busy="true"` y `aria-live="polite"` | C |
| C-11 | Respuesta real de Ollama | Esperar la respuesta de C-10 | Respuesta con "Basado en" y las citas | Correcto (2026-12-08): respuesta real de `qwen3:4b` en 15 s en CPU, con "Basado en: NET002 · global.json" | C |
| C-12 | Chat sin consentimiento | Revocar y preguntar (o usar un proyecto sin consentimiento) | Campo bloqueado con aviso; si la API responde 403, mensaje de consentimiento | Correcto (2026-12-08): sin consentimiento, el chat muestra el aviso de consentimiento; tras revocar, el campo queda bloqueado y el foco vuelve a "Revisar y aceptar…" | C |
| C-13 | IA local apagada (502) | `docker compose ... stop ollama` y preguntar | Mensaje "La IA local no respondió…" | Correcto (2026-12-08) a 1280 px: con Ollama detenido la API responde 502 y el chat muestra "La IA local no respondió…" | C |
| C-14 | API detenida | `docker compose ... stop api` y pulsar "Actualizar" | Mensaje de conexión; "Cargar más" oculto | Correcto (2026-12-08): mensaje "No se pudo conectar con la API…" en historial e informe; "Cargar más" oculto | C |
| C-15 | Chat y diálogo a 360 px | Abrir el diálogo y conversar a 360 px | Sin desbordes horizontales; el diálogo se desplaza si no cabe | Correcto (2026-12-08): sin desborde a 360 px; el diálogo (322×768 px) se desplaza por dentro y el formulario del chat cabe (294 px) | C |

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

### Frontend (C)

Capturas en `docs/evidencias/rfc010/`, sin contraseñas ni datos privados (usar un proyecto de ejemplo o el propio EnvDoctor). Nombre sugerido: `C-NN-ancho.png`, por ejemplo `C-05-360.png`.

| Caso | Ancho | Captura |
|---|---|---|
| C-03 | 1280 px | [C-03-1280.png](evidencias/rfc010/C-03-1280.png), [C-03-1280-filtro.png](evidencias/rfc010/C-03-1280-filtro.png) |
| C-04 | 768 px | [C-04-768.png](evidencias/rfc010/C-04-768.png) |
| C-05 | 360 px | [C-05-360.png](evidencias/rfc010/C-05-360.png) |
| C-07 | 1280 px | [C-07-1280.png](evidencias/rfc010/C-07-1280.png) |
| C-08 | 1280 px | [C-08-1280.png](evidencias/rfc010/C-08-1280.png) |
| C-09 | 1280 px | [C-09-1280.png](evidencias/rfc010/C-09-1280.png) |
| C-10 | 1280 px | [C-10-1280.png](evidencias/rfc010/C-10-1280.png) |
| C-11 | 1280 px | [C-11-1280.png](evidencias/rfc010/C-11-1280.png) |
| C-12 | 1280 px | [C-12-1280-403.png](evidencias/rfc010/C-12-1280-403.png), [C-12-1280.png](evidencias/rfc010/C-12-1280.png) |
| C-13 | 1280 px | [C-13-1280.png](evidencias/rfc010/C-13-1280.png) |
| C-14 | 1280 px | [C-14-1280.png](evidencias/rfc010/C-14-1280.png) |
| C-15 | 360 px | [C-15-360-dialogo.png](evidencias/rfc010/C-15-360-dialogo.png), [C-15-360-chat.png](evidencias/rfc010/C-15-360-chat.png) |

**Cómo se probó (2026-12-08, Ronald, C):** Docker Desktop 4.101 con el Compose del RFC-008 (`docker compose up --build`), API del RFC-009 y Ollama con `qwen3:4b` en CPU, sin tarjeta gráfica. Los informes se generaron con el CLI real (`dotnet run --project feature-infraestructura/src/EnvDoctor.Cli`) sobre el propio repositorio (0 hallazgos) y sobre un proyecto de ejemplo con errores a propósito (`demo-tienda`: 1 error y 6 advertencias). Las capturas y medidas se tomaron con Chrome 158 sin interfaz, controlado por un script (puppeteer-core), a 1280×900, 768×1024 y 360×800. La única petición fallida en la consola fue `favicon.ico` (404), que no afecta. **No se probó** el 503 (exige cambiar la configuración de la API en el Compose de A) ni con lector de pantalla real; el contraste no se midió con herramienta.

### Infraestructura (A)

Capturas en `docs/evidencias/rfc011/`, tomadas el 2026-12-09 en el equipo de A. No contienen contraseñas; la de PostgreSQL solo vive en la terminal.

| Caso | Captura | Qué muestra |
|---|---|---|
| A-01 | [A-01-pruebas-automaticas.png](evidencias/rfc011/A-01-pruebas-automaticas.png) | `dotnet test`: 137 correctas, 0 fallidas |
| A-09 | [A-09-arranque-sin-internet.png](evidencias/rfc011/A-09-arranque-sin-internet.png) | Con el wifi apagado (ícono de red en la barra), `down` y `up -d`: `ollama-pull` en `Exited (0)` y el mensaje "Modelo qwen3:4b ya descargado: no se necesita internet." |
| A-10 | [A-10-arranque-con-internet-modelo-presente.png](evidencias/rfc011/A-10-arranque-con-internet-modelo-presente.png) | Con internet y el modelo ya en el volumen: `up --build -d` termina con `ollama-pull` en `Exited (0)` y el log "ya descargado" |
| A-11 | [A-11-consentimiento-pendiente.png](evidencias/rfc011/A-11-consentimiento-pendiente.png) | Web con el informe y el consentimiento aún sin aceptar |
| A-11 | [A-11-informe-sin-internet.png](evidencias/rfc011/A-11-informe-sin-internet.png) | Con el consentimiento aceptado (9:43), el asistente responde con "Basado en: DOCK001" sin internet |
