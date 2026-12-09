# RFC-011: arranque sin internet, pruebas, empaquetado del CLI y cierre de BL-3 (Fase 3)

## 1. Identificación

| Campo | Valor |
|---|---|
| ID | RFC-011 |
| Solicitante | NEW-Jeiferson (A) |
| Fecha | 2026-12-09 |
| Tipo | Normal |
| Prioridad | Alta |
| Estado | Implementado |
| Fase | 3 |
| Rama y pull request | feature/infraestructura hacia develop, [pull request #29](https://github.com/NEW-Jeiferson/EnvDoctor/pull/29) |

## 2. Descripción del cambio

Cierre de la parte de A en la Fase 3:

- **Compose sin internet.** `ollama-pull` descarga el modelo solo si no está en el volumen `ollama-data`. Si ya está, termina sin salir a la red y la API inicia. Antes intentaba descargarlo en cada arranque y, sin internet, la API (que espera a que `ollama-pull` termine bien) no iniciaba.
- **Empaquetado del CLI.** `release.yml` agrega el trabajo `cli`: publica el CLI para `win-x64` y `linux-x64` (un solo archivo, sin necesidad de instalar .NET) y lo adjunta al Release de la etiqueta.
- **Pruebas.** Casos A-01 a A-12 en `docs/09-plan-pruebas.md`: pruebas automáticas, el CLI contra proyectos rotos, un archivo sensible, una carpeta inexistente, el Compose con y sin internet, y la publicación.
- **Documentación.** README final con requisitos, instalación y ejecución; documentos 05 y 06 sin `AI_API_KEY` y con las instrucciones sin internet; bitácora (v1.0.0), `docs/baselines.md` (BL-3 en revisión con RFC-008 a RFC-011) e informe final de gestión de la configuración (`docs/17-informe-final-gestion-configuracion.md`).

No cambia el código de `feature-backend` ni de `feature-frontend`, ni el contrato del informe.

## 3. Justificación

La demostración debe funcionar sin internet (decisión del profesor: todo en local). El RFC-009 de B dejó anotado que el arranque completo sin internet no estaba probado y el Compose lo impedía. Además, la entrega final exige release etiquetado, instrucciones de instalación, evidencias de pruebas, historial de versiones e informe final de gestión de la configuración.

## 4. Elementos de configuración afectados

| Elemento | Ruta | Acción (crear, modificar, eliminar) |
|---|---|---|
| Compose | feature-infraestructura/docker/docker-compose.yml | Modificar |
| Workflow de publicación | .github/workflows/release.yml | Modificar |
| README | README.md | Modificar |
| Entorno de desarrollo | feature-infraestructura/docs/05-entorno-desarrollo.md | Modificar |
| Guía de despliegue | feature-infraestructura/docs/06-despliegue.md | Modificar |
| Bitácora de cambios | feature-infraestructura/docs/13-bitacora-cambios.md | Modificar |
| Líneas base | docs/baselines.md | Modificar |
| Plan de pruebas (parte de A) | docs/09-plan-pruebas.md | Modificar |
| Informe final | docs/17-informe-final-gestion-configuracion.md | Crear |
| Este RFC | docs/rfc/RFC-011-cierre-fase3-pruebas-empaquetado.md | Crear |

## 5. Análisis de impacto

| Aspecto | Impacto |
|---|---|
| Alcance | Infraestructura y documentación. No cambia el comportamiento de la API ni de la web |
| Cronograma | Debe estar en `develop` antes del pull request `BL-3: cierre de la Fase 3` |
| Otros integrantes | B y C no cambian código. Deben tener cerrados sus RFC-009 y RFC-010 y aprobar `BL-3` |
| Seguridad | Sin cambios de superficie: el trabajo `cli` usa `contents: write` solo en ese trabajo y solo con etiquetas `vX.Y.Z`. La imagen de Ollama sigue sin publicar puertos |
| Costos | Ninguno |

## 6. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| El modelo no está descargado el día de la demo y no hay internet | Media | Alto | Ensayar el día anterior (guion de la demostración); el volumen `ollama-data` no se borra (`down` sin `-v`) |
| `up --build` sin internet falla al reconstruir imágenes | Media | Medio | Sin internet usar `up -d` sin `--build`; documentado en el README y la guía de despliegue |
| El trabajo `cli` falla al crear la etiqueta | Media | Medio | Es independiente del trabajo de imágenes. Si falla, se corrige con un RFC y se vuelve a ejecutar el workflow; el CLI también se puede compilar desde el código |
| La etiqueta `latest` de la imagen de Ollama cambia | Baja | Medio | Fijar `OLLAMA_IMAGE` a la versión probada antes de ensayar la demo |
| El Compose de arranque se probó solo en el equipo de A | Media | Medio | Los casos A-09 a A-11 se repiten en el equipo de la demostración |

## 7. Plan de implementación

1. Cerrar el RFC-008 en su propio pull request (`RFC-008: cierre y aprobaciones`).
2. Aplicar los cambios de este RFC en `feature/infraestructura` y abrir el pull request `RFC-011: ...` hacia `develop`.
3. Ejecutar los casos A-01, A-09, A-10 y A-11 y registrar los resultados reales en `docs/09-plan-pruebas.md`.
4. Con el RFC-011 unido y cerrado, abrir `BL-3: cierre de la Fase 3` (merge commit, 2 aprobaciones), crear la etiqueta `v1.0.0` y verificar el Release.

## 8. Plan de pruebas y criterios de aceptación

- `docker compose ... config` valida el archivo sin errores.
- Con el modelo ya descargado y sin internet, `docker compose ... up -d` deja `ollama-pull` en `Exited (0)` y la API en `/health` Healthy.
- Con el volumen vacío y con internet, `ollama-pull` descarga el modelo y termina con éxito.
- Informe del CLI, consentimiento y pregunta al asistente funcionan de punta a punta.
- Los casos A-02 a A-08 (CLI) dan los resultados esperados.
- CI en verde (`build-dotnet`, `build-frontend`, `validar-rfc`).
- Al crear `v1.0.0`: imágenes publicadas y los dos `.zip` del CLI en el Release.
- Evidencias en `docs/09-plan-pruebas.md`.

## 9. Plan de reversión

Revertir el pull request con un nuevo pull request (`git revert`). El Compose anterior descarga el modelo en cada arranque; el modelo del volumen no se pierde.

## 10. Aprobaciones

| Integrante | Rol | Decisión | Fecha | Comentarios |
|---|---|---|---|---|
| NEW-Jeiferson | A | Solicitante | 2026-12-09 | |
| | B | | | |
| RonaldReyes27 | C | Aprobado | 2026-12-09 | Revisión «Aprobado» del PR #29 sobre el commit 22822bb |

## 11. Cierre

| Campo | Valor |
|---|---|
| Fecha de implementación | 2026-12-09 |
| Resultado | Unido a develop con el pull request #29 (commit f529442). Los 6 checks del PR pasaron. Probado en el equipo de A: 137 pruebas correctas y 0 fallidas (A-01); con el wifi apagado, `ollama-pull` terminó con código 0 sin descargar y la API inició (A-09); informe, consentimiento y pregunta al asistente de punta a punta sin internet (A-11); CLI contra proyectos rotos, archivo sensible y carpeta inexistente (A-02 a A-08). No se probó la descarga del modelo desde un volumen vacío con el script nuevo (A-10). El trabajo `cli` de `release.yml` se verifica al crear la etiqueta v1.0.0 (A-12) |
| Versión o etiqueta | v1.0.0 (BL-3) |
