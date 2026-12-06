# TreeO – Smart Plant Care Companion

TreeO is a plant-care web app built with a microservices architecture for the AMD201 group project.

**Features:** a personal garden with a watering streak, watering reminders adjusted to the local weather forecast, the TreeO AI assistant (Google Gemini) for care advice and likely causes of plant problems, a community with posts, user profiles and private messages, in-app notifications, and a soil-moisture sensor with a water pump on an ESP32.

**Architecture:** 8 ASP.NET Core (.NET 10) services behind a YARP API Gateway: Identity, Garden, Reminder, Notification, AI Assistant, Forum, Sensor and the Gateway itself. Each service owns its own PostgreSQL database, and services exchange events through RabbitMQ. The client is a React Native Web + Expo app that runs in the browser. CI/CD runs on GitHub Actions. Details: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

---

This guide lets **anyone** clone the project and run it on a Windows machine, including TreeO AI with their own free API key.

**Fastest way (recommended):** install the software in **Part 1**, then follow **[Quick start](#quick-start-recommended)** (about 10 minutes, the scripts do the rest). Parts 2 and 3 are the manual step-by-step setup, only needed if you want to understand each step or a script reports an error.

**Other documents:**
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) – system architecture
- [`docs/API.md`](docs/API.md) – every API endpoint
- [`docs/DEPLOY.md`](docs/DEPLOY.md) – running the whole system in Docker, CI/CD, deploying to a server (Vietnamese)
- [`HUONG-DAN.md`](HUONG-DAN.md) – quick run and each member's part (Tâm, Thân, Nguyên Lê) (Vietnamese)

---

## Part 1. Install the required software (once)

| Software | Used for | Download | Check (type in a terminal) |
|---|---|---|---|
| **Git** + **GitHub Desktop** | Getting and pushing code | desktop.github.com | `git --version` |
| **.NET 10 SDK** | Building and running the C# backend | dotnet.microsoft.com → choose **SDK**, Windows x64 | `dotnet --version` → `10.x.x` |
| **Docker Desktop** | Running PostgreSQL and RabbitMQ | docker.com/products/docker-desktop | `docker -v` |
| **Node.js** (LTS) | Running the web app | nodejs.org → **LTS** button | `node -v` |
| **VS Code** | Editing code | code.visualstudio.com | |

**VS Code extensions** (press `Ctrl + Shift + X` to search):
- **C# Dev Kit** (Microsoft)
- **Docker** or **Container Tools** (Microsoft)
- **REST Client** (Huachao Mao) – for testing the API

**If Docker reports a "Virtual Machine Platform" error:** open PowerShell with **Run as administrator**, type `wsl --install`, restart the computer and install Docker Desktop again.

**Install the database migration tool** (only needed when changing models, but install it now):
```powershell
dotnet tool install --global dotnet-ef
```

---

## Quick start (recommended)

Do this after installing the software in Part 1. Open a **new terminal** afterwards so the newly installed commands are available.

**Step 1. Get the code.** In GitHub Desktop: **File → Clone repository → URL**, paste `https://github.com/Tommykadaky/AMD201CW-CODE`, choose a folder and click **Clone**.

**Step 2. Get a Gemini API key for TreeO AI (free, about 2 minutes).**
1. Go to **aistudio.google.com** and sign in with a Google account.
2. Click **Get API key** (left menu), then **Create API key**. If asked for a project, choose an existing one or create a new one.
3. Copy the new key. Google's interface may change over time, but there is always an **API keys** section.

Everything else works without a key; only TreeO AI will report *"missing API key"*. **Never** paste the key into code, committed files or GitHub (the repository is public, so the key would leak).

**Step 3. Automatic setup (once).** Open **Docker Desktop** and wait for **Engine running**. Open PowerShell in the cloned folder (in VS Code: **Terminal → New Terminal**) and run the command below, replacing `YOUR_GEMINI_KEY` with the key from step 2:

```powershell
powershell -ExecutionPolicy Bypass -File .\dev-setup.ps1 -GeminiApiKey YOUR_GEMINI_KEY
```

The script checks the required software, creates `infra/.env` with default passwords, stores the database / RabbitMQ passwords and the API key in `dotnet user-secrets` (kept on your machine, never in the code), builds the backend and installs the app's packages. It has succeeded when you see `Setup finished`.

