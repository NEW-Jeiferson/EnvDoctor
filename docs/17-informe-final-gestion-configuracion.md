# Informe final de gestión de la configuración

**Responsable:** A, con aportes de B y C  
**Versión:** 1.0  
**Fecha:** 2026-12-09

## 1. Resumen

EnvDoctor se desarrolló en tres fases de una semana, con tres integrantes y control de cambios por solicitudes de cambio (RFC). Cada cambio nació como un RFC, se implementó en la rama de su dueño, se unió a `develop` con un pull request que lleva el nombre del RFC y se cerró dejando constancia de la aprobación. Al final de cada fase se congeló una línea base con una etiqueta de Git y un Release.

| Dato | Valor |
|---|---|
| Repositorio | https://github.com/NEW-Jeiferson/EnvDoctor |
| Inicio | 2026-11-27 |
| Líneas base | BL-1 (v0.1.0), BL-2 (v0.2.0) y BL-3 (v1.0.0) |
| RFC | 11 (RFC-001 a RFC-011), más la plantilla RFC-000 |
| Commits en `develop` (al 2026-12-09) | 73: 48 de Jeiferson, 14 de Luis Alejandro y 11 de Ronald (con dos nombres de autor) |

## 2. Elementos de configuración

| Elemento | Ubicación | Responsable |
|---|---|---|
| CLI y reglas | `feature-infraestructura/src` y `tests` | A |
| Docker Compose y Dockerfile | `feature-infraestructura/docker` y cada `Dockerfile` | A |
| Workflows de CI/CD | `.github/workflows` | A |
| API, datos e IA | `feature-backend` | B |
| Web | `feature-frontend` | C |
| RFC, líneas base, pruebas y evidencias | `docs/` | Todos |

## 3. Estrategia de ramas y reglas

- `main` (estable) y `develop` (integración), protegidas por reglas de GitHub: solo cambian por pull request, sin push forzado y sin borrar la rama. `develop` exige 1 aprobación y `main` exige 2, con el CI en verde.
- Una rama por integrante: `feature/infraestructura`, `feature/backend` y `feature/frontend`. No se crean ramas nuevas por RFC.
- Un pull request corresponde a un solo RFC y su título empieza con el ID (`RFC-009: ...`). El workflow `validar-rfc` lo comprueba. El de cierre de fase se titula `BL-n: cierre de la Fase n`.
- Un RFC nuevo no se abre hasta que el anterior de la misma persona se unió a `develop`.
- Detalle en `feature-infraestructura/docs/07-gestion-configuracion.md` y `feature-infraestructura/ramas/GUIA_RAMAS.md`.

## 4. Líneas base

| Línea base | Etiqueta | Fase | RFC incluidos | Contenido |
|---|---|---|---|---|
| BL-1 | v0.1.0 | 1 | 001 a 004 | CLI base, Docker y CI, API y modelo de datos, maqueta web, control de cambios |
| BL-2 | v0.2.0 | 2 | 005 a 007 | Comprobaciones de versiones, dependencias, Docker y puertos; IA con enmascarado y consentimiento; informe, chat e historial en la web |
| BL-3 | v1.0.0 | 3 | 008 a 011 | IA 100 % local con Ollama, interfaz final, arranque del Compose sin internet, pruebas, empaquetado del CLI y documentación final |

## 5. Registro de RFC

| RFC | Dueño | Tema | Pull request | Estado |
|---|---|---|---|---|
| 001 | A | Base de infraestructura | #2 | Implementado |
| 002 | A | Control de cambios y líneas base | #4 | Implementado |
| 003 | B | API, modelo de datos y endpoints | #5 | Implementado |
| 004 | C | Maqueta y TypeScript | #8 | Implementado |
| 005 | A | Comprobaciones y API en Docker | #14 | Implementado |
| 006 | B | IA, enmascarado de secretos y consentimiento | #13 | Implementado |
| 007 | C | Informe, chat, historial y consentimiento | #17 | Implementado |
| 008 | A | IA local con Ollama en el Compose | #22 | Implementado |
| 009 | B | Asistente con IA local en la API | #23 | Implementado |
| 010 | C | Interfaz final y guion de la demostración | #24 | Implementado |
| 011 | A | Arranque sin internet, pruebas, empaquetado y cierre de BL-3 | #29 | Implementado |

## 6. Control de calidad y seguridad

- **CI en cada push y pull request:** compilación y pruebas de .NET (137 pruebas: 108 de la API y 29 del CLI) y revisión estricta de TypeScript. GitGuardian revisa secretos en los pull requests.
- **Publicación:** al crear una etiqueta `vX.Y.Z`, `release.yml` construye y publica las imágenes Docker y adjunta el CLI para Windows y Linux al Release.
- **Secretos:** la contraseña de PostgreSQL solo se pasa por variable de entorno. Desde la Fase 3 no hay ninguna clave de IA.
- **Privacidad:** la IA corre en el equipo; igualmente se enmascaran posibles secretos, se excluyen archivos sensibles, se pide consentimiento por proyecto y los registros no incluyen preguntas ni respuestas.
- **Pruebas y evidencias:** `docs/09-plan-pruebas.md` y `docs/evidencias/`.

## 7. Incidencias y lecciones

| Incidencia | Qué pasó | Qué se hizo | Lección |
|---|---|---|---|
| Título de PR inválido (RFC-002) | El primer intento falló en `validar-rfc` porque el título empezaba con "docs:" | Se corrigió el título | La validación automática detecta errores de formato antes de la revisión |
| Etiqueta v0.1.0 creada antes de tiempo (BL-1) | Se creó sobre un commit anterior al merge de cierre | Se borró y se volvió a crear sobre `main`; el Release se publicó con la segunda | Crear la etiqueta solo después de unir el PR de cierre |
| Commit firmado con otra identidad (RFC-004) | Un commit de Ronald salió con el nombre de Jeiferson porque se hizo desde su equipo | No se reescribió la historia: se añadió un commit con la autoría correcta y se explicó en el PR | Usar cada quien su cuenta y configuración de Git |
| PR de BL-2 unido con squash (#20) | `main` y `develop` quedaron con historiales distintos | Se unió `main` en `develop` con un merge commit, sin reescribir ramas | Los PR de cierre se unen con merge commit |
| Cambio de IA a local | El profesor pidió que todo funcione en local; Gemini enviaba datos a un tercero y necesitaba clave | RFC-008, 009 y 010 cambiaron el Compose, la API y la web; se eliminó Gemini | Un cambio grande se divide en un RFC por integrante |
| Arranque sin internet | `ollama-pull` intentaba descargar el modelo en cada arranque y la API depende de que termine bien | RFC-011: solo descarga si el modelo falta | Probar el escenario de la demostración antes, no solo el camino normal |

## 8. Auditoría al cierre

Se compararon los RFC cerrados con los pull requests y el CI de cada fase (sección 5). El pull request `BL-3: cierre de la Fase 3` (#31) se unió a `main` con merge commit el 2026-12-09 (`cd676d0`) y se creó la etiqueta anotada `v1.0.0` sobre ese commit. `Publicar imagenes` #4 terminó en verde y el Release incluye el CLI para Windows y Linux (caso A-12). GitGuardian marcó 2 falsos positivos de la Fase 2 en ese pull request (datos falsos de las pruebas del enmascarado y una referencia a variable de entorno en el Compose); se resolvieron en su panel.
