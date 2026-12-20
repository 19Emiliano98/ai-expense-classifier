# Probá AI Expense Classifier en tu computadora

[🇬🇧 English](DEMO.md) | **🇪🇸 Español**

Esta guía es para cualquier persona que quiera ver la aplicación funcionando, sin necesidad de saber programar. Todo corre **en tu propia computadora y es gratis**: el modelo de IA funciona localmente, no se envía nada a internet y no hace falta ninguna cuenta ni API key.

⏱️ **Tiempo:** unos 15–25 minutos la primera vez (casi todo es descarga); después, menos de un minuto.

---

## 1. Qué necesitás

| Requisito | Detalle |
| --- | --- |
| **Docker Desktop** | Gratis para uso personal. Descargalo de [docker.com/products/docker-desktop](https://www.docker.com/products/docker-desktop/) y abrilo una vez. En Linux también sirve Docker Engine con el plugin de Compose. |
| **Espacio libre en disco** | Unos **15 GB** (la imagen del motor de IA pesa ~9 GB y el modelo ~2 GB). |
| **Memoria (RAM)** | **8 GB** como mínimo. El modelo de IA usa unos 3 GB mientras clasifica. |
| **Sistema operativo** | Windows 10/11, macOS (Intel o Apple Silicon) o Linux. |

> **Solo Windows:** Docker necesita la *virtualización por hardware* activada en la BIOS. Si Docker Desktop muestra *"Virtualization is disabled in firmware"*, mirá [Solución de problemas](#7-solución-de-problemas).

## 2. Descargá el código

Elegí **una** opción:

- **Sin Git (lo más fácil):** en la [página del repositorio en GitHub](https://github.com/19Emiliano98/ai-expense-classifier), hacé clic en el botón verde **Code** → **Download ZIP** y descomprimilo donde quieras (por ejemplo, en el Escritorio).
- **Con Git:**

  ```bash
  git clone https://github.com/19Emiliano98/ai-expense-classifier.git
  ```

## 3. Iniciá la aplicación

1. Abrí **Docker Desktop** y esperá a que diga **Engine running**.
2. Abrí una terminal **en la carpeta del proyecto** (la que tiene el archivo `docker-compose.yml`):
   - **Windows:** abrí la carpeta en el Explorador de archivos, hacé clic en la barra de direcciones, escribí `powershell` y apretá Enter.
   - **macOS:** clic derecho sobre la carpeta en Finder → **Nueva terminal en la carpeta**.
   - **Linux:** abrí una terminal y entrá a la carpeta con `cd`.
3. Ejecutá:

   ```bash
   docker compose up -d --build
   ```

La primera vez, Docker descarga la base de datos, el motor de IA y el modelo `llama3.2`, y compila la aplicación. **Esta es la parte lenta.** Los siguientes arranques tardan segundos y funcionan sin conexión a internet.

4. Comprobá que todo esté listo:

   ```bash
   docker compose ps
   ```

   Tenés que ver `web`, `api`, `mysql` y `ollama` con estado **Up**. (`ollama-model` no aparece en la lista: es una tarea única que solo descarga el modelo.)

5. Abrí **http://localhost:8081** en tu navegador. 🎉

## 4. Recorrido guiado (5 minutos)

La carpeta [`samples`](../samples) trae dos archivos listos para usar.

### ✅ Paso 1: Importá gastos y dejá que la IA los clasifique

1. Andá a **Import CSV**.
2. Hacé clic en el área de carga y elegí `samples/expenses.csv` (30 gastos realistas).
3. Hacé clic en **Import and classify**.

La primera clasificación tarda **alrededor de un minuto**, porque el modelo de IA tiene que cargarse en memoria. Vas a ver una fila por gasto con la **categoría que eligió la IA** y la etiqueta **AI**.

![Resultado de la importación](images/import.jpg)

### ✅ Paso 2: Mirá cómo se manejan los errores

Importá `samples/expenses-with-errors.csv`. Tiene 7 filas, 5 de ellas inválidas a propósito (una fecha imposible, una descripción vacía, un monto negativo, una fecha futura…). Las filas válidas se importan y cada fila inválida aparece **con el motivo**, sin cortar la importación.

### ✅ Paso 3: Explorá el dashboard

Abrí **Dashboard**: total gastado, categoría principal y cómo se reparte la plata. Usá **From / To** para filtrar por fechas.

![Dashboard](images/dashboard.jpg)

### ✅ Paso 4: Corregí a la IA

Abrí **Expenses**. Si no estás de acuerdo con una categoría, cambiala en la columna **Category**: se guarda al instante y la etiqueta pasa de **AI** a **Manual**. La IA nunca pisa una corrección manual.

![Gastos](images/expenses.jpg)

### ✅ Paso 5: Exportá a Excel

Hacé clic en **Export to Excel** (en el Dashboard o en Expenses). El libro tiene dos hojas: **Expenses**, con cada gasto y un total, y **Summary**, con los totales y porcentajes por categoría.

### ✅ Extra: la API, para desarrolladores

La referencia interactiva de la API está en **http://localhost:8080/scalar**. Todo lo que hace la interfaz también está disponible como endpoint REST y se puede probar desde ahí.

### ✅ Extra: probá con tu propio archivo

Sirve cualquier CSV con las columnas `Date`, `Description` y `Amount` (en cualquier orden, separadas por `,` o `;`, con fechas como `2026-09-30` o `30/09/2026` y decimales con punto):

```csv
Date,Description,Amount
2026-09-01,Monthly rent,750.00
2026-09-02,Movie night,18.50
```

## 5. Detené la aplicación

```bash
docker compose down
```

Tus datos y el modelo de IA quedan guardados para la próxima vez. Para volver a iniciarla, ejecutá `docker compose up -d` (ya no hace falta `--build`).

## 6. Borrá todo

Cuando termines con la demo, este comando elimina los contenedores, los datos, el modelo descargado y las imágenes, y libera todo el espacio en disco:

```bash
docker compose down -v --rmi all
```

Esto también borra las imágenes de `mysql` y `ollama/ollama`. Si otro proyecto tuyo las usa, Docker simplemente las vuelve a descargar cuando hagan falta.

## 7. Solución de problemas

| Problema | Solución |
| --- | --- |
| Docker Desktop dice *"Virtualization is disabled in firmware"* | Reiniciá la computadora, entrá a la BIOS/UEFI (normalmente con `Supr`, `F2` o `F10` mientras arranca) y activá **Intel VT-x** / **Intel Virtualization Technology** o **SVM Mode** (AMD). Guardá y reiniciá. |
| `docker: command not found` o *cannot connect to the Docker daemon* | Docker Desktop no está abierto. Abrilo y esperá a que diga **Engine running**. |
| *port is already allocated* | Otro programa usa uno de los puertos. Creá un archivo llamado `.env` en la carpeta del proyecto con otros puertos, por ejemplo `WEB_PORT=9081` y `API_PORT=9080` (uno por línea; ver [`.env.example`](../.env.example)), volvé a ejecutar `docker compose up -d` y abrí `http://localhost:9081`. |
| La página muestra *"The API is not reachable"* | La API todavía está arrancando. Esperá unos segundos y recargá. Si sigue, revisá `docker compose logs api`. |
| Todos los gastos quedan como **Uncategorized** | La IA no llegó a responder a tiempo, casi siempre por falta de memoria. Cerrá otros programas, dale más memoria a Docker (Docker Desktop → **Settings → Resources**) e importá de nuevo. |
| La primera importación es lenta | Es normal: el modelo se carga en memoria la primera vez. Las siguientes importaciones son mucho más rápidas. |
| `docker compose up` falla durante una descarga | Es un problema de red. Ejecutá el mismo comando otra vez: continúa desde donde quedó. |
| En Windows, Docker Desktop se abre y se cierra enseguida | Es un problema conocido de Docker Desktop después de un apagado inesperado. Reiniciá Windows y volvé a abrir Docker Desktop; si continúa, mirá [docker/desktop-feedback#554](https://github.com/docker/desktop-feedback/issues/554). |

---

¿Preguntas o comentarios? Abrí un issue en el [repositorio](https://github.com/19Emiliano98/ai-expense-classifier/issues). Para la arquitectura, las decisiones de diseño y la configuración, mirá el [README](../README.es.md).
