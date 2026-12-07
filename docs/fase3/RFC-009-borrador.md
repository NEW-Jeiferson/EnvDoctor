# RFC-009: asistente con IA local (Ollama) y revisión final del backend (Fase 3)

<!-- Copiar a docs/rfc/RFC-009-ia-local-ollama.md en la rama feature/backend y completar lo marcado con TODO. Un solo RFC por pull request. -->

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-009 |
| Solicitante | TODO nombre (B) |
| Fecha | TODO AAAA-MM-DD |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Borrador |
| Fase | 3 |
| Rama y pull request | feature/backend hacia develop (TODO número) |

## 2. Descripción del cambio

- Reemplazar el proveedor Gemini por **Ollama** (modelo local `qwen3:4b`) a través de `IAiClient`, con `OllamaClient` (`POST /api/chat`, sin streaming, `think: false`, salida estructurada con el esquema `{answer, citations}`).
- Quitar el paquete `Google.GenAI`, el cliente de Gemini y el uso de `AI_API_KEY`.
- `AiOptions`: proveedor `ollama`, `BaseUrl` `http://localhost:11434`, `TimeoutSeconds` 300.
- Errores: Ollama apagado, modelo ausente, respuesta cortada o tiempo agotado devuelven 502; sin configuración devuelve 503.
- El consentimiento pasa a registrarse para el proveedor `ollama`; los consentimientos de `gemini` dejan de valer.
- Revisión de secretos y registros; correcciones de integración encontradas con el Compose de A.
- Documentación: doc 04, doc 08 y parte de B del doc 09.

## 3. Justificación

El profesor exige que el proyecto funcione totalmente en local. Con Ollama los hallazgos no salen del equipo, no hace falta clave y desaparece el límite de uso del nivel gratuito.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Cliente Ollama | feature-backend/src/Ai/OllamaClient.cs | Crear |
| Cliente Gemini | feature-backend/src/Ai/AiClient.cs | Eliminar (conservar `Parse` en una clase auxiliar) |
| Opciones de IA | feature-backend/src/Ai/AiOptions.cs | Modificar |
| Registro de servicios | feature-backend/src/Program.cs | Modificar |
| Dependencias | feature-backend/src/EnvDoctor.Api.csproj | Modificar (quitar Google.GenAI) |
| Configuración | feature-backend/src/appsettings.json | Modificar |
| Pruebas | feature-backend/tests/EnvDoctor.Api.Tests/ | Crear y modificar |
| Documentación | feature-backend/docs/04-api.md y 08-seguridad-privacidad.md | Modificar |
| Plan de pruebas | docs/09-plan-pruebas.md (parte de B) | Modificar |
| Este RFC | docs/rfc/RFC-009-ia-local-ollama.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | API de IA; no cambia el contrato del informe ni los endpoints |
| Cronograma | TODO |
| Otros integrantes | A aporta el Compose con Ollama (RFC-008); C actualiza el aviso de consentimiento y los mensajes de error (RFC-010) |
| Seguridad | Mejora: ningún dato sale del equipo. Los logs siguen sin incluir contenido |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El modelo no devuelve JSON válido | Media | Medio | `format` con esquema y `Parse` con respaldo |
| Respuestas lentas en CPU | Alta | Medio | Tiempo de espera de 300 s; C muestra estado de espera |
| Consentimientos viejos de `gemini` | Alta | Bajo | Se vuelve a pedir el consentimiento; documentarlo |
| TODO | | | |

## 7. Plan de implementación

1. Crear `OllamaClient` y sus pruebas con un manejador HTTP falso.
2. Ajustar `AiOptions`, `Program.cs` y `appsettings.json`; quitar Gemini.
3. Probar con Ollama real en local y luego con `docker compose up --build`.
4. Revisar logs y secretos.
5. Actualizar los documentos.

## 8. Plan de pruebas y criterios de aceptación

- Pruebas de `OllamaClient`: respuesta válida, JSON inválido, `done_reason: "length"`, conexión rechazada y tiempo agotado.
- `AssistantApiTests` siguen en verde.
- Con el Compose de A y sin internet (modelo ya descargado): una pregunta devuelve respuesta y citas válidas.
- Ningún log contiene pregunta, hallazgos ni respuesta.
- CI en verde. Evidencias en `docs/09-plan-pruebas.md`.

## 9. Plan de reversión

Volver a la etiqueta `v0.2.0` y restaurar `AI_API_KEY`. No hay migración de base de datos; los consentimientos de `gemini` se conservan en la tabla.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| | A | | | |
| | B | | | |
| | C | | | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | |
| Resultado | |
| Versión o etiqueta | v1.0.0 (BL-3) |
