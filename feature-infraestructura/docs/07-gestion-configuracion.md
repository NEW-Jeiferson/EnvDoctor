# Plan de gestión de la configuración

**Responsable:** A (con todos)  
**Versión:** 0.1  
**Fecha:** 2026-11-27

## Elementos de configuración

| Elemento | Ubicación | Responsable |
|---|---|---|
| CLI y reglas | feature-infraestructura/ | A |
| API y datos | feature-backend/ | B |
| Interfaz | feature-frontend/ | C |
| Workflows | .github/workflows/ | A |
| Docker | feature-infraestructura/docker/ y Dockerfile de cada parte | A |
| Documentos y RFC | docs/ y docs/ de cada parte | Todos |

## Organización de carpetas

| Carpeta | Contenido |
|---|---|
| feature-infraestructura/ | src/, tests/, docker/, docs/ y ramas/ |
| feature-backend/ | src/ (Controllers, Services, Data, Ai, Security) y docs/ |
| feature-frontend/ | index.html, styles.css, src/ (api, components), Dockerfile y docs/ |

## Estrategia de ramas

main (estable), develop (integración) y feature/*. Detalle en feature-infraestructura/ramas/GUIA_RAMAS.md.

## Versionado

Etiquetas vX.Y.Z: v0.1.0, v0.2.0 y v1.0.0 al cierre de cada fase. Cada etiqueta es una línea base (BL-1, BL-2, BL-3).

## Control de cambios

1. Copiar docs/rfc/RFC-000-plantilla.md como RFC-NNN-nombre.md (el número es consecutivo).
2. Incluir el RFC en el pull request del cambio. Un pull request corresponde a un solo RFC.
3. El título del pull request empieza con el ID del RFC, por ejemplo `RFC-002: control de cambios y líneas base`. El workflow validar-rfc lo comprueba.
4. Se trabaja en la rama de cada integrante (feature/infraestructura, feature/backend, feature/frontend). No se crean ramas nuevas por RFC.
5. Un RFC nuevo no se abre hasta que el anterior de la misma persona haya sido aceptado y unido a develop.
6. Revisión en el pull request: develop exige 1 aprobación y main 2, con CI en verde.
7. Registrar la decisión en la sección de aprobaciones y cerrar el RFC al unir (estado Implementado y número del pull request).

## Líneas base

Una línea base es una versión aprobada y congelada. Hay una por fase: BL-1 (v0.1.0), BL-2 (v0.2.0) y BL-3 (v1.0.0), cada una como tag anotado en main. El contenido, los RFC incluidos y los pasos para crearla están en docs/baselines.md. Después de una línea base, todo cambio requiere un RFC nuevo.

## Auditoría

Al cierre de cada fase: comparar los RFC cerrados con el historial de pull requests y las ejecuciones de CI.
