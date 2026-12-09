# Entorno de desarrollo

**Responsable:** A  
**Versión:** 1.0  
**Fecha:** 2026-12-09

## Requisitos

| Herramienta | Versión | Para qué |
|---|---|---|
| .NET SDK | 10 | CLI y API |
| Node.js | 26 | TypeScript |
| Docker con Compose | reciente | Web, API, base de datos e IA local (Ollama) |
| Git | reciente | Control de versiones |

## Instalación

    git clone https://github.com/NEW-Jeiferson/EnvDoctor.git
    cd EnvDoctor
    dotnet build EnvDoctor.sln

## Variables de entorno

| Nombre | Descripción |
|---|---|
| POSTGRES_PASSWORD | Contraseña local de la base de datos. No se sube al repositorio |
| OLLAMA_MODEL | Opcional. Modelo de IA local (por defecto `qwen3:4b`) |
| OLLAMA_IMAGE | Opcional. Imagen de Ollama (por defecto `ollama/ollama:latest`) |

Ya no existe `AI_API_KEY`: la IA es local y no usa clave.

## Ejecución local

Escáner:

    dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- RUTA_DEL_PROYECTO

Pruebas:

    dotnet test feature-infraestructura/tests/EnvDoctor.Cli.Tests

Web (puerto 8080), API (puerto 5080), base de datos e IA local, en PowerShell:

    $env:POSTGRES_PASSWORD = "elige-una"
    docker compose -f feature-infraestructura/docker/docker-compose.yml up --build

La primera vez se descarga el modelo (unos 2,5 GB, requiere internet). Después arranca sin internet: `ollama-pull` no descarga nada si el modelo ya está en el volumen `ollama-data`. Sin internet usa `up -d` (sin `--build`) para no reconstruir las imágenes.

Para enviar un informe a la API, en PowerShell:

    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    $json = dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- RUTA_DEL_PROYECTO | Out-String
    Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/scans -ContentType application/json -Body ([Text.Encoding]::UTF8.GetBytes($json))

## Comprobaciones del escáner

| Códigos | Qué revisa |
|---|---|
| SCAN001, SCAN002 | Archivos de configuración encontrados y carpetas que no se pudieron leer |
| NET001 a NET003 | SDK de .NET instalado, global.json y TargetFramework |
| NODE001 a NODE003 | Node.js instalado y engines.node (rangos simples) |
| PY001, PY002 | Python instalado y requires-python |
| DEP001 a DEP007 | package.json y su archivo de bloqueo, requirements.txt y paquetes NuGet |
| DOCK001 a DOCK005 | Docker disponible, imágenes base y contraseñas escritas en Compose |
| PORT001, PORT002 | Puertos publicados repetidos u ocupados |
| RULE001 | Una comprobación no pudo completarse |

El escáner solo ejecuta `dotnet --list-sdks`, `node --version`, `python --version` (`python3` fuera de Windows) y `docker version`, con límite de tiempo y fuera de la carpeta analizada. No ejecuta código ni scripts del proyecto.

## Problemas frecuentes

| Síntoma | Solución |
|---|---|
| "Define POSTGRES_PASSWORD" | Definir la variable antes de levantar Compose |
| El puerto 5080 está ocupado | Cerrar la API local (`dotnet run`) o cambiar el puerto en el compose |
| El puerto 8080 está ocupado | Cerrar el proceso o cambiar el puerto en el compose |
