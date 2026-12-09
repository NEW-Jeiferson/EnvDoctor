# Líneas base (baselines)

**Responsable:** A (con todos)
**Versión:** 1.0
**Fecha:** 2026-12-09

Una línea base es una versión del proyecto revisada, aprobada y congelada. Después de ella, cualquier cambio entra solo mediante un RFC y su pull request.

## Cómo se identifica

Cada línea base es un tag anotado en `main` con formato `vX.Y.Z`. Ese tag también dispara `release.yml`, que publica las imágenes Docker. En este documento cada tag recibe además un código BL-n.

| Código | Tag | Fase | Contenido | Estado |
|---|---|---|---|---|
| BL-1 | v0.1.0 | 1 | A: detección de archivos de configuración con lectura limitada a la carpeta elegida, repositorio y ramas, Docker y Compose iniciales, CI básico. B: API, datos y endpoints. C: maqueta y TypeScript. Documentación de gestión de la configuración, modelo de RFC y contrato del informe. | Aprobada |
| BL-2 | v0.2.0 | 2 | A: revisión de versiones, dependencias, Docker y puertos. B: IA, ocultar secretos y consentimiento. C: informe, chat e historial. | Aprobada |
| BL-3 | v1.0.0 | 3 | A: IA local en el Compose, arranque sin internet, pruebas, seguridad y empaquetado del CLI. B: IA local con Ollama en la API. C: interfaz final y guion de la demostración. Documentación final. | En revisión |

## RFC incluidos en cada línea base

Se completa al cerrar cada fase. Solo entran RFC en estado Implementado o Cerrado.

| Línea base | RFC incluidos |
|---|---|
| BL-1 | RFC-001, RFC-002, RFC-003, RFC-004 |
| BL-2 | RFC-005, RFC-006, RFC-007 |
| BL-3 | RFC-008, RFC-009, RFC-010, RFC-011 |

Nota sobre BL-2: el pull request #20 (develop hacia main) se unió con squash en lugar de merge commit. El contenido de main (2afb27e, etiqueta v0.2.0) es igual al de develop (fc96fa6). El historial se reconectó uniendo main en develop con un merge commit, sin reescribir ramas.

## Condiciones para crear una línea base

1. Todos los pull requests de la fase están unidos a `develop`, cada uno con su RFC en estado Implementado.
2. El CI está en verde en `develop`.
3. Se abre un pull request de `develop` a `main` con título `BL-n: cierre de la Fase n` (usar merge commit) y se aprueba con 2 revisiones.
4. Se actualiza la tabla de arriba (estado y RFC incluidos) y la bitácora de cambios.
5. Se crea el tag desde `main`:

        git switch main
        git pull
        git tag -a v0.1.0 -m "BL-1: cierre de la Fase 1"
        git push origin v0.1.0

6. Se crea el Release en GitHub con el mismo tag y se adjunta la lista de RFC.

## Cambios después de una línea base

Todo cambio posterior necesita un RFC nuevo, un pull request con el nombre de ese RFC y la aprobación de un compañero. Un RFC no se abre hasta que el anterior de la misma persona haya sido aceptado.
