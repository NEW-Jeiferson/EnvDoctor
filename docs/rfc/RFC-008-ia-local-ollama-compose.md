# RFC-008: IA 100 % local con Ollama en el Compose y guía de la Fase 3

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-008 |
| Solicitante | NEW-Jeiferson (A) |
| Fecha | 2026-12-06 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 3 |
| Rama y pull request | feature/infraestructura hacia develop, [pull request #22](https://github.com/NEW-Jeiferson/EnvDoctor/pull/22) |

## 2. Descripción del cambio

Primer paso de la Fase 3 (parte de A): dejar listo el entorno para que B y C trabajen.

- **IA local (decisión del profesor: todo debe funcionar en local).** El Compose agrega los servicios `ollama` (modelo servido en el propio equipo, volumen `ollama-data`) y `ollama-pull` (descarga el modelo una sola vez). El servicio `api` deja de recibir `AI_API_KEY` y recibe `Ai__Provider=ollama`, `Ai__BaseUrl=http://ollama:11434` y `Ai__Model`. Modelo por defecto: `qwen3:4b`, cambiable con `OLLAMA_MODEL`. El cliente de IA de la API lo implementa B en el RFC-009.
- **Guía de la Fase 3** (`docs/16-guia-fase3-BC.md`) y borradores de RFC-009 y RFC-010 en `docs/fase3/`, para que B y C empiecen. Los borradores no están en `docs/rfc/` porque un pull request solo puede tocar un RFC; cada uno los copia a `docs/rfc/` en su propio pull request.

Queda fuera de este RFC y se hará en el RFC-011 (A): casos de prueba con proyectos rotos, revisión de seguridad, empaquetado del CLI, pipeline de publicación, documentos 06, 07, 08, 09 y 13, y el cierre de BL-3.

## 3. Justificación

El profesor pidió que todo funcione en local: con Gemini los hallazgos salían del equipo hacia un tercero y se necesitaba una clave. Con Ollama no hay clave, no hay costo ni límite de uso. B y C dependen de este cambio del Compose para poder desarrollar y probar la IA local, por eso va primero y por separado.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Compose | feature-infraestructura/docker/docker-compose.yml | Modificar |
| Guía de la Fase 3 | docs/16-guia-fase3-BC.md | Crear |
| Borradores de RFC-009 y RFC-010 | docs/fase3/ | Crear |
| Este RFC | docs/rfc/RFC-008-ia-local-ollama-compose.md | Crear |

No se modifica código de `feature-backend/src` ni de `feature-frontend/src`.

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Fase 3, parte de A |
| Cronograma | La imagen de Ollama y el modelo pesan varios GB: la primera ejecución descarga el modelo (requiere internet una vez). Después funciona sin red |
| Otros integrantes | B implementa el cliente Ollama (RFC-009) y quita Gemini; C actualiza el aviso del consentimiento (RFC-010). Mientras B no lo integre, `Ai__Provider=ollama` no es soportado por la API |
| Seguridad | Mejora: ningún dato sale del equipo al usar el asistente. `ollama` no publica puertos al host |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El equipo de la demo no tiene RAM suficiente para el modelo | Media | Alto | Probar antes; alternativa `OLLAMA_MODEL=llama3.2:3b`. Hacer el pull del modelo antes de la demo |
| Sin internet el día de la demo y modelo sin descargar | Media | Alto | Dejar el volumen `ollama-data` poblado antes; ensayo sin red |
| Respuestas lentas en CPU | Alta | Medio | `TimeoutSeconds` mayor y mensaje de espera en la web; plan alterno en el guion |
| El modelo no respeta el JSON de respuesta | Media | Medio | Salida estructurada de Ollama (`format` con el esquema) y el `Parse` actual como respaldo |
| Etiqueta `latest` de la imagen cambia de comportamiento | Baja | Medio | Fijar la versión con `OLLAMA_IMAGE` antes de crear v1.0.0 |

## 7. Plan de implementación

1. Compose con `ollama`, `ollama-pull` y variables de la API.
2. Guía de la Fase 3 y borradores de RFC para B y C.
3. Pull request a `develop`, aprobación y aviso a B y C.

Contrato para B (RFC-009): `OllamaClient : IAiClient` con `POST {BaseUrl}/api/chat`, `stream: false`, `think: false`, `format` = el esquema `{answer, citations}` actual y `options.num_predict = MaxTokens`. Proveedor `ollama`; `IsConfigured` no exige clave; el consentimiento sigue por proveedor. Conexión rechazada o tiempo agotado a `AiUnavailableException` (502). Se quita el paquete Google.GenAI. Detalle en la guía.

## 8. Plan de pruebas y criterios de aceptación

- `docker compose -f feature-infraestructura/docker/docker-compose.yml config` valida el archivo sin errores.
- `docker compose up --build` levanta db, web, ollama y termina `ollama-pull` con éxito (la API usará Ollama cuando B integre el RFC-009).
- CI en verde.

## 9. Plan de reversión

Volver al tag `v0.2.0` (`git switch --detach v0.2.0`) y levantar el Compose anterior con `AI_API_KEY`. Los datos de PostgreSQL no cambian con este RFC.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| NEW-Jeiferson | A | Solicitante | 2026-12-06 | |
| | B | | | |
| RonaldReyes27 | C | Aprobado | 2026-12-07 | Revisión «Aprobado» del PR #22 sobre el commit 90230c5 |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-07 |
| Resultado | Unido a develop con el pull request #22 (commit 1a29809). Los 6 checks del PR pasaron. Con el Compose levantado, `ollama-pull` descargó `qwen3:4b` (2,5 GB) y `ollama run` respondió. B comprobó después la integración completa (RFC-009). Quedó pendiente que `ollama-pull` no necesite internet cuando el modelo ya existe; se corrige en el RFC-011 |
| Versión o etiqueta | Incluido en BL-3 (v1.0.0) |
