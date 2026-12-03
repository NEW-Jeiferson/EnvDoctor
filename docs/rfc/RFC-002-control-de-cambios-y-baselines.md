# RFC-002: control de cambios y líneas base

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-002 |
| Solicitante | NEW-Jeiferson (A) |
| Fecha | 2026-12-01 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 1 |
| Rama y pull request | feature/infraestructura hacia develop (pull request #4) |

## 2. Descripción del cambio

Formalizar el control de cambios pedido por el profesor: definir las líneas base del proyecto, exigir que cada pull request tenga su RFC y que el título del pull request empiece con el ID del RFC.

## 3. Justificación

El profesor pidió una línea base y que cada pull request tenga su RFC con el mismo nombre. Hasta ahora el RFC-001 existe, pero nada obliga a que el resto de los cambios sigan la regla, y no hay línea base etiquetada.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción |
|---|---|---|
| Líneas base | docs/baselines.md | Crear |
| Plantilla de pull request | .github/pull_request_template.md | Crear |
| Validación de RFC en pull requests | .github/workflows/validar-rfc.yml | Crear |
| Plan de gestión de la configuración | feature-infraestructura/docs/07-gestion-configuracion.md | Modificar |
| Bitácora de cambios | feature-infraestructura/docs/13-bitacora-cambios.md | Modificar |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Solo proceso y documentación; no cambia el código de la aplicación |
| Cronograma | Sin cambios |
| Otros integrantes | B y C deben titular sus pull requests con su RFC (RFC-003 y RFC-004 sugeridos) y esperar la aceptación de un RFC antes de abrir el siguiente |
| Seguridad | El workflow solo lee el título y los nombres de archivos del pull request; el título llega por variable de entorno, no se interpola en el script |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El workflow rechaza un pull request válido | Media | Bajo | Se puede corregir el título y el check se repite al editarlo |
| B o C abren un pull request sin RFC | Media | Medio | El workflow lo bloquea si se agrega como check obligatorio |
| Los pull requests ya unidos (#2 y #3) no cumplen el formato | Alta | Bajo | Quedan documentados como anteriores a la regla; el RFC-001 los cubre |

## 7. Plan de implementación

1. Subir los cambios a feature/infraestructura.
2. Abrir un pull request hacia develop titulado `RFC-002: control de cambios y líneas base`.
3. Revisión de un compañero y CI en verde.
4. Después de la primera ejecución, agregar `validar-rfc` como check obligatorio en proteger-develop y proteger-main (paso 5 de GUIA_RAMAS.md).

## 8. Plan de pruebas y criterios de aceptación

- Un pull request con título `RFC-NNN: ...` y su archivo en docs/rfc pasa el check.
- Un pull request sin el prefijo falla con un mensaje claro.
- Un pull request con título `RFC-NNN` sin su archivo en docs/rfc falla.
- Un pull request que modifica dos RFC falla.
- El pull request de develop a main solo pasa con título `BL-n: ...`.
- La plantilla aparece al abrir un pull request.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). Los documentos vuelven al estado anterior y se quita el check obligatorio de los rulesets.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| NEW-Jeiferson | A | Solicitante | 2026-12-01 | |
| Luis Alejandro | B | Aprobado | 2026-12-01 | Ve los cambios correctos |
| Ronald | C | Aprobado | 2026-12-01 | Aprobó todo |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-01 |
| Resultado | Unido a develop con el pull request #4. El primer intento del check validar-rfc falló porque el título empezaba con "docs:"; al corregirlo a "RFC-002 ..." pasó |
| Versión o etiqueta | Incluido en BL-1 (v0.1.0) |
