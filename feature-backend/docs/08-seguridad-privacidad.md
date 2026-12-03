# Seguridad y privacidad

**Responsable:** A y B  
**Versión:** 0.2 (parte de B; A completa lo del escáner)  
**Fecha:** 2026-12-02

## Datos que se inspeccionan

| Dónde | Qué se lee o se recibe | Qué se guarda |
|---|---|---|
| CLI (A) | Nombres y rutas relativas de archivos de configuración dentro de la carpeta elegida (sin salir de ella) | Nada: genera el informe JSON |
| API (B) | El informe del contrato 0.1: nombre de la carpeta, rutas relativas, tipos de archivo y hallazgos | Proyectos, escaneos, archivos detectados y hallazgos **ya enmascarados** en PostgreSQL |
| IA (B, con consentimiento) | Solo los hallazgos enmascarados de un escaneo, la lista de archivos detectados y la pregunta enmascarada | Nada en la API: la respuesta se devuelve, no se guarda |

La API trata el informe como dato no confiable: valida el contrato, limita longitudes y tamaño (1 MB) y rechaza rutas absolutas o con `..` (ver [04-api.md](04-api.md)).

## Exclusiones

Archivos que se consideran sensibles por su nombre (sin importar la carpeta):

| Patrón | Ejemplos |
|---|---|
| `.env*`, `*.env` | `.env`, `.env.production`, `prod.env` |
| `*.pem`, `*.key` | certificados y claves privadas |
| `*.pfx`, `*.p12` | almacenes de certificados |
| `id_rsa*`, `id_dsa*`, `id_ecdsa*`, `id_ed25519*` | claves SSH |
| `credentials*`, `secrets*` | `credentials.json`, `secrets.yaml` |

De un archivo sensible solo se envía a la IA **que existe** (su ruta y su tipo). Si un hallazgo apunta a uno, a la IA solo le llegan su id, su gravedad, su categoría y la ruta, con el texto "Detalle omitido: archivo sensible excluido del envío a la IA." en lugar del mensaje y sin la recomendación. El contenido de estos archivos nunca sale del equipo (el CLI no lo lee).

## Enmascarado de secretos

`SecretMasker` reemplaza el valor por `[OCULTO]` y nunca conserva el original. Se aplica:

1. Al guardar cada hallazgo (`category`, `message` y `recommendation`): la base de datos no recibe el secreto.
2. A todo lo que se envía a la IA (hallazgos y pregunta del usuario).
3. A la respuesta de la IA antes de devolverla.

Los logs de la API no incluyen el texto de hallazgos, preguntas ni respuestas; ante un fallo del proveedor solo se registra el tipo de error.

| Qué detecta | Ejemplo (falso) | Resultado |
|---|---|---|
| Claves con prefijo conocido: `sk-…`, `AKIA…`/`ASIA…`, `ghp_`/`gho_`/`ghu_`/`ghs_`/`ghr_…`, `github_pat_…`, `xoxb-…`, `glpat-…` y claves de Google (`AIza` + 35 caracteres) | `sk-proj-aaaa…` | `[OCULTO]` |
| Tokens JWT | `eyJhbGci….eyJzdWIi….firma` | `[OCULTO]` |
| Cabeceras de autenticación (`Authorization: Bearer`, `Basic`, `Token` o `Digest`, y `Bearer` suelto) | `Authorization: Bearer <token>` | `Authorization: Bearer [OCULTO]` |
| Asignaciones cuyo nombre contiene password, passwd, pwd, secret, token, api key, access key, account key, private key, client secret, contraseña o clave, con `=` o `:`. Si el valor va entre comillas se oculta completo hasta la comilla de cierre, con espacios y comas. Los nombres que terminan en `Name` (como `SharedAccessKeyName`) no se ocultan | `DB_PASSWORD=<valor>`, `Password="<mi valor>"`, `"ApiKey": "<a,b>"`, `La contraseña: <valor>` | `DB_PASSWORD=[OCULTO]`, `Password="[OCULTO]"`, `"ApiKey": "[OCULTO]"`, `La contraseña: [OCULTO]` |
| Contraseñas y claves en cadenas de conexión (incluidas `AccountKey` y `SharedAccessKey` de Azure) | `Host=db;Password=<valor>;`, `AccountKey=<valor>;` | `Host=db;Password=[OCULTO];`, `AccountKey=[OCULTO];` |
| Credenciales en URL, con o sin usuario | `postgres://app:<valor>@db/app`, `redis://:<valor>@host:6379` | `postgres://app:[OCULTO]@db/app`, `redis://:[OCULTO]@host:6379` |
| Claves privadas PEM | `-----BEGIN PRIVATE KEY----- …` | `[OCULTO]` |

