# RFC-010: interfaz final, aviso de IA local y guion de la demostración (Fase 3)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-010 |
| Solicitante | Ronald (C) |
| Fecha | 2026-12-08 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 3 |
| Rama y pull request | feature/frontend hacia develop, [pull request #24](https://github.com/NEW-Jeiferson/EnvDoctor/pull/24) |

## 2. Descripción del cambio

- **Consentimiento:** se reemplaza el aviso del nivel gratuito de Gemini por uno que explica que el asistente usa un modelo local (Ollama) que corre en este equipo y que los hallazgos enmascarados, la lista de archivos y la pregunta no salen de aquí. Se mantienen la casilla de confirmación, cancelar y revocar. Si el proyecto tenía un consentimiento de la Fase 2 para `gemini`, la web indica que hay que volver a darlo para `ollama`.
- **Chat:** estado de espera "El modelo local está pensando, puede tardar…" con el tiempo transcurrido, botón y campo bloqueados mientras responde y `aria-live` para las respuestas.
- **Errores:** mensajes según los códigos que define B en `feature-backend/docs/04-api.md` (RFC-009):
  - 502: la IA local no respondió (Ollama apagado, modelo sin descargar o tiempo agotado); intente de nuevo.
  - 503: el asistente de IA local no está configurado en la API.
  - 429: se quita el consejo de esperar por la cuota de Gemini y queda un mensaje genérico, porque B mantiene el código reservado.
- **Diseño adaptable:** ajustes y pruebas a 360, 768 y 1280 px; tabla de archivos con desplazamiento horizontal; botones y controles táctiles de al menos 44 px; chat y diálogo sin desbordar.
- **Accesibilidad básica:** foco visible; el diálogo se cierra con Esc y devuelve el foco al botón que lo abrió; contraste suficiente; `aria-live` en el chat.
- **Documentación:** manual de usuario (doc 10), guion de la demostración (doc 12) y parte de C del plan de pruebas (doc 09).
- Sin `innerHTML` ni `localStorage` (se mantiene la regla del RFC-007).

## 3. Justificación

El proyecto debe funcionar totalmente en local por decisión del profesor (RFC-008 y RFC-009 ya en develop). La interfaz tiene que decir la verdad sobre a dónde van los datos, tolerar respuestas lentas del modelo en CPU (B midió entre 53 y 108 s) y verse bien en cualquier pantalla. La demostración necesita un guion ensayado.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Diálogo de consentimiento | feature-frontend/src/components/ConsentDialog.ts | Modificar |
| Chat | feature-frontend/src/components/ChatPanel.ts | Modificar |
| Cliente de la API (mensajes de error) | feature-frontend/src/api/ApiClient.ts | Modificar |
| Vista del informe (tabla desplazable con el teclado) | feature-frontend/src/components/ReportView.ts | Modificar |
| Estilos | feature-frontend/styles.css | Modificar |
| Página | feature-frontend/index.html | Modificar |
| Manual de usuario | feature-frontend/docs/10-manual-usuario.md | Modificar |
| Guion de la demostración | docs/12-guion-demo.md | Modificar |
| Plan de pruebas | docs/09-plan-pruebas.md (parte de C) | Modificar |
| Capturas de las pruebas | docs/evidencias/rfc010/ | Crear |
| Este RFC | docs/rfc/RFC-010-interfaz-final-demo.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Solo la interfaz y su documentación. No cambia la API, el Compose ni el contrato del informe |
| Cronograma | Fase 3 (semana 3). Va en paralelo con el RFC-009 (ya unido) y debe estar en develop antes del PR `BL-3: cierre de la Fase 3` |
| Otros integrantes | Depende de los códigos de error de B (502 y 503, RFC-009) y del Compose de A (RFC-008). En los documentos compartidos 09 y 12 solo se agrega la parte de C y el guion; no se modifica la parte de B |
| Seguridad | Se mantiene `textContent`; el texto del consentimiento coincide con `feature-backend/docs/08-seguridad-privacidad.md` (Ollama local, se mantienen enmascarado y consentimiento) |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Respuesta del modelo muy lenta y el usuario cree que se colgó | Alta | Medio | Estado de espera visible con el tiempo transcurrido y botón bloqueado |
| Texto del consentimiento distinto al doc 08 | Baja | Medio | Revisarlo con B |
| La guía de la Fase 3 y la API asignan distinto significado a 502 y 503 | Media | Bajo | Se siguen los códigos documentados por B en `04-api.md`; se avisa a A y B |
| Conflicto en los documentos compartidos 09 y 12 | Baja | Bajo | Solo se agregan secciones de C; se coordina con A antes del PR |
| La demo falla por el modelo o por Docker | Media | Alto | Plan alterno del guion: modelo más pequeño, respuesta grabada o CLI con el JSON |

## 7. Plan de implementación

1. Actualizar consentimiento, chat y mensajes de error.
2. Ajustar estilos y probar en tres anchos.
3. Actualizar manual y guion de la demostración.
4. Ensayar la demo completa con el Compose, también sin internet.

## 8. Plan de pruebas y criterios de aceptación

- `tsc` estricto sin errores; CI en verde.
- Informe, historial, consentimiento y chat funcionan contra la API real a 360, 768 y 1280 px sin desbordes.
- Los errores 502 y 503 muestran el mensaje nuevo.
- El diálogo se cierra con Esc, devuelve el foco y se navega con teclado.
- Capturas como evidencia en `docs/09-plan-pruebas.md`.

**Resultado de las pruebas (2026-12-08, Ronald, C):** se probó con Docker Desktop y el Compose del RFC-008 (API del RFC-009 y Ollama `qwen3:4b` en CPU), con informes reales del CLI, en Chrome a 1280, 768 y 360 px. Pasaron los casos C-01 a C-15 de `docs/09-plan-pruebas.md`, con capturas en `docs/evidencias/rfc010/`:

- sin desbordes horizontales en los tres anchos y la tabla de archivos con desplazamiento propio a 360 px;
- ningún control visible mide menos de 44 px;
- el diálogo se cierra con Esc, devuelve el foco y tiene contorno de foco visible;
- el chat muestra el estado de espera y una respuesta real con citas en 15 s;
- con Ollama detenido se muestra el mensaje del 502;
- con la API detenida se muestra el mensaje de conexión;
- un consentimiento previo de Gemini se pide de nuevo para la IA local.

Quedan sin probar:

- el 503, porque exige cambiar la configuración de la API en el Compose de A;
- el uso con lector de pantalla real;
- la medición del contraste con herramienta;
- el ensayo de la demo sin internet (paso 4 del plan).

## 9. Plan de reversión

Volver a `v0.2.0` (revertir el pull request con git revert). No hay datos que migrar.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson | A | Aprobado | 2026-12-09 | Aprobó el pull request #24 sobre el commit 94c4ef2 |
| Luis Alejandro | B | | | |
| Ronald | C | Solicitante | 2026-12-08 | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-09 |
| Resultado | Unido a develop con el pull request #24 (commit 3c09c00). CI (build-dotnet y build-frontend), validar-rfc y GitGuardian en verde. Probado por C con Docker Compose, informes reales del CLI y Ollama `qwen3:4b` en CPU a 1280, 768 y 360 px: casos C-01 a C-15 correctos, con capturas en `docs/evidencias/rfc010/`. Sin probar: 503, lector de pantalla real, contraste con herramienta y ensayo de la demo sin internet |
| Versión o etiqueta | v1.0.0 (BL-3, pendiente) |
