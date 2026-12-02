# RFC-003: API, modelo de datos y endpoints de informes (Fase 1)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-003 |
| Solicitante | Luis Alejandro Bravo Bello (B) |
| Fecha | 2026-12-02 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 1 |
| Rama y pull request | feature/backend hacia develop, [pull request #5](https://github.com/NEW-Jeiferson/EnvDoctor/pull/5) |

## 2. Descripción del cambio

Crear la API del backend (ASP.NET Core, .NET 10) en `feature-backend/src` con:

- Modelo de datos en PostgreSQL 18 con Entity Framework Core 10 y Npgsql: `Project`, `ScanRecord`, `ScannedFile` y `FindingRecord`, con índices y borrado en cascada.
- Migración inicial `InicialRfc003` en `feature-backend/src/Data/Migrations`, generada con `dotnet-ef` como herramienta local (manifiesto en `feature-backend/dotnet-tools.json`).
- DTOs que reflejan el contrato del informe 0.1 y validación de entrada (errores 400 con ProblemDetails).
- Endpoints: `POST /api/scans`, `GET /api/scans`, `GET /api/scans/{id}`, `GET /api/projects` y `GET /health`.
- CORS para la web (`http://127.0.0.1:8080` y `http://localhost:8080`), configurable en `Cors:AllowedOrigins`.
- Clases de la Fase 2 (asistente, consentimiento, cliente de IA y enmascarado de secretos) solo como esqueletos que compilan; se implementan en el RFC-006.
- Aceptación por B del contrato del informe 0.1 y documento de arquitectura.

## 3. Justificación

El CLI de A ya produce el informe JSON y la web de C necesita una API para guardarlo y consultarlo. Sin este cambio no hay persistencia ni historial, y la Fase 1 no se puede cerrar (BL-1). Acordar el contrato 0.1 desde el backend fija el formato que comparten los tres integrantes.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Proyecto de la API (código, migración, configuración y manifiesto de herramientas) | feature-backend/src y feature-backend/dotnet-tools.json | Crear |
| Solución | EnvDoctor.sln | Modificar (agregar EnvDoctor.Api y quitar los .cs sueltos del backend como elementos de solución) |
| Documento de arquitectura | feature-backend/docs/02-arquitectura.md | Modificar |
| Contrato del informe | docs/03-contrato-informe.md | Modificar (solo la línea de estado) |
| Este RFC | docs/rfc/RFC-003-api-y-datos.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Corresponde a la Fase 1: guardar y consultar informes. No incluye la IA, el consentimiento ni el enmascarado (Fase 2, RFC-006) ni autenticación |
| Cronograma | Sin cambios; desbloquea el trabajo de C con datos reales |
| Otros integrantes | **C** necesita la URL de la API (`http://localhost:5080` en desarrollo), los endpoints de este RFC y CORS para `http://127.0.0.1:8080`. **A** necesita agregar un Dockerfile para la API y el servicio `api` en `feature-infraestructura/docker/docker-compose.yml` (variables `ConnectionStrings__Default` con `Host=db` y `POSTGRES_PASSWORD`, y `Database__MigrateOnStartup=true`) |
| Seguridad | El informe se trata como dato no confiable: se valida versión, valores permitidos, longitudes, rutas relativas sin `..` y tamaño del cuerpo (1 MB). La contraseña de PostgreSQL solo llega por la variable de entorno `POSTGRES_PASSWORD`; ningún archivo del repositorio la contiene. Sin autenticación en la Fase 1: la API debe exponerse solo en 127.0.0.1 |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El contrato cambie después de este RFC | Media | Medio | schemaVersion fijo en "0.1"; cualquier cambio requiere RFC y nueva versión |
| Informes maliciosos o demasiado grandes | Media | Medio | Validación estricta, límite de 1 MB, máximo de archivos y hallazgos, consultas parametrizadas de EF Core |
| Filtrar la contraseña de la base de datos | Baja | Alto | appsettings sin contraseña; se inyecta desde `POSTGRES_PASSWORD` |
| La API queda expuesta sin autenticación | Media | Medio | Publicar solo en 127.0.0.1 en el Compose; autenticación fuera del alcance de la Fase 1 |
| Migración aplicada sobre datos existentes | Baja | Medio | Es la migración inicial; `Database:MigrateOnStartup` es falso por defecto |

## 7. Plan de implementación

1. Unir `origin/develop` en `feature/backend`.
2. Crear el proyecto `EnvDoctor.Api` y agregarlo a `EnvDoctor.sln`.
3. Implementar entidades, `AppDbContext`, migración `InicialRfc003`, DTOs, validación, servicios y controladores.
4. Completar `feature-backend/docs/02-arquitectura.md` y la línea de estado del contrato.
5. Compilar en Release, probar contra PostgreSQL 18 y abrir el pull request `RFC-003: agrega la API, el modelo de datos y los endpoints de informes` hacia develop.

## 8. Plan de pruebas y criterios de aceptación

- `dotnet build EnvDoctor.sln --configuration Release` compila sin errores ni advertencias.
- `dotnet test EnvDoctor.sln` pasa.
- La migración `InicialRfc003` se aplica a PostgreSQL 18 (servicio `db` del Compose).
- Los endpoints responden conforme al contrato 0.1:
  - `POST /api/scans` con el ejemplo del contrato devuelve 201, el id y la cabecera Location.
  - `POST /api/scans` con `severity` fuera de info/warning/error devuelve 400 con ProblemDetails.
  - `GET /api/scans/{id}` devuelve el informe con sus hallazgos; un id inexistente devuelve 404.
  - `GET /api/scans?project=...` y `GET /api/projects` listan lo guardado.
  - `GET /health` devuelve `Healthy` con la base de datos disponible.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). Si la migración ya se aplicó en un entorno, ejecutar `dotnet tool run dotnet-ef database update 0` desde `feature-backend` o eliminar el volumen de la base de datos de desarrollo; no hay datos productivos que conservar.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| Jeiferson | A | Aprobado | 2026-12-02 | Aprobó el pull request #5 |
| Luis Alejandro | B | Solicitante | 2026-12-02 | |
| Ronald | C | Aprobado | 2026-12-02 | |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-02 |
| Resultado | Unido a develop con el pull request #5. CI (build-dotnet y build-frontend) y validar-rfc en verde; migración InicialRfc003 aplicada y endpoints probados contra PostgreSQL 18 |
| Versión o etiqueta | Incluido en BL-1 (v0.1.0) |
