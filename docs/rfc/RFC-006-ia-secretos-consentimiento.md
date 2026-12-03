# RFC-006: IA, enmascarado de secretos y consentimiento (Fase 2)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-006 |
| Solicitante | Luis Alejandro Bravo Bello (B) |
| Fecha | 2026-12-02 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | En revisión |
| Fase | 2 |
| Rama y pull request | feature/backend hacia develop |

## 2. Descripción del cambio

Completar la parte de B en la Fase 2 sobre la API del RFC-003:

- **Proveedor de IA:** interfaz `IAiClient` e implementación `AiClient` con el SDK oficial de Anthropic (paquete `Anthropic`). Configurable en la sección `Ai` (`Provider`, `Model`, `BaseUrl`, `Effort`, `MaxTokens`, `TimeoutSeconds`). La clave solo llega por la variable de entorno `AI_API_KEY` (o user-secrets en desarrollo), nunca por appsettings. Sin clave, el asistente responde 503.
- **Enmascarado de secretos (`SecretMasker`):** claves con prefijo conocido (`sk-`, `AKIA`/`ASIA`, `ghp_` y similares, `github_pat_`, `xox?-`, `glpat-` y claves de Google `AIza…`), tokens JWT, cabeceras `Authorization` (`Bearer`, `Basic`…), asignaciones `password=`, `secret=`, `token=`, `api_key=`, `AccountKey=`, `contraseña:`, `clave:` y variantes (los valores entre comillas se ocultan completos hasta la comilla de cierre), contraseñas en cadenas de conexión y en URL (con o sin usuario), y claves privadas PEM. Se aplica al guardar los hallazgos, a todo lo que se envía a la IA y a la respuesta. El valor original nunca se guarda.
- **Exclusiones por defecto (`SensitiveFiles`):** `.env*`, `*.env`, `*.pem`, `*.key`, `*.pfx`, `*.p12`, `id_rsa*` (y otras claves SSH), `credentials*` y `secrets*`. De esos archivos solo se envía a la IA que existen; nunca su contenido ni el detalle de sus hallazgos.
- **Consentimiento:** entidad `ConsentRecord` (uno por proyecto: otorgado o revocado, fechas y proveedor) con la migración `Rfc006ConsentimientoIa`, `ConsentService` y los endpoints `GET`, `PUT` y `DELETE /api/projects/{id}/consent`. Sin consentimiento vigente para el proveedor configurado, el asistente responde 403 y no llama a la IA.
- **Asistente:** `POST /api/scans/{id}/assistant` con `{ question }` (de 3 a 1000 caracteres). Arma el prompt solo con los hallazgos enmascarados de ese escaneo y pide citar sus ids. Devuelve `{ answer, citations: [{ findingId, file }], discardedCitations }` y descarta las citas que no existen en el escaneo.
- **Pruebas:** nuevo proyecto `feature-backend/tests/EnvDoctor.Api.Tests` (xUnit, EF InMemory y WebApplicationFactory, con un cliente de IA falso) agregado a `EnvDoctor.sln`.
- **Documentación:** `feature-backend/docs/04-api.md` y `feature-backend/docs/08-seguridad-privacidad.md`.

## 3. Justificación