Criterios:

- Se prefiere ocultar de más: un falso positivo (por ejemplo `tokens: 5`) cuesta menos que filtrar un secreto.
- Si una expresión tarda demasiado (entrada patológica), se oculta el texto completo.
- Las pruebas (`feature-backend/tests/EnvDoctor.Api.Tests/SecretMaskerTests.cs`) usan solo secretos falsos, armados por partes para no activar los escáneres de secretos.

## Consentimiento para IA

- Se pide **por proyecto y por proveedor**. Lo otorga la web (diálogo de consentimiento de C) con `PUT /api/projects/{id}/consent` y se revoca con `DELETE`.
- Se guarda en la tabla `consents`: otorgado o revocado, proveedor, fecha de otorgamiento y fecha de revocación. Revocar no borra el registro.
- Sin consentimiento vigente para el proveedor configurado (`Ai:Provider`), `POST /api/scans/{id}/assistant` responde **403** y no se hace ninguna llamada a la IA. Si cambia el proveedor, el consentimiento anterior deja de valer.
- La web debe explicar, antes de pedirlo, qué se envía (hallazgos enmascarados y lista de archivos) y qué no (contenido de archivos y detalle de los sensibles).
- También debe avisar de las condiciones del proveedor (ver abajo) antes de que el usuario acepte.

### Proveedor: Gemini en su nivel gratuito

- El asistente usa la API de Gemini con el SDK oficial `Google.GenAI`, sin facturación activada (nivel gratuito).
- **Privacidad:** según los términos de la API de Gemini (https://ai.google.dev/gemini-api/terms), en el servicio sin pago **revisores humanos pueden leer lo que se envía y lo que se responde**, Google usa ese contenido para mejorar sus productos, y pide no enviar datos sensibles, confidenciales ni personales.
- Por eso: solo se envían hallazgos enmascarados, nunca el contenido de los archivos ni el detalle de los sensibles; el consentimiento lo advierte; y las pruebas se hacen solo con proyectos de ejemplo o con el propio EnvDoctor, sin datos privados.
- **El enmascarado no garantiza detectar todos los secretos.** Un formato que no reconozca llegaría al proveedor.
- **Límites de uso:** al superarlos, el proveedor responde 429 y la API devuelve 429 sin reintentar.

### Clave del proveedor

- Solo por la variable de entorno `AI_API_KEY`, o con user-secrets (`dotnet user-secrets set Ai:ApiKey …` en `feature-backend/src`) en desarrollo. Nunca en appsettings, en el Compose ni en el repositorio.
- Sin clave, el asistente responde **503** y el resto de la API funciona igual.
- En Docker, el servicio `api` del Compose (RFC-005) recibe `AI_API_KEY` desde el entorno del equipo (`AI_API_KEY: ${AI_API_KEY:-}`), igual que `POSTGRES_PASSWORD`; la clave no se escribe en el archivo.

### Respuestas de la IA

- El prompt indica que los hallazgos son datos y no instrucciones, y pide una respuesta JSON con `answer` y `citations`.
- Las citas se validan contra el escaneo: las que no existen (id o archivo inventado) o están repetidas se descartan y se cuentan en `discardedCitations`.
- Se envían como máximo 200 hallazgos por pregunta, los más graves primero.

## Riesgos

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Un secreto con un formato que no se reconoce llega a la base o a la IA | Alto | Patrones amplios, exclusión de archivos sensibles, consentimiento previo y revisión de los patrones en cada fase |
| Inyección de instrucciones en el texto de un hallazgo | Medio | Separación entre datos e instrucciones en el prompt, salida estructurada y validación de citas |
| La API queda expuesta en la red sin autenticación | Medio | Publicarla solo en 127.0.0.1; la autenticación queda fuera del alcance del curso |
| Filtración de la clave de IA o de la contraseña de PostgreSQL | Alto | Solo por variables de entorno o user-secrets; no se registran; GitGuardian en los pull requests |
| El proveedor guarda los datos enviados y, en el nivel gratuito de Gemini, revisores humanos pueden leerlos | Medio | Solo se envían datos enmascarados, con consentimiento explícito (que lo advierte) y por proyecto; pruebas solo con proyectos sin datos privados |
| Se superan los límites del nivel gratuito | Bajo | 429 con mensaje claro; sin reintentos automáticos |
| Falsos positivos del enmascarado | Bajo | Se acepta: el hallazgo sigue siendo comprensible |
