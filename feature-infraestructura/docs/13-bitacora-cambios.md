# Bitácora de cambios

**Responsable:** A  
**Versión:** 1.0  
**Fecha:** 2026-12-09

## [Sin publicar]

## [v0.1.0]

<!-- Fase 1 -->

### Agregado

- 2026-11-27: detección de archivos de configuración, Docker, Compose y CI iniciales (RFC-001).
- 2026-12-01: docs/baselines.md, plantilla de pull request en .github y workflow validar-rfc (RFC-002).
- 2026-12-02: API, modelo de datos y endpoints de informes (RFC-003).
- 2026-12-03: maqueta de la web y configuración de TypeScript (RFC-004).

### Cambiado

- 2026-11-27: las carpetas de cada integrante se organizaron por capas (src/ y tests/).
- 2026-11-27: se actualizaron la solución, LEEME.md, los documentos 05 y 07, el RFC-001 y el reparto de tareas.
- 2026-12-01: el plan de gestión de la configuración define líneas base y la regla de un RFC por pull request (RFC-002).

## [v0.2.0]

<!-- Fase 2 -->

### Agregado

- 2026-12-03: comprobaciones de versiones, dependencias, Docker y puertos; Dockerfile de la API y servicio `api` en el Compose (RFC-005).
- 2026-12-03: asistente con IA (Gemini, nivel gratuito), enmascarado de secretos y consentimiento por proyecto en la API (RFC-006).
- 2026-12-04: web conectada a la API con informe, historial, consentimiento y chat (RFC-007).

### Cambiado

- 2026-12-04: la bitácora y docs/baselines.md registran el contenido de BL-2 (RFC-005).
- 2026-12-04: BL-2 aprobada (v0.2.0); se reconectó main con develop porque el pull request #20 se unió con squash (RFC-005).

## [v1.0.0]

<!-- Fase 3 -->

### Agregado

- 2026-12-07: servicios `ollama` y `ollama-pull` en el Compose y guía de la Fase 3 (RFC-008).
- 2026-12-08: asistente con IA local (Ollama, `qwen3:4b`) en la API, con pruebas y evidencias (RFC-009).
- 2026-12-09: interfaz final con aviso de IA local, estado de espera, diseño adaptable, accesibilidad básica y guion de la demostración (RFC-010).
- 2026-12-09: casos de prueba del CLI con proyectos rotos, revisión de seguridad, informe final de gestión de la configuración, README final y binarios del CLI en el Release (RFC-011).

### Cambiado

- 2026-12-08: la IA pasa de Gemini (nube, con clave) a Ollama (local, sin clave); se elimina `Google.GenAI` y `AI_API_KEY` (RFC-009).
- 2026-12-09: `ollama-pull` descarga el modelo solo si falta, de modo que el Compose arranca sin internet después de la primera vez (RFC-011).
- 2026-12-09: los documentos 05 y 06 y el README ya no mencionan `AI_API_KEY` (RFC-011).

### Eliminado

- 2026-12-08: cliente de Gemini, su paquete y las claves de IA (RFC-009).
