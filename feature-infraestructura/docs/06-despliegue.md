# Guía de despliegue

**Responsable:** A  
**Versión:** 1.0  
**Fecha:** 2026-12-09

## Entornos

Todo funciona en local con Docker Compose, sin servicios en la nube. El entorno publicado es el propio equipo: la versión final es la etiqueta `v1.0.0`.

## Imágenes Docker

| Servicio | Origen | Puerto en el equipo | Datos |
|---|---|---|---|
| db | postgres:18-alpine | No se publica | Volumen `db-data` |
| api | feature-backend/Dockerfile | 127.0.0.1:5080 | Aplica las migraciones al arrancar |
| web | feature-frontend/Dockerfile | 127.0.0.1:8080 | Ninguno |
| ollama | ollama/ollama (`OLLAMA_IMAGE`) | No se publica | Volumen `ollama-data` (el modelo) |
| ollama-pull | ollama/ollama | Ninguno | Descarga el modelo solo si falta y termina |

    $env:POSTGRES_PASSWORD = "elige-una"
    docker compose -f feature-infraestructura/docker/docker-compose.yml up --build

### Sin internet

1. La primera vez, con internet: levantar el Compose y esperar a que `ollama-pull` termine. El modelo queda en el volumen `ollama-data`.
2. Después, sin internet: `docker compose -f feature-infraestructura/docker/docker-compose.yml up -d` (sin `--build`). `ollama-pull` detecta el modelo y no sale a la red.
3. No usar `down -v`: borra el volumen y el modelo.
4. Si el modelo no está descargado y no hay internet, `ollama-pull` falla y la API no inicia (es lo esperado: no hay IA sin modelo).

## Pipeline CI/CD

| Workflow | Disparador | Qué hace |
|---|---|---|
| ci.yml | Push y pull request | Compila y prueba .NET y revisa TypeScript |
| validar-rfc.yml | Pull request | Exige el RFC en el título y en docs/rfc |
| release.yml | Etiqueta vX.Y.Z | Construye y publica las imágenes y adjunta al Release el CLI para Windows y Linux |

## Secretos

`POSTGRES_PASSWORD` se define como variable de entorno del equipo. Nunca se escribe en el repositorio. La IA local no usa ninguna clave.

## Reversión

Volver a la etiqueta anterior (`git switch --detach vX.Y.Z`) y levantar de nuevo el Compose. Las migraciones de base de datos se revierten como indica el RFC correspondiente.
