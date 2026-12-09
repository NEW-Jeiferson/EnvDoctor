# Manual de usuario

**Responsable:** C  
**Versión:** 1.0 (RFC-010)  
**Fecha:** 2026-12-08

EnvDoctor diagnostica problemas de configuración en proyectos de software. El **CLI** analiza la carpeta de un proyecto y genera un informe; la **API** lo guarda; la **web** muestra el informe, el historial y un asistente que explica los hallazgos.

El asistente usa un **modelo de IA local** (Ollama con `qwen3:4b`) que corre dentro del Docker Compose: **no necesita clave ni internet** y los datos no salen del equipo.

## Requisitos

- Windows con PowerShell, .NET SDK 10 y Docker Desktop en marcha.
- Una copia del repositorio EnvDoctor.
- Unos 3 GB libres para el modelo de IA (se descarga una sola vez).

## Iniciar EnvDoctor

Desde la raíz del repositorio, en PowerShell:

```powershell
$env:POSTGRES_PASSWORD = "elige-una"
docker compose -f feature-infraestructura/docker/docker-compose.yml up --build
```

- La primera vez, el servicio `ollama-pull` descarga el modelo y la API espera a que termine. Puede tardar varios minutos según la conexión. Las siguientes veces el modelo ya está en el volumen `ollama-data` y no hace falta internet.
- Web: `http://127.0.0.1:8080`
- API: `http://127.0.0.1:5080` (comprobar con `http://127.0.0.1:5080/health`)

La contraseña solo vive en la terminal. **Nunca** la escribas en archivos del repositorio, capturas ni mensajes.

Para detener todo: `Ctrl+C` en la terminal, o `docker compose -f feature-infraestructura/docker/docker-compose.yml down`.

## Instalar el CLI

El CLI no se instala: se ejecuta desde el repositorio con .NET 10.

```powershell
dotnet build EnvDoctor.sln
```

## Analizar un proyecto y enviar el informe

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

Al final está la tabla de **archivos detectados** (ruta y tipo). En pantallas angostas la tabla se desplaza hacia los lados dentro de su recuadro. Si ves `[OCULTO]` en un texto, EnvDoctor detectó un posible secreto y lo enmascaró antes de guardarlo.

## Consentimiento para la IA

Antes de usar el asistente, cada proyecto necesita tu consentimiento:

1. En **Consentimiento para la IA**, pulsa **Revisar y aceptar…**.
2. Lee el aviso: el asistente usa un modelo que **corre en este equipo** y los datos **no salen de aquí**. El modelo recibe:
   - Los hallazgos enmascarados.
   - La lista de archivos detectados.
   - Tus preguntas.

   No recibe el contenido de tus archivos ni el detalle de los archivos sensibles (`.env`, claves, certificados).
3. Marca la casilla de confirmación y pulsa **Acepto y continuar**. Pulsa **Cancelar** o la tecla **Esc** para no dar el consentimiento.
4. Puedes retirarlo cuando quieras con **Revocar consentimiento**.

Si diste el consentimiento en la versión anterior (con Gemini), la web te pedirá aceptarlo de nuevo, porque el consentimiento vale para un proveedor de IA concreto.

## Usar el asistente

1. Con un informe abierto y el consentimiento aceptado, escribe una pregunta (de 3 a 1000 caracteres) y pulsa **Enviar**.
2. Mientras el modelo responde verás **"El modelo local está pensando, puede tardar…"** con los segundos transcurridos, y el botón queda bloqueado. En un equipo sin tarjeta gráfica la respuesta puede tardar **uno o dos minutos**.
3. Cada respuesta indica en **Basado en** los hallazgos (código y archivo) que la originaron.

La conversación no se guarda: se pierde al cambiar de informe o recargar la página.

Ejemplos de preguntas:

- ¿Por qué no compila mi proyecto?
- ¿Qué debo corregir primero?
- ¿Qué significa la advertencia DEP007 y cómo la resuelvo?
- ¿Hay algún problema con Docker en este proyecto?

## Uso con teclado y en el celular

- Todo se puede usar con el teclado: `Tab` para moverse (el elemento activo se ve resaltado), `Enter` o `Espacio` para pulsar y `Esc` para cerrar el diálogo de consentimiento. Al cerrarlo, el foco vuelve al botón que lo abrió.
- En pantallas de celular las columnas se apilan: primero el historial, luego el informe y al final el consentimiento y el asistente. Los botones tienen tamaño táctil.

## Mensajes de error

| Mensaje | Qué hacer |
|---|---|
| No se pudo conectar con la API | Comprueba que el Compose esté en marcha y que `http://127.0.0.1:5080/health` responda |
| Sin consentimiento vigente (403) | Acepta el consentimiento del proyecto |
| La IA local no respondió (502) | Ollama está apagado, el modelo aún se está descargando (espera a que termine `ollama-pull`) o tardó demasiado. Vuelve a intentarlo |
| La IA local no está disponible (503) | La API no tiene configurado el asistente. Revisa las variables `Ai__*` del servicio `api` en el Compose |
| No se encontró (404) | El informe ya no existe: pulsa **Actualizar** en el historial |

## Capturas

Las capturas de la interfaz (historial, informe, consentimiento, chat esperando y con respuesta, a 360, 768 y 1280 px) están en `docs/09-plan-pruebas.md`, sección Frontend (C).
