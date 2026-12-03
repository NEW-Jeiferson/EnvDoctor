# RFC-004: maqueta de la web y configuración de TypeScript (Fase 1)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-004 |
| Solicitante | Ronald (C) |
| Fecha | 2026-12-03 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 1 |
| Rama y pull request | feature/frontend hacia develop, PR #8 |

## 2. Descripción del cambio

Dejar lista la base del frontend en `feature-frontend/`:

- **Maqueta estática** en `index.html` y `styles.css` con las pantallas principales, usando datos de ejemplo del contrato del informe 0.1:
  - Encabezado y selección del proyecto a analizar, con botones Analizar y Cancelar (inactivos en la maqueta).
  - Resumen del informe: proyecto, fecha del análisis, versión del contrato y conteo por gravedad.
  - Lista de archivos detectados (`files[]`).
  - Hallazgos agrupados por gravedad en el orden `error`, `warning`, `info`, con código de regla, categoría, mensaje, archivo y recomendación.
  - Diálogo de consentimiento con la lista de datos que se enviarían al proveedor de IA y la opción de cancelar.
  - Espacio para el chat con el asistente y para el historial de informes (se implementan en el RFC-007).
- **Configuración de TypeScript** (`tsconfig.json`, modo `strict`, `rootDir` `src`, `outDir` `dist`) y `.gitignore` local con `dist/`.
- **Tipos del contrato 0.1** en `src/types/report.ts`, un informe de ejemplo en `src/data/sampleReport.ts` y la función `groupBySeverity` en `FindingList.ts`, que ordena los hallazgos como los muestra la maqueta. El resto de componentes y `ApiClient` siguen como esqueletos hasta el RFC-007.

Cómo se muestra el informe (propuesta de C para acordar con A y B, basada en el contrato 0.1):

| Elemento | Presentación |
|---|---|
| Gravedad | Grupos en orden error → warning → info. Cada hallazgo lleva ícono, etiqueta de texto ("Error", "Advertencia", "Información") y color; la gravedad no depende solo del color |
| Hallazgo | `id` y `category` como etiquetas, `message` como texto principal, `file` como ruta (o "Sin archivo asociado" si es null), `recommendation` en un bloque "Cómo resolverlo" (se omite si es null) |
| Archivos | Tabla con `path` y `type` |
| Resumen | `projectName`, `generatedAt` en hora local, `schemaVersion` y totales por gravedad |

## 3. Justificación

Es la tarea de C en la Fase 1 del reparto oficial. Sin la maqueta no se puede acordar cómo se muestra el informe, y sin `tsconfig.json` el CI compila los `.ts` sueltos en lugar de una configuración del proyecto. Además, deja preparadas desde el diseño la pantalla de consentimiento y la opción de cancelar, que son requisitos de seguridad del proyecto.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Maqueta HTML | feature-frontend/index.html | Modificar |
| Estilos | feature-frontend/styles.css | Modificar |
| Configuración de TypeScript | feature-frontend/tsconfig.json | Crear |
| Exclusión de compilados | feature-frontend/.gitignore | Crear |
| Tipos del contrato 0.1 | feature-frontend/src/types/report.ts | Crear |
| Informe de ejemplo | feature-frontend/src/data/sampleReport.ts | Crear |
| Agrupación por gravedad | feature-frontend/src/components/FindingList.ts | Modificar |
| Este RFC | docs/rfc/RFC-004-maqueta-y-typescript.md | Crear |

No se modifican `EnvDoctor.sln`, `.github/`, el `Dockerfile` ni archivos de otros integrantes.

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Fase 1: maqueta y TypeScript. No consume la API ni carga JavaScript en la página; eso es el RFC-007 (Fase 2) |
| Cronograma | Sin cambios; es la última pieza de C para cerrar BL-1 |
| Otros integrantes | **A:** el `Dockerfile` actual copia solo `index.html` y `styles.css`, que es suficiente para esta maqueta. Cuando la página cargue JavaScript (RFC-007) habrá que copiar `dist/`. El job `build-frontend` del CI empezará a usar `feature-frontend/tsconfig.json`. **A y B:** revisar la propuesta de presentación del informe de la sección 2 |
| Seguridad | La maqueta no ejecuta código ni guarda datos. Se fija la regla para la Fase 2: el contenido del informe y del chat se muestra con `textContent`, nunca con `innerHTML`, y no se guarda nada sensible en `localStorage` |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Error de tipos que haga fallar el CI | Baja | Medio | Compilar localmente con `npx -p typescript@5 tsc -p tsconfig.json` antes del PR |
| Subir `dist/` o `node_modules/` | Baja | Bajo | `.gitignore` local con `dist/`; `node_modules/` ya está en el `.gitignore` raíz; `git add` con rutas explícitas |
| Que A o B pidan otra presentación del informe | Media | Bajo | Es una maqueta estática; se ajusta en este PR o en el RFC-007 sin tocar el contrato |

## 7. Plan de implementación

1. Unir `origin/develop` en `feature/frontend`.
2. Crear `tsconfig.json` y `.gitignore` en `feature-frontend/`.
3. Crear los tipos del contrato, el informe de ejemplo y `groupBySeverity`.
4. Escribir la maqueta en `index.html` y `styles.css`.
5. Compilar, revisar la página en el navegador y en la imagen Docker.
6. Abrir el pull request `RFC-004: agrega la maqueta y configura TypeScript` hacia develop.

## 8. Plan de pruebas y criterios de aceptación

- `npx -p typescript@5 tsc -p tsconfig.json` (desde `feature-frontend`) compila sin errores en modo `strict`.
- `npx -p typescript@5 tsc --noEmit -p feature-frontend/tsconfig.json` (desde la raíz, igual que el CI) termina sin errores.
- `index.html` abre en el navegador sin errores en la consola y se ve correctamente en escritorio y en un ancho de 375 px.
- La imagen Docker del frontend sirve la maqueta en `http://127.0.0.1:8080`.
- Cada hallazgo muestra su gravedad con ícono y texto, no solo con color.
- `git status` solo muestra `feature-frontend/` y este RFC; no hay `dist/` ni `node_modules/`.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). Los archivos vuelven a su estado vacío anterior; no hay datos ni migraciones que deshacer.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson | A | Aprobado | 2026-12-03 | Revisado en el PR #8 |
| Luis Alejandro | B | Aprobado | 2026-12-03 | Revisado en el cierre, PR #9 |
| Ronald | C | Solicitante | 2026-12-03 | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-03 |
| Resultado | Unido a develop con el PR #8. Cierre hecho por Ronald desde el equipo de Jeiferson porque el suyo está en el técnico |
| Versión o etiqueta | v0.1.0 (pendiente) |
