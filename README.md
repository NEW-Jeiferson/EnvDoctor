# EnvDoctor

**El médico de los entornos de desarrollo.**

EnvDoctor es una herramienta que diagnostica problemas de configuración en proyectos de software. Ayuda a identificar por qué un proyecto no compila, no inicia o se comporta distinto entre computadoras, sin revisar manualmente versiones, variables de entorno, dependencias y servicios.

Al seleccionar la carpeta de un proyecto, EnvDoctor ejecuta comprobaciones controladas y genera un informe priorizado con evidencia, posibles causas y pasos de solución. Combina reglas deterministas, que verifican hechos concretos, con un asistente de IA que ayuda a interpretarlos.

## Funcionalidades principales

- **Escaneo del proyecto:** identifica archivos como `.csproj`, `.sln`, `package.json`, `requirements.txt`, `pyproject.toml`, `Dockerfile` y `docker-compose.yml`.
- **Validación de dependencias:** compara las dependencias declaradas con los archivos de bloqueo o metadatos y señala inconsistencias.
- **Informe de salud:** agrupa los hallazgos por gravedad e indica qué se detectó, dónde y qué impacto podría tener.
- **Asistente con IA local:** responde preguntas sobre los hallazgos, con referencias a su origen. Usa Ollama dentro del Docker Compose: sin clave, sin internet y sin enviar datos fuera del equipo.

## Seguridad y privacidad

- No ejecuta el código del repositorio ni sus scripts de instalación.
- Solo lee dentro de la carpeta seleccionada.
- Excluye por defecto archivos sensibles (`.env`, claves, certificados, tokens) y enmascara los posibles secretos antes de guardarlos o pasarlos a la IA.
- La IA corre en el propio equipo (Ollama). Aun así pide consentimiento por proyecto antes de usarla y no registra preguntas ni respuestas.

## Requisitos

- Windows (PowerShell), Docker Desktop con Compose y .NET SDK 10 (solo para compilar el CLI desde el código).
- Varios GB libres para las imágenes y el modelo de IA (`qwen3:4b` pesa unos 2,5 GB). Sin tarjeta gráfica, una respuesta del asistente tardó entre 15 segundos y 2 minutos en las pruebas.
- Internet solo la primera vez, para descargar las imágenes y el modelo.

## Instalación y ejecución

```powershell
git clone https://github.com/NEW-Jeiferson/EnvDoctor.git
cd EnvDoctor
git switch --detach v1.0.0

$env:POSTGRES_PASSWORD = "elige-una"
docker compose -f feature-infraestructura/docker/docker-compose.yml up --build -d
```

La primera vez, `ollama-pull` descarga el modelo (varios minutos). Cuando termine:

- Web: <http://127.0.0.1:8080>
- API: <http://127.0.0.1:5080/health>

Analizar un proyecto y verlo en la web:

```powershell
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$json = dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- RUTA_DEL_PROYECTO | Out-String
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/scans -ContentType application/json -Body ([Text.Encoding]::UTF8.GetBytes($json))
```

Sin .NET instalado, descarga el CLI ya compilado (`envdoctor-v1.0.0-win-x64.zip`) desde el Release `v1.0.0` y ejecútalo con `envdoctor.exe RUTA_DEL_PROYECTO`.

Para detener todo sin perder el modelo: `docker compose -f feature-infraestructura/docker/docker-compose.yml down` (no uses `-v`). Sin internet, vuelve a levantarlo con `up -d`. Más detalle en [la guía de despliegue](feature-infraestructura/docs/06-despliegue.md) y en el [manual de usuario](feature-frontend/docs/10-manual-usuario.md).

Pruebas automáticas: `dotnet test EnvDoctor.sln` y `npx -p typescript@5 tsc --noEmit -p feature-frontend/tsconfig.json`.

## Estructura

| Carpeta | Contenido | Responsable |
|---|---|---|
| `feature-infraestructura/` | CLI y reglas, Docker Compose, ramas y documentos de gestión de la configuración | Jeiferson (A) |
| `feature-backend/` | API ASP.NET Core, PostgreSQL, enmascarado de secretos e IA local | Luis Alejandro (B) |
| `feature-frontend/` | Web en TypeScript: historial, informe, consentimiento y chat | Ronald (C) |
| `docs/` | RFC, líneas base, plan de pruebas, guion de la demostración y evidencias | Todos |

## Documentación

- Gestión de la configuración: [plan](feature-infraestructura/docs/07-gestion-configuracion.md), [líneas base](docs/baselines.md), [bitácora de cambios](feature-infraestructura/docs/13-bitacora-cambios.md), [informe final](docs/17-informe-final-gestion-configuracion.md) y [RFC](docs/rfc/).
- Técnica: [entorno](feature-infraestructura/docs/05-entorno-desarrollo.md), [despliegue](feature-infraestructura/docs/06-despliegue.md), [arquitectura](feature-backend/docs/02-arquitectura.md), [API](feature-backend/docs/04-api.md), [seguridad y privacidad](feature-backend/docs/08-seguridad-privacidad.md) y [contrato del informe](docs/03-contrato-informe.md).
- Pruebas y demostración: [plan de pruebas y evidencias](docs/09-plan-pruebas.md) y [guion de la demostración](docs/12-guion-demo.md).

## Equipo

| Integrante | Rol |
|---|---|
| Jeiferson (NEW-Jeiferson) | A: CLI, reglas, Docker, CI/CD y gestión de la configuración |
| Luis Alejandro Bravo Bello | B: API, base de datos e IA |
| Ronald Alberto Reyes Sanchez | C: interfaz web |

> Proyecto académico de Ingeniería de Software, desarrollado por un equipo de 3 integrantes.
