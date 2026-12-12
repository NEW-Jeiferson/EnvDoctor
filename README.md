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

## Cómo probar todo

Sigue estos pasos en orden. Cada uno dice qué debes ver si todo está bien. Los resultados guardados están en el [plan de pruebas](docs/09-plan-pruebas.md).

### 1. Pruebas automáticas

```powershell
dotnet test EnvDoctor.sln
npx -p typescript@5 tsc --noEmit -p feature-frontend/tsconfig.json
```

Deben pasar todas las pruebas (137 en `v1.0.0`) y `tsc` no debe imprimir errores.

### 2. Levantar los servicios

```powershell
$env:POSTGRES_PASSWORD = "elige-una"
docker compose -f feature-infraestructura/docker/docker-compose.yml up --build -d
docker compose -f feature-infraestructura/docker/docker-compose.yml ps
```

Deben quedar en marcha `db`, `api`, `web` y `ollama`. `ollama-pull` termina solo (estado `Exited (0)`). Comprueba que <http://127.0.0.1:5080/health> responde y que <http://127.0.0.1:8080> abre la web.

### 3. Probar el CLI

Elige la opción que funcione en tu equipo. Todas imprimen un informe JSON con `schemaVersion`, `projectName`, `files` y `findings`.

**a) Desde el código** (necesita .NET SDK 10):

```powershell
dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- RUTA_DEL_PROYECTO
```

**b) Binario de Windows del Release:** descarga `envdoctor-v1.0.0-win-x64.zip` desde el Release `v1.0.0`, descomprímelo y ejecuta:

```powershell
.\envdoctor.exe RUTA_DEL_PROYECTO
```

**c) Si Windows bloquea el ejecutable.** El `.exe` no está firmado digitalmente, y si tu equipo tiene activo el Control de aplicaciones (Smart App Control) dirá "Una directiva de Control de aplicaciones bloqueó este archivo". No es un fallo del programa y no hace falta desactivar esa protección. Usa el binario de Linux dentro de Docker, que no está sujeto a esa política:

```powershell
cd $env:USERPROFILE\Downloads
Expand-Archive envdoctor-v1.0.0-linux-x64.zip -DestinationPath envdoctor-linux -Force
docker run --rm --entrypoint sh `
  -v "$env:USERPROFILE\Downloads\envdoctor-linux:/cli" `
  -v "RUTA_DEL_PROYECTO:/proj:ro" `
  mcr.microsoft.com/dotnet/aspnet:10.0 `
  -c "cp /cli/envdoctor /tmp/envdoctor && chmod +x /tmp/envdoctor && /tmp/envdoctor /proj"
```

La carpeta se monta en solo lectura, así que el proyecto analizado no se modifica. Dentro de Docker, `projectName` aparece como `proj`.

### 4. Ver el informe en la web y usar el asistente

1. Envía el informe a la API con el comando de la sección *Instalación y ejecución* (`Invoke-RestMethod ... /api/scans`).
2. Abre <http://127.0.0.1:8080>: el análisis aparece en el historial y puedes abrir su informe.
3. Acepta el consentimiento del proveedor local (Ollama) y haz una pregunta en el chat. Sin tarjeta gráfica puede tardar de 15 segundos a 2 minutos.

### 5. Probar sin internet

Con los servicios ya levantados una vez (el modelo queda guardado en el volumen `ollama-data`):

```powershell
docker compose -f feature-infraestructura/docker/docker-compose.yml down
# apaga el wifi o desconecta el cable
docker compose -f feature-infraestructura/docker/docker-compose.yml up -d
```

No uses `--build` ni `down -v` sin internet. `ollama-pull` debe imprimir que el modelo ya está descargado, y el informe y el asistente deben funcionar igual.

### Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| `failed to connect to the docker API` | Docker Desktop no está abierto. Ábrelo y espera a que el motor esté en marcha. |
| Control de aplicaciones bloquea `envdoctor.exe` o un `.dll` | Política de Windows contra binarios sin firma. Usa la opción 3c. |
| `up -d` sin internet intenta descargar el modelo | El volumen `ollama-data` se borró (`down -v`). Vuelve a levantar con internet una vez. |
| El asistente responde "no disponible" | Comprueba que `ollama` esté en marcha y saludable con `docker compose ... ps`. |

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
