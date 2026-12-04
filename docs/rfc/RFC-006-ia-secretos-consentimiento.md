# RFC-006: IA, enmascarado de secretos y consentimiento (Fase 2)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-006 |
| Solicitante | Luis Alejandro Bravo Bello (B) |
| Fecha | 2026-12-02 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 2 |
| Rama y pull request | feature/backend hacia develop, [pull request #13](https://github.com/NEW-Jeiferson/EnvDoctor/pull/13) |

## 2. Descripción del cambio

Completar la parte de B en la Fase 2 sobre la API del RFC-003:

- **Proveedor de IA:** interfaz `IAiClient` e implementación `AiClient` para la API de Gemini (nivel gratuito) con el SDK oficial de Google (paquete `Google.GenAI` 2.3.0). Usa `GenerateContentAsync` con instrucciones de sistema y salida JSON con esquema (`answer` y `citations`). Configurable en la sección `Ai` (`Provider` = `gemini`, `Model` = `gemini-3.5-flash-lite`, `BaseUrl`, `MaxTokens`, `TimeoutSeconds`). Los errores 5xx pasajeros del proveedor (por ejemplo 503 por alta demanda) se reintentan hasta 3 veces; el 429 no se reintenta.
- **Modelo elegido:** la guía proponía `gemini-3.8-flash` y, de respaldo, `gemini-3.1-flash-lite`. Los dos aparecen en el nivel gratuito de la cuenta, pero el 2026-12-03 respondían siempre 503 ("high demand"); `gemini-3.5-flash-lite` sí respondía, así que es el valor por defecto. Se cambia con `Ai:Model` sin tocar el código. La clave solo llega por la variable de entorno `AI_API_KEY` (o user-secrets en desarrollo), nunca por appsettings. Sin clave, el asistente responde 503; si el proveedor alcanza el límite de uso, 429; si falla, tarda demasiado o bloquea o corta la respuesta, 502.
- **Enmascarado de secretos (`SecretMasker`):** claves con prefijo conocido (`sk-`, `AKIA`/`ASIA`, `ghp_` y similares, `github_pat_`, `xox?-`, `glpat-` y claves de Google `AIza…`), tokens JWT, cabeceras `Authorization` (`Bearer`, `Basic`…), asignaciones `password=`, `secret=`, `token=`, `api_key=`, `AccountKey=`, `contraseña:`, `clave:` y variantes (los valores entre comillas se ocultan completos hasta la comilla de cierre), contraseñas en cadenas de conexión y en URL (con o sin usuario), y claves privadas PEM. Se aplica al guardar los hallazgos, a todo lo que se envía a la IA y a la respuesta. El valor original nunca se guarda.
- **Exclusiones por defecto (`SensitiveFiles`):** `.env*`, `*.env`, `*.pem`, `*.key`, `*.pfx`, `*.p12`, `id_rsa*` (y otras claves SSH), `credentials*` y `secrets*`. De esos archivos solo se envía a la IA que existen; nunca su contenido ni el detalle de sus hallazgos.
- **Consentimiento:** entidad `ConsentRecord` (uno por proyecto: otorgado o revocado, fechas y proveedor) con la migración `Rfc006ConsentimientoIa`, `ConsentService` y los endpoints `GET`, `PUT` y `DELETE /api/projects/{id}/consent`. Sin consentimiento vigente para el proveedor configurado, el asistente responde 403 y no llama a la IA.
- **Asistente:** `POST /api/scans/{id}/assistant` con `{ question }` (de 3 a 1000 caracteres). Arma el prompt solo con los hallazgos enmascarados de ese escaneo y pide citar sus ids. Devuelve `{ answer, citations: [{ findingId, file }], discardedCitations }` y descarta las citas que no existen en el escaneo.
- **Pruebas:** nuevo proyecto `feature-backend/tests/EnvDoctor.Api.Tests` (xUnit, EF InMemory y WebApplicationFactory, con un cliente de IA falso) agregado a `EnvDoctor.sln`.
- **Documentación:** `feature-backend/docs/04-api.md` y `feature-backend/docs/08-seguridad-privacidad.md`.

## 3. Justificación

El reparto de la Fase 2 asigna a B integrar el proveedor de IA, enmascarar secretos, pedir consentimiento, responder citando los hallazgos, escribir pruebas de la API y del enmascarado, y los documentos 04 y 08. La visión del proyecto exige que no se envíen secretos a la IA y que se pida consentimiento antes de usar un proveedor externo (README y 01-vision-alcance).

El equipo eligió la API de Gemini en su **nivel gratuito** para poder probar el asistente con una IA real sin costo. La primera versión de este RFC usaba Anthropic; se cambió antes de unir el pull request.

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
| Arranque y configuración | feature-backend/src/Program.cs, appsettings.json, EnvDoctor.Api.csproj (paquete Google.GenAI) | Modificar |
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
| Otros integrantes | **C** necesita los endpoints de consentimiento y del asistente para el chat y el diálogo de consentimiento; CORS admite ahora PUT y DELETE. El diálogo de consentimiento debe avisar, antes de aceptar, que en el nivel gratuito de Gemini revisores humanos pueden leer lo enviado, y el chat debe mostrar el 429 (límite de uso). **A** debe pasar `AI_API_KEY` al servicio `api` del Compose como variable de entorno (nunca en el archivo) y revisar con B el documento 08 |
| Seguridad | Los hallazgos se enmascaran antes de guardarse; a la IA solo va lo enmascarado, sin detalle de archivos sensibles y solo con consentimiento. La clave de IA no se escribe en ningún archivo ni en logs. El prompt indica que el texto de los hallazgos es dato, no instrucción, y las citas inventadas se descartan |
| Costos | Sin costo: nivel gratuito de Gemini, sin facturación activada en el proyecto de Google. A cambio hay límites de uso (peticiones por minuto y por día) y las condiciones de privacidad del nivel gratuito. El modelo y el máximo de tokens son configurables |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Un secreto con formato no reconocido llega a la IA | Media | Alto | Patrones amplios (asignaciones con password, secret, token o key), exclusión de archivos sensibles, consentimiento previo y documento 08 con los límites conocidos |
| Falsos positivos del enmascarado (por ejemplo `tokens: 5`) | Media | Bajo | Se prefiere ocultar de más; el hallazgo sigue siendo comprensible |
| Inyección de instrucciones en el texto de un hallazgo | Media | Medio | El prompt separa datos e instrucciones, la salida es JSON estructurado y las citas se validan contra el escaneo |
| El proveedor falla, tarda o está saturado (503) | Media | Bajo | Hasta 3 intentos ante errores 5xx; si siguen, 502 con mensaje claro; tiempo máximo configurable |
| Privacidad del nivel gratuito: En el nivel gratuito de la API de Gemini, según sus términos (https://ai.google.dev/gemini-api/terms), revisores humanos pueden leer lo que se envía y lo que se responde, y Google lo usa para mejorar sus productos; piden no enviar datos sensibles, confidenciales ni personales | Alta | Medio | Solo se envían hallazgos enmascarados, sin contenido de archivos ni detalle de archivos sensibles, y con consentimiento explícito que lo advierte. Se prueba solo con proyectos de ejemplo o con el propio EnvDoctor. El enmascarado no garantiza detectar todos los secretos |
| Límites de uso del nivel gratuito (error 429) | Media | Bajo | La API responde 429 con un mensaje claro, sin reintentos automáticos; la web lo muestra |
| El modelo configurado no está disponible en el nivel gratuito | Baja | Bajo | Se cambia `Ai:Model` (por ejemplo `gemini-3.8-flash` cuando baje la demanda) sin tocar el código y se anota aquí |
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
- Pruebas del cliente de Gemini contra un servidor HTTP local que imita a la API: envía instrucciones y esquema y lee la respuesta JSON; un 429 se convierte en 429 (sin reintentos); otros errores, una respuesta bloqueada, cortada o vacía y el tiempo de espera agotado dan 502; la cancelación del cliente se propaga.
- Prueba real con PostgreSQL 18 y Gemini (nivel gratuito): migraciones aplicadas y tablas `projects`, `scans`, `scanned_files`, `findings` y `consents`; un informe real del CLI y otro de prueba escrito a mano con un secreto falso; el secreto queda `[OCULTO]` en `findings`; el asistente responde 403 sin consentimiento, 200 con una respuesta de Gemini en español con citas que existen, 403 al revocar y 503 sin `AI_API_KEY`; los datos siguen tras reiniciar la API. El resultado (modelo, fecha) se anota en el pull request y en el cierre.
- La migración `Rfc006ConsentimientoIa` se aplica a PostgreSQL 18 y los endpoints de consentimiento y asistente responden como se documenta en 04-api.md.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). Si la migración ya se aplicó, ejecutar desde `feature-backend` `dotnet tool run dotnet-ef database update InicialRfc003 --project src` para quitar la tabla `consents`. Sin `AI_API_KEY`, el asistente queda desactivado (503) sin afectar al resto de la API. Para dejar de usar Gemini basta con quitar `AI_API_KEY`; la clave se borra en Google AI Studio.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson | A | Aprobado | 2026-12-03 | Aprobó el pull request #13 y verificó la prueba real |
| Luis Alejandro | B | Solicitante | 2026-12-02 | |
| | C | | | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-03 |
| Resultado | Unido a develop con el pull request #13. CI (build-dotnet y build-frontend) y validar-rfc en verde; GitGuardian: dos falsos positivos (secretos falsos de las pruebas) marcados por A. Prueba real el 2026-12-03 con Docker Compose, PostgreSQL 18 y Gemini `gemini-3.5-flash-lite` (nivel gratuito): migraciones aplicadas, informe real del CLI guardado, asistente con 403 sin consentimiento, 200 con citas válidas y 403 al revocar; sin la clave ni la contraseña en logs ni evidencias. A probó 60bc69e el 2026-12-03 con PostgreSQL 18, un reporte real del CLI y su propia clave de Gemini: 403 sin consentimiento, respuesta con citas NET001 y DOCK001 (0 descartadas) y 403 al revocar. |
| Versión o etiqueta | |
