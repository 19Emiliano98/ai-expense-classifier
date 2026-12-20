# Try AI Expense Classifier on your computer

**🇬🇧 English** | [🇪🇸 Español](DEMO.es.md)

This guide is for anyone who wants to see the application working, no programming knowledge needed. Everything runs **on your own computer, for free**: the AI model runs locally, nothing is sent to the internet and no account or API key is required.

⏱️ **Time:** about 15–25 minutes the first time (mostly downloads), then under a minute.

---

## 1. What you need

| Requirement | Details |
| --- | --- |
| **Docker Desktop** | Free for personal use. Download it from [docker.com/products/docker-desktop](https://www.docker.com/products/docker-desktop/) and open it once. On Linux, Docker Engine with the Compose plugin works too. |
| **Free disk space** | About **15 GB** (the AI engine image is ~9 GB and the AI model ~2 GB). |
| **Memory (RAM)** | **8 GB** minimum. The AI model uses about 3 GB while it is classifying. |
| **Operating system** | Windows 10/11, macOS (Intel or Apple Silicon) or Linux. |

> **Windows only:** Docker needs *hardware virtualization* enabled in the BIOS. If Docker Desktop shows *"Virtualization is disabled in firmware"*, see [Troubleshooting](#7-troubleshooting).

## 2. Get the code

Choose **one** option:

- **Without Git (easiest):** on the [GitHub repository page](https://github.com/19Emiliano98/ai-expense-classifier), click the green **Code** button → **Download ZIP**, and unzip it anywhere (for example on your Desktop).
- **With Git:**

  ```bash
  git clone https://github.com/19Emiliano98/ai-expense-classifier.git
  ```

## 3. Start the application

1. Open **Docker Desktop** and wait until it shows **Engine running**.
2. Open a terminal **in the project folder** (the one that contains `docker-compose.yml`):
   - **Windows:** open the folder in File Explorer, click the address bar, type `powershell` and press Enter.
   - **macOS:** right-click the folder in Finder → **New Terminal at Folder**.
   - **Linux:** open a terminal and `cd` into the folder.
3. Run:

   ```bash
   docker compose up -d --build
   ```

The first time, Docker downloads the database, the AI engine and the `llama3.2` model, and builds the application. **This is the slow part.** Later starts take seconds and work without an internet connection.

4. Check that everything is ready:

   ```bash
   docker compose ps
   ```

   You should see `web`, `api`, `mysql` and `ollama` with status **Up**. (`ollama-model` is not listed: it is a one-time task that only downloads the model.)

5. Open **http://localhost:8081** in your browser. 🎉

## 4. Guided tour (5 minutes)

The [`samples`](../samples) folder contains two ready-to-use files.

### ✅ Step 1: Import expenses and let the AI classify them

1. Go to **Import CSV**.
2. Click the upload area and choose `samples/expenses.csv` (30 realistic expenses).
3. Click **Import and classify**.

The first classification takes **about a minute**, because the AI model has to load into memory. You will see one row per expense with the **category chosen by the AI** and an **AI** badge.

![Import result](images/import.jpg)

### ✅ Step 2: See how errors are handled

Import `samples/expenses-with-errors.csv`. It has 7 rows, 5 of them invalid on purpose (an impossible date, a missing description, a negative amount, a future date…). The valid rows are imported and every invalid row is listed **with the reason**, without stopping the import.

### ✅ Step 3: Explore the dashboard

Open **Dashboard**: total spent, top category and how the money is distributed. Use **From / To** to filter by date.

![Dashboard](images/dashboard.jpg)

### ✅ Step 4: Correct the AI

Open **Expenses**. If you disagree with a category, change it in the **Category** column: it is saved immediately and the badge changes from **AI** to **Manual**. The AI never overrides a manual correction.

![Expenses](images/expenses.jpg)

### ✅ Step 5: Export to Excel

Click **Export to Excel** (on the Dashboard or on Expenses). The workbook has two sheets: **Expenses**, with every expense and a total, and **Summary**, with totals and percentages per category.

### ✅ Bonus: the API, for developers

The interactive API reference is at **http://localhost:8080/scalar**. Every action of the interface is also available as a REST endpoint you can try from there.

### ✅ Bonus: try your own file

Any CSV with the columns `Date`, `Description` and `Amount` works (columns in any order, separated by `,` or `;`, dates as `2026-09-30` or `30/09/2026`, decimals with a dot):

```csv
Date,Description,Amount
2026-09-01,Monthly rent,750.00
2026-09-02,Movie night,18.50
```

## 5. Stop the application

```bash
docker compose down
```

Your data and the AI model are kept for next time. To start again, run `docker compose up -d` (no `--build` needed).

## 6. Remove everything

When you are done with the demo, this command deletes the containers, the data, the downloaded model and the images, freeing all the disk space:

```bash
docker compose down -v --rmi all
```

This also removes the `mysql` and `ollama/ollama` images. If another project of yours uses them, Docker simply downloads them again when needed.

## 7. Troubleshooting

| Problem | Solution |
| --- | --- |
| Docker Desktop says *"Virtualization is disabled in firmware"* | Restart the computer, enter the BIOS/UEFI (usually with `Del`, `F2` or `F10` while it boots) and enable **Intel VT-x** / **Intel Virtualization Technology** or **SVM Mode** (AMD). Save and restart. |
| `docker: command not found` or *cannot connect to the Docker daemon* | Docker Desktop is not running. Open it and wait for **Engine running**. |
| *port is already allocated* | Another program uses one of the ports. Create a file named `.env` in the project folder with other ports, for example `WEB_PORT=9081` and `API_PORT=9080` (one per line; see [`.env.example`](../.env.example)), run `docker compose up -d` again and open `http://localhost:9081`. |
| The page shows *"The API is not reachable"* | The API is still starting. Wait a few seconds and reload. If it continues, check `docker compose logs api`. |
| Every expense ends up as **Uncategorized** | The AI could not answer in time, usually because the computer is short on memory. Close other programs, give Docker more memory (Docker Desktop → **Settings → Resources**) and import again. |
| The first import is slow | That is expected: the model loads into memory on first use. Later imports are much faster. |
| `docker compose up` fails while downloading | It is a network issue. Run the same command again: it continues where it stopped. |
| Docker Desktop on Windows opens and closes immediately | A known Docker Desktop issue after an unexpected shutdown. Restart Windows and open Docker Desktop again; see [docker/desktop-feedback#554](https://github.com/docker/desktop-feedback/issues/554) if it persists. |

---

Questions or feedback? Open an issue in the [repository](https://github.com/19Emiliano98/ai-expense-classifier/issues). For architecture, design decisions and configuration, see the [README](../README.md).