**Step 4. Run.** Open the `tools` folder and double-click **`start-app.cmd`**. The script starts the database, RabbitMQ, all services and the web app. Wait 1–2 minutes (longer the first time), then open **http://localhost:8081** in your browser.

**Step 5. Try it.** Click **Create an account** to register (or log in as Admin with `admin@treeo.local` / `Admin@12345`), open the **AI** tab and ask "Weekly plan for my Money Tree", then look at the **Community** tab.

**Automatic AI check (optional):** double-click `tools\test-ai.cmd`. The script restarts the services, runs the unit tests and asks the real AI some questions, and prints `TREEO AI WORKS` if everything is fine.

**Stop:** close the service windows and the `app` window. Next time, just repeat Step 4.

| Problem | Fix |
|---|---|
| `dotnet`, `node` or `docker` "is not installed" | Install the missing software from Part 1, open a **new terminal** and run Step 3 again. |
| Build reports `.slnx ... unrecognized` | The **.NET 10 SDK** is missing (check with `dotnet --list-sdks`). Install it and run again. |
| AI says *"missing API key"* | Run Step 3 again with your key, close the service windows and repeat Step 4. |
| AI says it is busy / too many requests | The free tier limits the number of questions per minute. Wait a moment and ask again. |
| `localhost:8081` does not open | Wait another minute and reload the page. Check the `app` window for errors. |

Details of each member's part (what was built and how the code works): [`HUONG-DAN.md`](HUONG-DAN.md) (Vietnamese).

---

## Part 2. Manual setup: get the code and create the `.env` file (not needed after Quick start)

**1. Clone the repository**

In GitHub Desktop: **File → Clone repository** → choose the team repository → choose a folder → **Clone**.

Open the cloned folder in VS Code (**File → Open Folder**).

**2. Create the `.env` file**

The `infra/` folder contains `.env.example`. Copy it to a new file named **`.env`** (starting with a dot, no extension):

```powershell
cd infra
copy .env.example .env
cd ..
```

**3. Set the passwords in `.env`**

Open `infra/.env` and replace the two placeholder values `doi_mat_khau_nay` ("change this password") with a password of your own (no spaces, no accents):

```
POSTGRES_USER=treeo
POSTGRES_PASSWORD=your_password
RABBITMQ_USER=treeo
RABBITMQ_PASSWORD=your_password
```

This password is **only used on your machine** and does not need to match anyone else's. `.env` is listed in `.gitignore`, so it never goes to GitHub.

> **Remember the PostgreSQL password:** PostgreSQL reads it only the first time the container starts. If you change `.env` later, see Common errors below.

---

## Part 3. Manual setup: run a service (not needed after Quick start)

### 3.1. Start the database and RabbitMQ

Open **Docker Desktop** and wait for **Engine running** in the bottom-left corner.

In VS Code, open a terminal (`Ctrl + ~`) in the project root:

```powershell
cd infra
docker compose up -d
cd ..
```

It has worked when you see `Container treeo-postgres Started` and `Container treeo-rabbitmq Started`. In Docker Desktop, the `infra` group shows a green dot.

From then on, opening Docker Desktop starts these two containers again automatically.

### 3.2. Set the database password for the Identity service (once)

```powershell
cd services/identity/Identity.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=identity_db;Username=treeo;Password=YOUR_POSTGRES_PASSWORD"
```

Replace `YOUR_POSTGRES_PASSWORD` with the `POSTGRES_PASSWORD` value in `infra/.env`.

The password is stored on your machine only, **not in the code**.
**Do not** put the password in `appsettings.Development.json`; leave the placeholder `DOI_THANH_POSTGRES_PASSWORD_TRONG_ENV` ("replace with the PostgreSQL password from .env") as it is.

### 3.3. Run the Identity service

Still in `services/identity/Identity.Api`:

```powershell
dotnet run
```

It has worked when you see:
```
Admin admin@treeo.local created.
Now listening on: http://localhost:5101
```

- The first run shows a line `fail: ... __EFMigrationsHistory` → **this is normal**, EF Core creates the tables.
- Opening `http://localhost:5101` in a browser gives 404 → **this is normal**, it is an API without web pages.
- Leave this terminal running. Press `Ctrl + C` to stop it.

### 3.4. Test the API

1. Open `services/identity/Identity.Api/Identity.Api.http`
2. Click **Send Request** above each request, in order from 1 to 9
3. Check the response in the right-hand panel

