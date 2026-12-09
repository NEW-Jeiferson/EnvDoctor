# Guion de la demostración

**Responsable:** Todos (redacta C en el RFC-010)  
**Versión:** 1.0  
**Fecha:** 2026-12-08

Duración total: **15 minutos**. Presentan los tres integrantes, cada uno su parte: A (Jeiferson) infraestructura, CLI y gestión de configuración; B (Luis Alejandro) API, datos e IA; C (Ronald) web.

## Preparación

**El día anterior** (con internet):

1. `git switch main`, `git pull` y comprobar que la etiqueta `v1.0.0` existe.
2. Levantar todo y esperar a que `ollama-pull` termine (descarga `qwen3:4b` una sola vez):

   ```powershell
   $env:POSTGRES_PASSWORD = "elige-una"
   docker compose -f feature-infraestructura/docker/docker-compose.yml up --build
   ```

3. Enviar el informe de ejemplo y hacer una pregunta de prueba para "calentar" el modelo.
4. **Ensayar sin internet:** desconectar el wifi y repetir el paso 3.
5. Grabar en video una respuesta completa del asistente (plan alterno).
6. Dejar abiertas las pestañas: web (`http://127.0.0.1:8080`), GitHub (repositorio, Actions, Releases y un PR con su RFC) y una terminal en la raíz del repositorio.

**Datos de ejemplo:** un proyecto sin datos privados con hallazgos de varias gravedades, por ejemplo RutaCompartida (el que usó B en el RFC-009: 3 hallazgos DEP007) o el propio repositorio de EnvDoctor. No usar proyectos con contraseñas ni datos personales.

**Pregunta preparada para el chat:** "¿Qué problemas tiene este proyecto y cómo los resuelvo?"

**El día de la demo:** levantar el Compose 15 minutos antes; comprobar `http://127.0.0.1:5080/health` y la web; dejar el informe ya enviado y el consentimiento **sin** aceptar (para mostrarlo en vivo).

## Recorrido

| Minuto | Presenta | Qué muestra |
|---|---|---|
| 0:00–1:30 | A | El problema y la idea de EnvDoctor: reglas deterministas + IA local. Arquitectura: CLI → API → web, con Ollama en el Compose |
| 1:30–4:00 | A | Gestión de configuración en GitHub: ramas por integrante, rulesets, un RFC y su PR con el mismo nombre, check `validar-rfc`, CI en verde, líneas base `v0.1.0`, `v0.2.0` y `v1.0.0` y el Release |
| 4:00–5:30 | A | En vivo: el CLI analiza el proyecto de ejemplo y envía el informe a la API (`POST /api/scans`) |
| 5:30–7:30 | B | La API: validación del contrato, enmascarado de secretos (`[OCULTO]`), consentimiento por proyecto y proveedor, Ollama local sin clave y registros sin contenido sensible |
| 7:30–9:30 | C | La web: historial con filtro, informe por gravedad (ícono y texto, no solo color), archivo y recomendación, tabla de archivos |
| 9:30–11:00 | C | Consentimiento: aviso de IA local, casilla obligatoria, cierre con Esc; chat sin consentimiento bloqueado |
| 11:00–13:00 | C y B | Pregunta preparada: estado "El modelo local está pensando…" con los segundos (mientras espera, B explica que nada sale del equipo); respuesta con "Basado en" y las citas |
| 13:00–14:00 | C | Vista en celular (herramientas del navegador a 360 px) y uso con teclado |
| 14:00–15:00 | Todos | Cierre: qué aprendimos de SCM (RFC, revisión cruzada, baselines) y preguntas |

## Plan alterno

| Si falla | Qué hacer | Quién |
|---|---|---|
| El modelo tarda demasiado (más de 2 minutos) | Seguir con la presentación mientras responde. Si no llega, mostrar el video grabado. Otra opción, preparada el día anterior: reiniciar con `$env:OLLAMA_MODEL = "llama3.2:3b"` (modelo más pequeño ya descargado) | C |
| La IA responde 502 | Revisar que `ollama` esté en marcha (`docker compose ps`) y reintentar; si sigue, mostrar el video | B |
| Falla Docker o la web | Ejecutar el CLI (`dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- <carpeta>`) y mostrar el informe JSON; mostrar las capturas de `docs/09-plan-pruebas.md` y `docs/evidencias/` | A |
| Falla la red | No afecta: todo es local y el modelo ya está descargado | — |
| Falla GitHub o el proyector | Mostrar el historial con `git log --oneline --graph` y `git tag -l` desde la terminal | A |
