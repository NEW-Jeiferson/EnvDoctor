# EnvDoctor: guía de la Fase 3 (cierre y entrega)

**Responsable:** A  
**Versión:** 1.0  
**Fecha:** 2026-12-06  
**Para:** B (backend) y C (frontend). A trabaja en el RFC-008.

La Fase 3 cierra el proyecto con la línea base BL-3 (v1.0.0). El profesor pidió que **todo funcione en local**: la IA pasa de Gemini (nube) a **Ollama** (en el propio equipo, dentro del Docker Compose). Esta guía dice qué hace cada quien, en qué orden y cómo entregarlo.

## 1. Qué cambia en esta fase

| Antes (v0.2.0) | Ahora (v1.0.0) |
|---|---|
| IA: Gemini, necesita `AI_API_KEY` y salir a internet | IA: Ollama en el Compose, sin clave y sin enviar datos fuera del equipo |
| Aviso en la web: "revisores humanos de Gemini pueden leer lo que se envía" | Aviso nuevo: el análisis se hace en este equipo con un modelo local |
| Errores 429 por cuota del nivel gratuito | Ya no aplica; los problemas serán Ollama apagado, modelo sin descargar o respuesta lenta |

Cómo queda el Compose (lo hace A en el RFC-008): servicios `db`, `api`, `web`, `ollama` y `ollama-pull`. La API recibe `Ai__Provider=ollama`, `Ai__BaseUrl=http://ollama:11434` y `Ai__Model=qwen3:4b`.

## 2. Reglas de siempre (no cambian)

- Cada quien trabaja en su rama y dentro de su carpeta.
- **Un RFC por pull request.** El título empieza con el RFC: `RFC-009: ...`. El workflow `validar-rfc` falla si el PR toca otro RFC.
- PR de su rama a `develop`: 1 aprobación de otro integrante y CI en verde.
- Revisen los PR de los otros dos.
- No suban secretos ni archivos `.env`.

Números de RFC de esta fase: **RFC-008 (A, Compose con Ollama), RFC-009 (B), RFC-010 (C)** y RFC-011 (A, cierre).

## 3. Antes de empezar (B y C)

Esperen a que A avise que el RFC-008 (Compose con Ollama) ya está en `develop`. Luego, en su rama (cambien `backend` por `frontend` si son C):

    git switch feature/backend
    git pull
    git fetch origin
    git merge origin/develop

Copien su borrador de RFC desde `docs/fase3/` a `docs/rfc/`:

    copy docs\fase3\RFC-009-borrador.md docs\rfc\RFC-009-ia-local-ollama.md      (B)
    copy docs\fase3\RFC-010-borrador.md docs\rfc\RFC-010-interfaz-final-demo.md  (C)

Los borradores están en `docs/fase3/` y no en `docs/rfc/` porque el PR de A solo puede contener el RFC-008.

**Instalar Ollama en su PC para desarrollar** (una vez):

    ollama pull qwen3:4b
    ollama run qwen3:4b "di hola"      (comprueba que responde; salir con /bye)

## 4. Tareas de B (backend): RFC-009

Objetivo: que la API use Ollama en lugar de Gemini, sin romper el contrato ni el consentimiento.

| # | Tarea | Detalle |
|---|---|---|
| B1 | `OllamaClient : IAiClient` | Nuevo archivo en `src/Ai/`. Contrato en la sección 4.1 |
| B2 | `AiOptions` | Proveedor por defecto `ollama`; `BaseUrl` por defecto `http://localhost:11434`; modelo `qwen3:4b`; `TimeoutSeconds` 300 (en CPU el modelo tarda). Quitar `ApiKey` y `AI_API_KEY` |
| B3 | Registro en `Program.cs` | Registrar `OllamaClient` con `HttpClient` tipado (`AddHttpClient`). Quitar el cliente de Gemini |
| B4 | Quitar `Google.GenAI` | Borrar `AiClient.cs` de Gemini y el paquete del `.csproj`; confirmar que compila sin él |
| B5 | `IsConfigured` | Verdadero si el proveedor es `ollama` y `BaseUrl` no está vacía. No se exige clave |
| B6 | Consentimiento | El proveedor ahora es `ollama`. Los consentimientos viejos de `gemini` dejan de valer (se compara por proveedor): anotarlo en el RFC y en el doc 04 |
| B7 | Pruebas | `OllamaClientTests` con un `HttpMessageHandler` falso: respuesta válida, JSON inválido (devuelve texto sin citas), `done_reason: "length"` (502), conexión rechazada (502), tiempo agotado (502). Mantener `AssistantApiTests` con `FakeAiClient` |
| B8 | Revisar secretos y registros | Confirmar que ningún log incluye pregunta, hallazgos ni respuesta; solo el tipo de error. Revisar que no queden claves en `appsettings`, `launchSettings` ni user-secrets de ejemplo |
| B9 | Integración y entorno publicado | Con `docker compose up --build` probar: informe, consentimiento y pregunta al asistente de punta a punta. Corregir lo que falle |
| B10 | Documentación | Doc 04 (errores y variables nuevas), doc 08 (la IA ahora es local; actualizar la tabla "Datos que se inspeccionan" y "Consentimiento"), y su parte del doc 09 |

### 4.1 Contrato del cliente de Ollama

Petición (sin streaming):

    POST {BaseUrl}/api/chat
    {
      "model": "qwen3:4b",
      "stream": false,
      "think": false,
      "messages": [
        { "role": "system", "content": "<SystemPrompt>" },
        { "role": "user",   "content": "<UserPrompt>" }
      ],
      "format": { ...mismo esquema JSON actual {answer, citations}... },
      "options": { "num_predict": 4000, "temperature": 0.2 }
    }

