# Guía de despliegue

**Responsable:** A  
**Versión:** 0.2  
**Fecha:** 2026-12-03

## Entornos

Local con Docker Compose. El entorno publicado se define en la Fase 3.

## Imágenes Docker

| Servicio | Origen | Puerto en el equipo | Datos |
|---|---|---|---|
| db | postgres:18-alpine | No se publica | Volumen `db-data` |
| api | feature-backend/Dockerfile | 127.0.0.1:5080 | Aplica las migraciones al arrancar |
| web | feature-frontend/Dockerfile | 127.0.0.1:8080 | Ninguno |

    $env:POSTGRES_PASSWORD = "elige-una"
    $env:AI_API_KEY = "tu-clave"   # opcional
    docker compose -f feature-infraestructura/docker/docker-compose.yml up --build

## Pipeline CI/CD

| Workflow | Disparador | Qué hace |
|---|---|---|
| ci.yml | Push y pull request | Compila y prueba .NET y revisa TypeScript |
| validar-rfc.yml | Pull request | Exige el RFC en el título y en docs/rfc |
| release.yml | Etiqueta vX.Y.Z | Construye y publica las imágenes |

## Secretos

`POSTGRES_PASSWORD` y `AI_API_KEY` se definen como variables de entorno del equipo. Nunca se escriben en el repositorio.

## Reversión

Volver a la etiqueta anterior (`git switch --detach vX.Y.Z`) y levantar de nuevo el Compose. Las migraciones de base de datos se revierten como indica el RFC correspondiente.
