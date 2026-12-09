# Evidencias del RFC-009

Pruebas de integración ejecutadas el **2026-12-07 (UTC-4)**. Evidencias incorporadas al [PR #23](https://github.com/NEW-Jeiferson/EnvDoctor/pull/23) el 2026-12-08. La zona horaria expresa el desplazamiento de los registros, sin atribuir una ubicación física al ejecutor.

## Compilación y pruebas automáticas

- [Captura real de GitHub](ci-github.jpg), tomada el 2026-12-08: ejecución del CI completada correctamente.
- [Log original de build-dotnet](ci-dotnet.txt): 108 pruebas API y 29 CLI aprobadas; compilaciones sin errores ni advertencias.
- [Ejecución de CI 47979078375](https://github.com/NEW-Jeiferson/EnvDoctor/actions/runs/47979078375), correspondiente al commit `4011f50` del RFC-009. Una actualización posterior del PR tiene su propia ejecución de CI.

![CI de GitHub del RFC-009](ci-github.jpg)

## Integración Docker (B-09)

| Evidencia original | Qué verifica |
|---|---|
| [docker-build.txt](docker-build.txt) | Construcción de API y web |
| [docker-up-reintento.txt](docker-up-reintento.txt) | Arranque del Compose; ollama-pull terminado y API iniciada |
| [docker-prueba.txt](docker-prueba.txt) | Informe 201; consentimiento; asistente 200 en 53,165 s; 3 citas válidas; 403 antes y tras revocar |
| [docker-resultados.json](docker-resultados.json) | Estados HTTP y tiempos de cada petición |
| [docker-red-aislada.txt](docker-red-aislada.txt) | Red interna Docker y ausencia de ruta por defecto |
| [docker-prueba-error.txt](docker-prueba-error.txt) | Ollama detenido: 502 en 0,061 s |
| [docker-resultados-error.json](docker-resultados-error.json) | Estados y tiempos del caso de error |
| [docker-respuesta-asistente.json](docker-respuesta-asistente.json) | Respuesta con 3 citas y ninguna descartada |
| [docker-revision-logs.json](docker-revision-logs.json) | Comprobación de ausencia de contenido y contraseña en los logs |
| [informe-cli.json](informe-cli.json) | Informe de entrada utilizado para validar las citas |
| [prueba-docker.mjs](prueba-docker.mjs) | Script que realizó las comprobaciones HTTP |

La [vista HTML de los registros](registros-docker.html) es una transcripción legible de los TXT, preparada el 2026-12-08. No es una captura de terminal durante la ejecución. No se conservaron capturas originales de la prueba Docker; sus evidencias son los registros y resultados anteriores.

El script se ejecutó en un contenedor Node con `/evidence` apuntando a esta carpeta y conectado a la misma red interna que los servicios, con alias `api`, `web`, `db` y `ollama`. Para el caso `error` se detuvo Ollama antes de ejecutar `node /evidence/prueba-docker.mjs error`. Volver a ejecutar el script sobrescribe sus archivos de resultados; conservar una copia si se requiere mantener la evidencia original.

Se verificó la consulta sin salida a internet con el entorno ya preparado. No se verificó el arranque completo sin internet ni la interacción visual del navegador. El estado y alcance se detallan en [el plan de pruebas](../../09-plan-pruebas.md).