Respuesta que interesa: `message.content` (texto JSON) y `done_reason` (`"stop"` es correcto; `"length"` es respuesta cortada, tratarla como `AiUnavailableException`).

Reglas:

- Reusar `AiClient.Parse(text)` para leer `answer` y `citations` (ya existe y tiene respaldo si el JSON no es válido).
- `HttpRequestException`, tiempo agotado o respuesta vacía a `AiUnavailableException` (502). Ya no se lanza `AiRateLimitedException` (puede quedar definida para no tocar el contrato).
- Sin reintentos automáticos largos: si Ollama está apagado, que falle rápido.
- Registrar solo el tipo de error y el código HTTP, nunca el contenido.
- El esquema `format` es el mismo `AnswerSchema` actual; Ollama lo usa para forzar el JSON.

### 4.2 Cómo probar sin Docker

    ollama pull qwen3:4b
    dotnet run --project feature-backend/src      (con Ai__BaseUrl=http://localhost:11434)

Archivo `EnvDoctor.Api.http` para disparar las peticiones.

## 5. Tareas de C (frontend): RFC-010

Objetivo: que la web refleje que la IA es local, se vea bien en pantallas pequeñas y quede lista para la demo.

| # | Tarea | Detalle |
|---|---|---|
| C1 | `ConsentDialog` | Quitar el aviso de Gemini. Nuevo texto: el asistente usa un modelo que corre en este equipo; los hallazgos enmascarados y la pregunta no salen de aquí. Se mantiene la casilla de confirmación y poder revocar |
| C2 | `ChatPanel`: estado de espera | El modelo local puede tardar. Mostrar "El modelo local está pensando, puede tardar…" y bloquear el botón mientras responde. No usar `innerHTML` |
| C3 | Mensajes de error | 503 pasa a significar "la IA local no está disponible o falta descargar el modelo"; 502, "la IA local no respondió, intente de nuevo". Quitar el consejo de esperar por límite de uso (429 ya no aplica) |
| C4 | Pantallas pequeñas | Diseño probado a 360, 768 y 1280 px de ancho: tabla de archivos con desplazamiento horizontal, botones táctiles de al menos 44 px, chat y diálogo sin desbordar |
| C5 | Accesibilidad básica | Foco visible, el diálogo se cierra con Esc y devuelve el foco, contraste suficiente, `aria-live` para las respuestas del chat |
| C6 | Manual de usuario (doc 10) | Capturas y pasos actualizados: cómo levantar el Compose, cómo enviar un informe, cómo usar el chat |
| C7 | Guion de la demo (doc 12) | Recorrido con minutos y quién presenta, datos de ejemplo y plan alterno (ver sección 7) |
| C8 | Pruebas | Parte de C del doc 09: lista de pruebas manuales por tamaño de pantalla con capturas |
| C9 | Compilación | `tsc` en modo estricto sin errores (lo exige el CI) |

## 6. Orden de entrega y cierre de fase

1. **A:** RFC-008 (Compose con Ollama y esta guía). Va primero para que B y C partan de él. Después A sigue con el RFC-011 (pruebas, seguridad, empaquetado del CLI y cierre de BL-3).
2. **B:** RFC-009. **C:** RFC-010 (pueden ir en paralelo; C usa el mensaje de errores del contrato de la sección 4.1).
3. Cada RFC pasa a *Implementado* al unir su PR a `develop`, con el número del PR.
4. Con los tres PR en `develop` y el CI en verde, A abre el PR **`BL-3: cierre de la Fase 3`** (de `develop` a `main`, **merge commit**, 2 aprobaciones). En BL-2 se usó squash y hubo que reconectar el historial; no repetir.
5. Se actualiza `docs/baselines.md` (BL-3 aprobada y RFC incluidos) y la bitácora.
6. A crea la etiqueta desde `main`:

        git switch main
        git pull
        git tag -a v1.0.0 -m "BL-3: cierre de la Fase 3"
        git push origin v1.0.0

7. `release.yml` publica las imágenes. Se crea el Release en GitHub con el mismo tag, la lista de RFC y los binarios del CLI.

## 7. Demostración (todos participan)

Preparación el día anterior: `docker compose up --build`, esperar a que `ollama-pull` termine, probar una pregunta y **ensayar sin internet**.

Plan alterno:

- Si el modelo tarda demasiado: usar `OLLAMA_MODEL=llama3.2:3b` o mostrar la respuesta ya grabada.
- Si falla Docker: ejecutar el CLI (`envdoctor <carpeta>`) y mostrar el informe JSON.
- Si falla la red: no afecta, todo es local (el modelo ya está descargado).

## 8. Entregables finales y responsables

| Entregable | Responsable |
|---|---|
| Versión final funcional | A, B y C |
| Release v1.0.0 | A |
| Documentación técnica completa | A, B y C (cada uno sus docs) |
| Instrucciones de instalación y ejecución (README, doc 14) | A, B y C |
| Evidencias de pruebas (doc 09) | A, B y C (cada uno su parte) |
| Historial de versiones (doc 13 y baselines) | A |
| Informe final de gestión de configuración | A, con aportes de B y C |
| Presentación y demostración | A, B y C |
| Pull requests y RFC | Cada quien el suyo |

## 9. Lista de comprobación antes del PR

- [ ] Mi RFC está en `docs/rfc/` con todos los campos y estado *En revisión*.
- [ ] El título del PR empieza con `RFC-0NN:`.
- [ ] Compila y las pruebas pasan en local.
- [ ] No hay claves, `.env` ni capturas con datos sensibles.
- [ ] Actualicé mis documentos y la bitácora tiene mi línea.
- [ ] Le pedí revisión a un compañero.
