# RFC-007: informe por gravedad, chat, historial y consentimiento en la web (Fase 2)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-007 |
| Solicitante | Ronald (C) |
| Fecha | 2026-12-03 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 2 |
| Rama y pull request | feature/frontend hacia develop, [pull request #17](https://github.com/NEW-Jeiferson/EnvDoctor/pull/17) |

## 2. Descripción del cambio

Convertir la maqueta del RFC-004 en una web funcional que consume la API real de B (`feature-backend/docs/04-api.md`), sin datos de demostración:

- **Cliente de la API** (`src/api/ApiClient.ts`) con `fetch`. La URL base se deduce del host de la página (`http://127.0.0.1:5080` cuando la web está en `http://127.0.0.1:8080`) y puede cambiarse con la etiqueta `<meta name="envdoctor-api">`. Los errores ProblemDetails se convierten en mensajes claros para el usuario.
- **Historial** (`ScanHistory`): `GET /api/projects` y `GET /api/scans`, con filtro por proyecto, paginación ("Cargar más") y conteo por gravedad de cada informe.
- **Informe** (`ReportView`, `FindingList`): `GET /api/scans/{id}`. Resumen, hallazgos agrupados por gravedad (error → warning → info) con ícono, texto y color, qué se detectó, dónde (archivo) y cómo resolverlo, y la tabla de archivos detectados. Los valores enmascarados (`[OCULTO]`) se muestran tal como llegan.
- **Consentimiento** (`ConsentDialog`): `GET`, `PUT` y `DELETE /api/projects/{id}/consent`. Antes de aceptar, un diálogo explica qué se envía (hallazgos enmascarados, lista de archivos detectados y la pregunta) y qué no (contenido de archivos ni detalle de los sensibles), y **avisa que en el nivel gratuito de Gemini revisores humanos pueden leer lo que se envía y lo que se responde, y que no se deben enviar datos sensibles**. Aceptar exige marcar una casilla de confirmación; se puede cancelar y revocar.
- **Chat** (`ChatPanel`): `POST /api/scans/{id}/assistant` con preguntas de 3 a 1000 caracteres. Cada respuesta muestra las citas (código del hallazgo y archivo) que la originaron. Mensajes claros para 403 (sin consentimiento), 429 (límite de uso: esperar y reintentar), 502 (falló la IA) y 503 (sin clave de IA), además de 400, 404 y API no disponible.
- **Seguridad en la interfaz:** todo el contenido del informe, del historial y del chat se inserta con `textContent` (función auxiliar `h` en `src/components/dom.ts`); no se usa `innerHTML`. No se usa `localStorage`; la conversación vive solo en memoria.
- **Imagen Docker:** el `Dockerfile` pasa a ser de dos etapas (compila TypeScript con Node 26 y sirve `index.html`, `styles.css` y `dist/` con nginx) y se agrega `nginx.conf` con `charset utf-8` para que los acentos se vean bien.
- **Manual de usuario** (`feature-frontend/docs/10-manual-usuario.md`) actualizado.
- Se elimina el informe de ejemplo `src/data/sampleReport.ts` del RFC-004.

## 3. Justificación

Es la tarea de C en la Fase 2 (RFC-007 reservado en el reparto). La API de B (RFC-003 y RFC-006) y las comprobaciones de A (RFC-005) ya están en `develop`; falta la interfaz que permita leer el informe, ver el historial y usar el asistente. El consentimiento previo y el aviso del nivel gratuito de Gemini son requisitos de seguridad y privacidad del proyecto (`feature-backend/docs/08-seguridad-privacidad.md`).

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Página | feature-frontend/index.html | Modificar |
| Estilos | feature-frontend/styles.css | Modificar |
| Imagen Docker de la web | feature-frontend/Dockerfile | Modificar (coordinado con A) |
| Configuración de TypeScript | feature-frontend/tsconfig.json | Modificar (agrega `dom.iterable` a `lib`) |
| Configuración de nginx | feature-frontend/nginx.conf | Crear |
| Exclusiones del contexto Docker | feature-frontend/.dockerignore | Crear |
| Cliente de la API | feature-frontend/src/api/ApiClient.ts | Modificar |
| Tipos del contrato y de la API | feature-frontend/src/types/report.ts | Modificar |
| Componentes | feature-frontend/src/components/ (ReportView, FindingList, ChatPanel, ConsentDialog, ScanHistory) | Modificar |
| Utilidades de DOM y fechas | feature-frontend/src/components/dom.ts | Crear |
| Punto de entrada | feature-frontend/src/main.ts | Crear |
| Informe de ejemplo | feature-frontend/src/data/sampleReport.ts | Eliminar |
| Manual de usuario | feature-frontend/docs/10-manual-usuario.md | Modificar |
| Este RFC | docs/rfc/RFC-007-informe-chat-historial.md | Crear |

No se modifican `EnvDoctor.sln`, `.github/`, el `docker-compose.yml` ni las carpetas de A y B.

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Fase 2: informe, historial, consentimiento y chat contra la API real. La web no analiza proyectos: el análisis lo hace el CLI de A y su informe se envía a la API (`POST /api/scans`) |
| Cronograma | Sin cambios; cierra la parte de C de la Fase 2 (BL-2) |
| Otros integrantes | **A:** el `Dockerfile` de la web (de A) pasa a compilar TypeScript en una etapa con `node:26-alpine` y a copiar `dist/`; el servicio `web` del Compose no cambia. **B:** se usa CORS desde `http://127.0.0.1:8080` y `http://localhost:8080` y el formato de errores ProblemDetails tal como están documentados; no requiere cambios en la API |
| Seguridad | Todo el texto que viene de la API se inserta con `textContent`. Sin `localStorage` ni cookies. La clave de IA nunca pasa por la web. El consentimiento es explícito, por proyecto, revocable, y advierte de las condiciones del nivel gratuito de Gemini antes de aceptar |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Inyección de HTML o JavaScript desde el texto de un hallazgo o de la IA (XSS) | Media | Alto | Solo `textContent` y `setAttribute` con valores controlados; sin `innerHTML` |
| El usuario acepta el consentimiento sin leerlo | Media | Medio | Diálogo modal con el aviso de Gemini y casilla de confirmación obligatoria antes de aceptar |
| La API no está iniciada o no permite el origen (CORS) | Media | Medio | Mensaje claro "No se pudo conectar con la API" con la URL usada; la URL se puede cambiar con `<meta name="envdoctor-api">` |
| Acentos mal mostrados | Baja | Bajo | Archivos en UTF-8, `<meta charset="utf-8">` y `charset utf-8` en nginx también para `.js` y `.css` |
| La imagen Docker no compila TypeScript | Baja | Medio | Misma versión que el CI (`typescript@5`, modo `strict`); probar `docker compose up --build` antes del PR |
| Se supera la cuota gratuita de Gemini durante las pruebas | Media | Bajo | Mensaje de 429 que pide esperar y reintentar; sin reintentos automáticos |

## 7. Plan de implementación

1. Unir `origin/develop` en `feature/frontend`.
2. Ampliar los tipos y escribir `ApiClient` con el manejo de errores.
3. Implementar `ScanHistory`, `ReportView`, `FindingList`, `ConsentDialog`, `ChatPanel` y `main.ts`.
4. Reemplazar la maqueta estática de `index.html` por la estructura que llenan los componentes y ajustar `styles.css`.
5. Cambiar el `Dockerfile` a dos etapas y agregar `nginx.conf` y `.dockerignore`.
6. Actualizar el manual de usuario.
7. Compilar, probar con el Compose y un informe real del CLI, y abrir el pull request `RFC-007: ...` hacia develop.

## 8. Plan de pruebas y criterios de aceptación

- `npx -p typescript@5 tsc --noEmit -p feature-frontend/tsconfig.json` (desde la raíz, como el CI) sin errores.
- `docker compose -f feature-infraestructura/docker/docker-compose.yml up --build` construye la web y la API; la web abre en `http://127.0.0.1:8080` sin errores en la consola.
- Con un informe real del CLI enviado a `POST /api/scans`:
  - El historial lista el informe con sus conteos y se puede filtrar por proyecto.
  - El informe muestra los hallazgos agrupados por gravedad con ícono y texto, el archivo, la recomendación y la lista de archivos.
  - Los acentos se ven correctamente.
- Consentimiento: el diálogo muestra el aviso de Gemini; "Acepto" está inactivo hasta marcar la casilla; "Cancelar" no cambia nada; aceptar y revocar actualizan el estado.
- Chat:
  - Sin consentimiento muestra el mensaje de 403.
  - Con consentimiento devuelve una respuesta real de Gemini con sus citas.
  - Preguntas de menos de 3 o más de 1000 caracteres no se envían.
  - Sin `AI_API_KEY` muestra el mensaje de 503.
- Con la API detenida, la web muestra que no se pudo conectar.
- En el código no hay `innerHTML` ni `localStorage` (`git grep` en `feature-frontend/src`).
- `git status` solo muestra `feature-frontend/` y este RFC; no hay `dist/`, `node_modules/` ni claves.

En el pull request se anota qué se probó realmente y qué no.

### Resultados de las pruebas

| Prueba | Resultado | Quién | Commit |
|---|---|---|---|
| `tsc --noEmit` en modo `strict` (como el CI) | Sin errores | Ronald (C) | a2271ff y la corrección |
| Sin `innerHTML` ni `localStorage` en `feature-frontend/src` | Correcto | Ronald (C) | a2271ff |
| `docker compose up --build` construye la web y la API | Correcto | Jeiferson (A) | a2271ff |
| Historial, filtro por proyecto e informe con un informe real del CLI | Correcto | Jeiferson (A) | a2271ff |
| El consentimiento muestra el aviso de Gemini | Correcto | Jeiferson (A) | a2271ff |
| Chat con respuesta real de Gemini y citas (NET001 y DOCK001) | Correcto | Jeiferson (A) | a2271ff |
| Sin `AI_API_KEY`: mensaje de 503 | Correcto | Jeiferson (A) | a2271ff |
| API detenida: mensaje de conexión | Correcto | Jeiferson (A) | a2271ff |

Observaciones de la revisión de Jeiferson (A), corregidas en este mismo pull request:

1. En "Archivos detectados" la columna Tipo se cortaba con rutas largas. Ahora la ruta se parte en varias líneas y el tipo no se corta.
2. Con la API detenida, al pulsar "Actualizar" quedaba visible "Cargar más" porque `ScanHistory` vaciaba la lista pero no ponía el total en 0. Ahora el total se reinicia al recargar y al fallar.

Estas dos correcciones (commit 8d86034) se verificaron en el navegador con una API simulada, no en Docker.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). La web vuelve a la maqueta estática del RFC-004 y el `Dockerfile` a copiar solo `index.html` y `styles.css`. No hay datos ni migraciones que deshacer; el consentimiento queda guardado en la API de B y se puede revocar con `DELETE /api/projects/{id}/consent`.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson | A | Aprobado | 2026-12-04 | Aprobó el pull request #17 sobre el commit 8d86034, después de probar a2271ff y pedir las dos correcciones |
| Luis Alejandro | B | | | |
| Ronald | C | Solicitante | 2026-12-03 | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-04 |
| Resultado | Unido a develop con el pull request #17 (commit 1339af1). CI (build-dotnet y build-frontend), validar-rfc y GitGuardian en verde. A probó a2271ff con Docker Compose, un informe real del CLI y su propia clave de Gemini: historial, filtro, informe, aviso de Gemini en el consentimiento, respuesta real con citas NET001 y DOCK001, 503 sin clave y mensaje de conexión con la API detenida. Las dos correcciones de la revisión (columna Tipo y botón "Cargar más") se verificaron en el navegador con una API simulada, no en Docker |
| Versión o etiqueta | v0.2.0 (pendiente) |
