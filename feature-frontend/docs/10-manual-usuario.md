# Manual de usuario

**Responsable:** C  
**Versión:** 0.2 (RFC-007)  
**Fecha:** 2026-12-03

EnvDoctor diagnostica problemas de configuración en proyectos de software. El **CLI** analiza la carpeta de un proyecto y genera un informe; la **API** lo guarda; la **web** muestra el informe, el historial y un asistente con IA que explica los hallazgos.

## Requisitos

- Windows con PowerShell, .NET SDK 10 y Docker con Compose.
- Una copia del repositorio EnvDoctor.
- Opcional, para el asistente: una clave propia de Google AI Studio (nivel gratuito, sin facturación).

## Iniciar EnvDoctor

Desde la raíz del repositorio, en PowerShell:

```powershell
$env:POSTGRES_PASSWORD = "elige-una"
$env:AI_API_KEY = "tu-clave"   # opcional: sin ella el asistente responde que no está disponible
docker compose -f feature-infraestructura/docker/docker-compose.yml up --build
```

- Web: `http://127.0.0.1:8080`
- API: `http://127.0.0.1:5080`

La clave y la contraseña solo viven en la terminal. **Nunca** las escribas en archivos del repositorio, capturas ni mensajes.

## Instalar el CLI

El CLI no se instala: se ejecuta desde el repositorio con .NET 10.

```powershell
dotnet build EnvDoctor.sln
```

## Analizar un proyecto

1. Elige la carpeta raíz del proyecto que quieres revisar. EnvDoctor **solo lee** archivos de configuración de esa carpeta: no ejecuta el código ni los scripts del proyecto.
2. Ejecuta el análisis y envía el informe a la API:

   ```powershell
   [Console]::OutputEncoding = [Text.Encoding]::UTF8
   $json = dotnet run --project feature-infraestructura/src/EnvDoctor.Cli -- RUTA_DEL_PROYECTO | Out-String
   Invoke-RestMethod -Method Post -Uri http://127.0.0.1:5080/api/scans -ContentType application/json -Body ([Text.Encoding]::UTF8.GetBytes($json))
   ```

3. Para **cancelar** un análisis en curso, pulsa `Ctrl+C` en la terminal. No se envía nada a la API.
4. Abre la web (o pulsa **Actualizar** en el historial): el informe nuevo aparece primero.

## Historial

La columna **Historial** lista los informes guardados, del más reciente al más antiguo, con la fecha del análisis y la cantidad de errores, advertencias, información y archivos.

- **Proyecto:** filtra el historial por proyecto.
- **Cargar más:** muestra los informes siguientes (de 20 en 20).
- Haz clic en un informe para abrirlo. La dirección de la página guarda el informe abierto (`?scan=...`), así que al recargar vuelve a él.

## Leer el informe

El informe muestra el proyecto, cuándo se analizó, cuándo lo recibió la API y la versión del contrato. Los hallazgos se agrupan por gravedad, de lo más grave a lo menos grave:

| Gravedad | Ícono | Significado |
|---|---|---|
| Error | ✖ | Impide compilar o iniciar el proyecto |
| Advertencia | ▲ | Puede causar fallos |
| Información | i | Dato útil, sin acción obligatoria |

Cada hallazgo indica:

- **Qué se detectó:** el mensaje.
- **Código y categoría:** por ejemplo `NET001` · `versiones`.
- **Dónde:** el archivo relacionado, o "Sin archivo asociado".
- **Cómo resolverlo:** la recomendación, cuando existe.

Al final está la tabla de **archivos detectados** (ruta y tipo). Si ves `[OCULTO]` en un texto, EnvDoctor detectó un posible secreto y lo enmascaró antes de guardarlo.

## Consentimiento para la IA

El asistente usa la API de **Gemini** (Google). Antes de enviar algo, cada proyecto necesita tu consentimiento:

1. En **Consentimiento para la IA**, pulsa **Revisar y aceptar…**.
2. Lee qué se envía:
   - Los hallazgos enmascarados.
   - La lista de archivos detectados.
   - Tus preguntas.

   No se envía el contenido de tus archivos ni el detalle de los archivos sensibles (`.env`, claves, certificados).
3. **Aviso:** EnvDoctor usa el **nivel gratuito** de Gemini. En ese nivel, **revisores humanos de Google pueden leer lo que se envía y lo que se responde**. No envíes datos sensibles, confidenciales ni personales.
4. Marca la casilla de confirmación y pulsa **Acepto y continuar**. Pulsa **Cancelar** para no dar el consentimiento.
5. Puedes retirarlo cuando quieras con **Revocar consentimiento**. Si cambia el proveedor de IA, hay que volver a aceptarlo.

## Usar el asistente

Con un informe abierto y el consentimiento aceptado, escribe una pregunta (de 3 a 1000 caracteres) y pulsa **Enviar**. Cada respuesta indica en **Basado en** los hallazgos (código y archivo) que la originaron. La conversación no se guarda: se pierde al cambiar de informe o recargar la página.

Ejemplos de preguntas:

- ¿Por qué no compila mi proyecto?
- ¿Qué debo corregir primero?
- ¿Qué significa la advertencia DEP001 y cómo la resuelvo?
- ¿Hay algún problema con Docker en este proyecto?

## Mensajes de error

| Mensaje | Qué hacer |
|---|---|
| No se pudo conectar con la API | Comprueba que `docker compose up` esté en marcha y que la API responda en `http://127.0.0.1:5080/health` |
| Sin consentimiento vigente (403) | Acepta el consentimiento del proyecto |
| Límite de uso del proveedor de IA (429) | Se agotó la cuota gratuita de Gemini por ahora: espera un momento y vuelve a intentarlo |
| El proveedor de IA falló o no respondió (502) | Problema temporal de Gemini: inténtalo de nuevo en unos minutos |
| El asistente no está disponible (503) | La API no tiene `AI_API_KEY`: define la variable y reinicia el Compose |
| No se encontró (404) | El informe ya no existe: pulsa **Actualizar** en el historial |