| Request | Expected result |
|---|---|
| 1. Register | `200` (clicking again gives `409` because the e-mail exists; ignore it) |
| 2. Log in as User | `200` |
| 3. Get `/me` | `200` |
| 4. User calls an Admin API | `403` – correct, a User has no permission |
| 5. Log out | `204` |
| 6. Reuse the logged-out token | `401` – correct, it has been revoked |
| 7. Log in as Admin | `200`, role is Admin |
| 8. Admin lists users | `200` |
| 9. Log out Admin | `204` |

---

## Daily workflow

1. Open Docker Desktop
2. GitHub Desktop: click **Fetch origin** / **Pull origin** to get the latest code
3. Create a branch for your task: **Current branch → New branch**, named like `feature/task-name`
4. Run the whole system: double-click `tools\start-app.cmd` (or run only the service you are working on with `dotnet run`)
5. When done: **Commit** → **Push** → **Create Pull Request** so the team can review before merging into `main`

**Do not commit directly to `main`.** Before committing, check that the file list does **not** contain `.env`, `bin/`, `obj/` or `.vs/`.

---

## Accounts and sign-in

- Test Admin account (local only): `admin@treeo.local` / `Admin@12345`. Change this password and `Jwt:Key` before any real deployment.
- Endpoints that need sign-in require the header `Authorization: Bearer <accessToken>`. Access tokens last 60 minutes, refresh tokens 7 days.
- Full API list for every service: [`docs/API.md`](docs/API.md).

---

## Local addresses

| Address | What it is |
|---|---|
| `http://localhost:8081` | **TreeO web app** |
| `http://localhost:5100` | **API Gateway** – single entry point used when the whole system runs in Docker (`EXPO_PUBLIC_GATEWAY_URL`) |
| `http://localhost:5100/health/all` | Checks whether every service is up |
| `http://localhost:5101` | Identity service (API) |
| `http://localhost:5103` | Garden (watering streak) |
| `http://localhost:5104` | Reminder (weather) |
| `http://localhost:5105` | Notification |
| `http://localhost:5106` | AI Assistant |
| `http://localhost:5107` | Forum |
| `http://localhost:5182` | Sensor (soil moisture + water pump) |
| `http://localhost:15672` | RabbitMQ management page; log in with the RabbitMQ user/password from `.env` |
| `localhost:5432` | PostgreSQL (not opened in a browser) |

`start-app.cmd` does not start the Gateway; the app then calls each service on its own port. To run the Gateway yourself: `cd services/gateway/Gateway.Api` then `dotnet run` (no database needed). To run **the whole system in Docker** instead of many terminals, see `docs/DEPLOY.md`.

---

## Common errors

| Error | Cause | Fix |
|---|---|---|
| `password authentication failed for user "treeo"` | The user-secrets password differs from the PostgreSQL password | Run `dev-setup.ps1` again (Quick start, Step 3) to reset it from `infra/.env`, or use the `dotnet user-secrets set` command in 3.2 |
| Same error although the password matches `.env` | `.env` was changed after PostgreSQL was created, so PostgreSQL still has the old password | `docker exec -it treeo-postgres psql -U treeo -d postgres -c "ALTER USER treeo WITH PASSWORD 'YOUR_PASSWORD';"` |
| `file is locked by "Identity.Api"` when building | The service is still running somewhere | Press `Ctrl + C` in the terminal running it, or `Get-Process Identity.Api \| Stop-Process` |
| Cannot connect to the database | Docker is not open or the container is not running | Open Docker Desktop and check that `treeo-postgres` has a green dot |
| No **Send Request** link in `.http` files | REST Client is not installed | Install the extension, then close and reopen the file |
| A container with a random name (e.g. `cranky_xxx`) appears in Docker | Run was clicked on an image | Delete it and keep only the `infra` group |

**Important:**
- Stop the database with `docker compose down` (in the `infra` folder); the data is kept.
- **Never use `docker compose down -v`**: `-v` deletes all database data.

---

## When you change models (add a column or table)

Stop the service first (`Ctrl + C`), then in that service's folder:

```powershell
dotnet ef migrations add ChangeName -o Data/Migrations
```

Commit the whole `Data/Migrations` folder. Teammates only need to pull and `dotnet run`; the tables update automatically.
