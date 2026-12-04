# RFC-005: comprobaciones del escáner y API en Docker (Fase 2)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-005 |
| Solicitante | NEW-Jeiferson (A) |
| Fecha | 2026-12-03 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 2 |
| Rama y pull request | feature/infraestructura hacia develop (pull request #14) |

## 2. Descripción del cambio

- **Comandos seguros (`SafeCommandRunner`):** solo `dotnet --list-sdks`, `node --version`, `python --version` (`python3` fuera de Windows) y `docker version`, sin shell, con argumentos fijos, límite de tiempo y fuera de la carpeta analizada.
- **Comprobaciones:** versiones de .NET, Node.js y Python; dependencias y archivos de bloqueo; Docker, Dockerfile y Compose; puertos publicados repetidos u ocupados.
- **Motor e informe:** `RuleEngine` aísla el fallo de cada comprobación y `ReportBuilder` ordena por gravedad y respeta los límites de la API. El contrato sigue en 0.1.
- **Docker:** Dockerfile de la API y servicio `api` en el Compose, publicado solo en 127.0.0.1:5080, con `AI_API_KEY` tomada del entorno.

## 3. Justificación

El reparto de la Fase 2 asigna a A la revisión de versiones, dependencias, Docker y puertos. El servicio `api` quedó pendiente desde la Fase 1 hasta que existiera el proyecto de B.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Comprobaciones | feature-infraestructura/src/EnvDoctor.Cli/Checks (CheckContext.cs y los cuatro verificadores) | Crear y modificar |
| Comandos seguros | feature-infraestructura/src/EnvDoctor.Cli/Security/SafeCommandRunner.cs | Modificar |
| Motor e informe | feature-infraestructura/src/EnvDoctor.Cli/Rules, Reporting y Program.cs | Modificar |
| Pruebas | feature-infraestructura/tests/EnvDoctor.Cli.Tests/CheckTests.cs | Crear |
| Imagen de la API | feature-backend/Dockerfile y feature-backend/.dockerignore (carpeta de B) | Crear |
| Compose | feature-infraestructura/docker/docker-compose.yml | Modificar |
| Documentación | feature-infraestructura/docs/05, 06 y 13 | Modificar |
| Líneas base | docs/baselines.md (estado de BL-1) | Modificar |
| Este RFC | docs/rfc/RFC-005-comprobaciones-y-api-en-docker.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Parte de A en la Fase 2. Sin cambios en el contrato del informe |
| Cronograma | Sin cambios |
| Otros integrantes | B recibe hallazgos reales para probar el asistente y debe revisar el Dockerfile creado en su carpeta. C dispone de la API en http://localhost:5080 |
| Seguridad | No se ejecuta código del proyecto analizado; lectura limitada a la carpeta elegida y a 1 MB por archivo; los hallazgos no incluyen contraseñas; la API se publica solo en 127.0.0.1 |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Falsos positivos o casos no interpretados (rangos complejos, formato largo de puertos) | Media | Bajo | Comprobaciones conservadoras; los límites quedan documentados |
| Se ejecuta un programa colocado en el proyecto analizado | Baja | Alto | Se ignoran las rutas relativas del PATH y las que estén dentro del proyecto; hay prueba |
| PostgreSQL no está listo cuando arranca la API | Baja | Medio | `depends_on` con `service_healthy` |
| El puerto 5080 u 8080 está ocupado | Media | Bajo | Documentado en 05 |

## 7. Plan de implementación

1. Subir los cambios a feature/infraestructura.
2. Compilar, probar y levantar el Compose.
3. Abrir el pull request `RFC-005: agrega las comprobaciones y la API en Docker` hacia develop.
4. Después de unir RFC-006, probar el asistente en Docker y completar la parte de A en el documento 08 (en un RFC posterior si este ya está unido).

## 8. Plan de pruebas y criterios de aceptación

- `dotnet build EnvDoctor.sln --configuration Release` sin errores y `dotnet test EnvDoctor.sln` en verde.
- El CLI sobre este repositorio genera un informe que la API acepta (201).
- `docker compose up --build` levanta db, api y web; `http://localhost:5080/health` responde `Healthy`.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (git revert). El Compose vuelve a levantar solo db y web.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| NEW-Jeiferson | A | Solicitante | 2026-12-03 | |
| Luis Alejandro | B | Sin revisión | | |
| Ronald | C | Aprobado | 2026-12-03 | Aprobó el pull request #14 |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-03 |
| Resultado | Unido a develop con el pull request #14. Antes del pull request: compilación en Release, 29 de 29 pruebas del CLI en contenedor .NET 10, API en Compose con /health Healthy e informe del CLI aceptado. El CLI no se probó directamente en Windows: el Control de aplicaciones del equipo bloquea los binarios compilados. El 2026-12-04, en un pull request aparte, se actualizaron la bitácora y docs/baselines.md para BL-2. Tras unir BL-2 (pull request #20, con squash), en otro pull request se reconectó main con develop y se marcó BL-2 como Aprobada |
| Versión o etiqueta | Incluido en BL-2 (v0.2.0) |
