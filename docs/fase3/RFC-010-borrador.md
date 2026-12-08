# RFC-010: interfaz final, aviso de IA local y guion de la demostración (Fase 3)

<!-- Copiar a docs/rfc/RFC-010-interfaz-final-demo.md en la rama feature/frontend y completar lo marcado con TODO. Un solo RFC por pull request. -->

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-010 |
| Solicitante | TODO nombre (C) |
| Fecha | TODO AAAA-MM-DD |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Borrador |
| Fase | 3 |
| Rama y pull request | feature/frontend hacia develop (TODO número) |

## 2. Descripción del cambio

- **Consentimiento:** se reemplaza el aviso del nivel gratuito de Gemini por uno que explica que el asistente usa un modelo local; se mantienen la casilla de confirmación, cancelar y revocar.
- **Chat:** estado de espera ("el modelo local está pensando"), botón bloqueado mientras responde y `aria-live` para las respuestas.
- **Errores:** 503 (IA local no disponible o modelo sin descargar) y 502 (la IA local no respondió); se elimina el mensaje de límite de uso (429).
- **Diseño adaptable:** pruebas y ajustes a 360, 768 y 1280 px; tabla con desplazamiento horizontal; botones táctiles; foco visible; diálogo con Esc.
- **Documentación:** manual de usuario (doc 10), guion de la demostración (doc 12) y parte de C del doc 09.
- Sin `innerHTML` ni `localStorage` (se mantiene la regla del RFC-007).

## 3. Justificación

El proyecto debe funcionar totalmente en local por decisión del profesor. La interfaz tiene que decir la verdad sobre a dónde van los datos, tolerar respuestas lentas y verse bien en cualquier pantalla. La demostración necesita un guion ensayado.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Diálogo de consentimiento | feature-frontend/src/components/ConsentDialog.ts | Modificar |
| Chat | feature-frontend/src/components/ChatPanel.ts | Modificar |
| Cliente de la API (mensajes de error) | feature-frontend/src/api/ApiClient.ts | Modificar |
| Estilos | feature-frontend/styles.css | Modificar |
| Página | feature-frontend/index.html | Modificar |
| Manual de usuario | feature-frontend/docs/10-manual-usuario.md | Modificar |
| Guion de la demostración | docs/12-guion-demo.md | Modificar |
| Plan de pruebas | docs/09-plan-pruebas.md (parte de C) | Modificar |
| Este RFC | docs/rfc/RFC-010-interfaz-final-demo.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Solo la interfaz y su documentación |
| Cronograma | TODO |
| Otros integrantes | Depende de los códigos de error de B (502 y 503) y del Compose de A |
| Seguridad | Se mantiene `textContent`; el texto del consentimiento debe coincidir con el doc 08 de B |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Respuesta del modelo muy lenta y el usuario cree que se colgó | Alta | Medio | Estado de espera visible y botón bloqueado |
| Texto del consentimiento distinto al doc 08 | Baja | Medio | Revisarlo con B |
| TODO | | | |

## 7. Plan de implementación

1. Actualizar consentimiento, chat y mensajes de error.
2. Ajustar estilos y probar en tres anchos.
3. Actualizar manual y guion de la demostración.
4. Ensayar la demo completa con el Compose, también sin internet.

## 8. Plan de pruebas y criterios de aceptación

- `tsc` estricto sin errores; CI en verde.
- Informe, historial, consentimiento y chat funcionan contra la API real a 360, 768 y 1280 px sin desbordes.
- Los errores 502 y 503 muestran el mensaje nuevo.
- El diálogo se cierra con Esc y se navega con teclado.
- Capturas como evidencia en `docs/09-plan-pruebas.md`.

## 9. Plan de reversión

Volver a `v0.2.0`. No hay datos que migrar.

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