El reparto de la Fase 2 asigna a B integrar el proveedor de IA, enmascarar secretos, pedir consentimiento, responder citando los hallazgos, escribir pruebas de la API y del enmascarado, y los documentos 04 y 08. La visión del proyecto exige que no se envíen secretos a la IA y que se pida consentimiento antes de usar un proveedor externo (README y 01-vision-alcance).

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Cliente de IA | feature-backend/src/Ai (IAiClient.cs, AiOptions.cs, AiClient.cs) | Crear y modificar |
| Enmascarado y exclusiones | feature-backend/src/Security (SecretMasker.cs, SensitiveFiles.cs) | Crear y modificar |
| Consentimiento | feature-backend/src/Data/Entities/ConsentRecord.cs, Data/Entities/Project.cs, Data/AppDbContext.cs, Services/ConsentService.cs | Crear y modificar |
| Migración | feature-backend/src/Data/Migrations (Rfc006ConsentimientoIa y AppDbContextModelSnapshot.cs) | Crear y modificar |
| Asistente | feature-backend/src/Services/AssistantService.cs, Controllers/AssistantController.cs, Contracts/AssistantContracts.cs | Crear y modificar |
| Endpoints de consentimiento | feature-backend/src/Controllers/ProjectsController.cs | Modificar |
| Enmascarado al guardar | feature-backend/src/Services/ScanService.cs | Modificar |
| Arranque y configuración | feature-backend/src/Program.cs, appsettings.json, EnvDoctor.Api.csproj (paquete Anthropic) | Modificar |
| Pruebas | feature-backend/tests/EnvDoctor.Api.Tests | Crear |
| Solución | EnvDoctor.sln | Modificar (agregar el proyecto de pruebas) |
| Documentación de la API | feature-backend/docs/04-api.md | Modificar |
| Seguridad y privacidad | feature-backend/docs/08-seguridad-privacidad.md | Modificar |
| Arquitectura | feature-backend/docs/02-arquitectura.md | Modificar (consentimiento y asistente) |
| Este RFC | docs/rfc/RFC-006-ia-secretos-consentimiento.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Fase 2 de B. No cambia el contrato del informe (sigue en 0.1): el enmascarado es interno a la API |
| Cronograma | Sin cambios |
| Otros integrantes | **C** necesita los endpoints de consentimiento y del asistente para el chat y el diálogo de consentimiento; CORS admite ahora PUT y DELETE. **A** debe pasar `AI_API_KEY` al servicio `api` del Compose como variable de entorno (nunca en el archivo) y revisar con B el documento 08 |
| Seguridad | Los hallazgos se enmascaran antes de guardarse; a la IA solo va lo enmascarado, sin detalle de archivos sensibles y solo con consentimiento. La clave de IA no se escribe en ningún archivo ni en logs. El prompt indica que el texto de los hallazgos es dato, no instrucción, y las citas inventadas se descartan |
| Costos | Cada pregunta al asistente consume tokens del proveedor. El modelo, el esfuerzo y el máximo de tokens son configurables |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Un secreto con formato no reconocido llega a la IA | Media | Alto | Patrones amplios (asignaciones con password, secret, token o key), exclusión de archivos sensibles, consentimiento previo y documento 08 con los límites conocidos |
| Falsos positivos del enmascarado (por ejemplo `tokens: 5`) | Media | Bajo | Se prefiere ocultar de más; el hallazgo sigue siendo comprensible |
| Inyección de instrucciones en el texto de un hallazgo | Media | Medio | El prompt separa datos e instrucciones, la salida es JSON estructurado y las citas se validan contra el escaneo |
| El proveedor falla o tarda | Media | Bajo | 502 con mensaje claro; tiempo máximo configurable |
| Se filtra la clave de IA | Baja | Alto | Solo por variable de entorno o user-secrets; no se registra; appsettings no tiene campo con valor |

## 7. Plan de implementación

1. Unir a develop el cierre del RFC-003 (`RFC-003: cierre y aprobaciones`).
2. Implementar en feature/backend lo descrito en la sección 2, con su migración y sus pruebas.
3. Compilar en Release, ejecutar las pruebas y probar la migración contra PostgreSQL 18.
4. Revisión previa de A (Jeiferson) antes de abrir el pull request `RFC-006: agrega la IA, el enmascarado de secretos y el consentimiento` hacia develop.

## 8. Plan de pruebas y criterios de aceptación

- `dotnet build EnvDoctor.sln --configuration Release` sin errores ni advertencias, y `dotnet test EnvDoctor.sln` en verde (CI build-dotnet).
- Pruebas del enmascarado con secretos falsos: claves con prefijo (incluidas las de Google), JWT, cabeceras `Authorization` (Bearer y Basic), asignaciones, valores entre comillas con espacios o comas (se ocultan completos), `contraseña:` y `clave:`, cadenas de conexión (incluidas `AccountKey` y `SharedAccessKey` de Azure), URL con y sin usuario (`redis://:<clave>@host`) y PEM; el texto sin secretos y lo ya oculto no cambian. Exclusión de archivos `*.env` (por ejemplo `prod.env`).
- Pruebas de la API: validación del contrato 0.1, secretos enmascarados al guardar, 403 sin consentimiento (sin llamar a la IA), consentimiento otorgado y revocado, 503 sin clave, 502 si el proveedor falla, citas inventadas descartadas y prompt sin secretos ni detalle de archivos sensibles.
- Prueba del cliente de IA contra un servidor local que no responde: el tiempo de espera agotado se convierte en error del proveedor (502) y la cancelación del cliente se propaga.
- La migración `Rfc006ConsentimientoIa` se aplica a PostgreSQL 18 y los endpoints de consentimiento y asistente responden como se documenta en 04-api.md.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). Si la migración ya se aplicó, ejecutar desde `feature-backend` `dotnet tool run dotnet-ef database update InicialRfc003 --project src` para quitar la tabla `consents`. Sin `AI_API_KEY`, el asistente queda desactivado (503) sin afectar al resto de la API.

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
| Versión o etiqueta | |
