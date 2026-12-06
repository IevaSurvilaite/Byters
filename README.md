# LinkSpace starter

This repository contains the initial basic project structure for the LinkSpace mobile chat MVP:

- `backend/` — ASP.NET Core 10 API, EF Core/PostgreSQL data model, health endpoint, and SignalR hub.
- `mobile/` — Expo + React Native TypeScript app with an API health check and SignalR connection factory.
- `docker-compose.yml` — local PostgreSQL for development.
- `openapi.yaml` — LinkSpace MVP API contract for REST endpoints and SignalR events.

## Install tools

Install these on your development computer:

- **.NET 10 SDK** — install from [Microsoft's .NET 10 download page](https://dotnet.microsoft.com/download/dotnet/10.0). Install the SDK, not only the runtime.
- **Node.js 24 LTS** — install from [nodejs.org](https://nodejs.org/). Expo requires a supported modern Node.js version.
- **Docker Desktop** — install from [Docker Desktop](https://www.docker.com/products/docker-desktop/) and start it. Docker Compose is included.
- **Expo Go** — install from Google Play on the physical Android phone.

Android Studio and an emulator are not required when testing on a physical phone.

### Windows 10/11

1. Install the .NET 10 SDK from Microsoft's download page above. In PowerShell, confirm it is installed:

   ```powershell
   dotnet --info
   ```

2. Install Node.js 24 LTS from nodejs.org, then open a new PowerShell window and check:

   ```powershell
   node --version
   npm --version
   ```

3. Install and start Docker Desktop. If prompted, enable its WSL 2 backend and restart Windows. Confirm Docker is ready:

   ```powershell
   docker compose version
   ```

4. Install the EF migration tool:

   ```powershell
   dotnet tool install --global dotnet-ef --version "10.0.*"
   ```

   If PowerShell cannot find `dotnet-ef`, close and reopen the terminal so it picks up the .NET tools path.

### Ubuntu 24.04

Install .NET 10 SDK from Microsoft's apt repository:

```bash
sudo apt-get update
sudo apt-get install -y wget
wget https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb
sudo dpkg -i /tmp/packages-microsoft-prod.deb
rm /tmp/packages-microsoft-prod.deb
sudo apt-get update
sudo apt-get install -y dotnet-sdk-10.0
dotnet --info
```

Install Node.js 24 LTS with `nvm`:

```bash
curl -o- https://raw.githubusercontent.com/nvm-sh/nvm/v0.40.3/install.sh | bash
source ~/.bashrc
nvm install 24
nvm use 24
```

Install Docker Desktop for Linux from Docker's website, or use the Docker Engine and Compose packages provided by your Linux distribution. Start Docker before running the commands below.

Install the EF migration CLI after the SDK:

```bash
dotnet tool install --global dotnet-ef --version '10.0.*'
```

If `dotnet-ef` is not found after installation, add the .NET tools directory to your `PATH`:

```bash
export PATH="$PATH:$HOME/.dotnet/tools"
```

## Configure and run (Windows PowerShell)

Run these commands from the repository root in PowerShell.

1. Copy the environment template and edit it to set a local database password:

   ```powershell
   Copy-Item .env.example .env
   notepad .env
   ```

   Use a unique password for your own development database. Keep `.env` private and uncommitted; every developer should use their own local password. If you later use a shared database, distribute credentials through your team's approved secrets manager, not chat or source control.

2. Start PostgreSQL:

   ```powershell
   docker compose up -d db
   ```

   The database is published on host port `5433` by default to avoid conflict with PostgreSQL already using port `5432`. Change `POSTGRES_HOST_PORT` in `.env` if needed.

3. Set the API database connection and start the API:

   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5433;Database=linkspace;Username=linkspace;Password=YOUR_LOCAL_DB_PASSWORD"
   dotnet user-secrets set "Email:Smtp:Password" "YOUR_EMAIL_APP_PASSWORD" --project backend/src/LinkSpace.Api
   dotnet ef database update --project backend/src/LinkSpace.Api --startup-project backend/src/LinkSpace.Api
   dotnet run --project backend/src/LinkSpace.Api --urls http://0.0.0.0:5000
   ```

   Replace the database password placeholder with the same value as `POSTGRES_PASSWORD` in `.env`. Set `YOUR_EMAIL_APP_PASSWORD` to the app password for the configured SMTP account. Keep this PowerShell window open while running the API. Its health check is at `http://localhost:5000/health`; the development OpenAPI document is at `http://localhost:5000/openapi/v1.json`.

4. In a second PowerShell window, copy the mobile environment template and edit it:

   ```powershell
   Copy-Item mobile/.env.example mobile/.env
   notepad mobile/.env
   ```

   Set `EXPO_PUBLIC_API_URL=http://<computer-LAN-IP>:5000` in `mobile/.env`, then start Expo:

   ```powershell
   cd mobile
   npm install
   npx expo start
   ```

   Find your computer's Wi-Fi IPv4 address with `ipconfig`. Use the Wi-Fi adapter address, not `localhost`. Scan the QR code with Expo Go. The phone and computer must be on the same network, and Windows Firewall must allow the development server and port 5000. If Expo cannot load over LAN, try `npx expo start --tunnel`; the tunnel only delivers the JavaScript bundle, while API requests still connect directly to the URL in `mobile/.env`.

## Configure and run (Ubuntu)

1. Copy the local database settings and set a development-only password:

   ```bash
   cp .env.example .env
   openssl rand -hex 24
   ```

   Copy the random value printed by `openssl` into `POSTGRES_PASSWORD` in `.env`. This password is only for your local development database; keep `.env` uncommitted. Each developer should generate their own password. If your team later uses a shared database, provision separate credentials through your team's approved secret manager instead of sending passwords in chat or committing them.

2. Start PostgreSQL:

   ```bash
   docker compose up -d db
   ```

   If your user is not allowed to access Docker, prefix this command with `sudo`.
   PostgreSQL is published on host port `5433` by default, leaving a local PostgreSQL service on `5432` undisturbed. You can change `POSTGRES_HOST_PORT` in `.env` if needed.

3. Configure the API's connection string, apply the checked-in initial migration, then start the API:

   ```bash
   export ConnectionStrings__DefaultConnection='Host=localhost;Port=5433;Database=linkspace;Username=linkspace;Password=YOUR_LOCAL_DB_PASSWORD'
   dotnet user-secrets set "Email:Smtp:Password" "YOUR_EMAIL_APP_PASSWORD" --project backend/src/LinkSpace.Api
   dotnet ef database update --project backend/src/LinkSpace.Api --startup-project backend/src/LinkSpace.Api
   dotnet run --project backend/src/LinkSpace.Api --urls http://0.0.0.0:5000
   ```

   Substitute the database password used in `.env`. Set `YOUR_EMAIL_APP_PASSWORD` to the app password for the configured SMTP account. The `dotnet user-secrets` value stays on your development computer and must not be committed. The API health check is at `http://localhost:5000/health`; the development OpenAPI document is at `http://localhost:5000/openapi/v1.json`.

4. Find the computer's Wi-Fi LAN address (for example, `ip addr` on Linux). Copy the mobile environment template, edit the address, then install and start the app:

   ```bash
   cp mobile/.env.example mobile/.env
   # Edit mobile/.env and set EXPO_PUBLIC_API_URL=http://<computer-LAN-IP>:5000
   cd mobile
   npm install
   npx expo start
   ```

   Scan the Expo QR code with Expo Go. The phone and computer must be on the same network, and the computer firewall must allow the Expo development port and TCP port 5000. If LAN discovery is blocked, try `npx expo start --tunnel`. Expo's tunnel only delivers the JavaScript bundle; API requests still connect directly to the URL in `mobile/.env`.

   If the app cannot reach the API, first open `http://<computer-LAN-IP>:5000/health` in the phone's browser and confirm `EXPO_PUBLIC_API_URL` uses the computer's current LAN IP, not `localhost`. Restart Expo after changing `.env`. When using a phone hotspot, the phone may not be able to reach devices connected to its hotspot; if the health URL does not open, try a shared Wi-Fi router or a separate secure tunnel for the API.

## Useful commands

```bash
dotnet build backend/LinkSpace.sln
npm --prefix mobile run typecheck
docker compose down
```

`docker compose down` stops the database but keeps its named volume. Use `docker compose down -v` only when you intentionally want to delete all local database data.

## Implementation direction

Keep the server a modular monolith, organized by auth/users, conversations/channels, messages, files, and realtime. Enforce access rules and uniqueness in both application logic and PostgreSQL where applicable. In particular, keep private-chat participant IDs in canonical order, enforce one channel owner, and use `(sender_id, client_message_id)` to prevent duplicate messages on retry.

