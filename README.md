# RacheliOstPhoto

Public website and admin area for children's photographer Racheli Ostrov, built as a course reference implementation of Clean Architecture: a .NET 10 API (Minimal APIs, EF Core 10 with SQLite, Serilog, JWT) and a React 19 client (TypeScript, Vite, Tailwind 4, TanStack Query, i18next; Hebrew first with RTL, plus an English version).

The repository has two parts that talk only over HTTP/JSON with an OpenAPI contract:

- `src/server`: four projects, `RacheliOstPhoto.Domain`, `Application`, `Infrastructure` and `Api`, with dependencies pointing inward. The `Api` process also serves the photos.
- `src/client`: the public site (seven screens) and the admin area (login plus five screens) in one Vite application.

Everything in the repository is English except the Hebrew UI strings in `src/client/src/i18n/locales/he.json` and the seed data in `seed/*.json`.

## Three-minute guide

Prerequisites: .NET SDK 10.0 and Node.js 22 LTS or newer (CI runs 22 and 24). Git is recommended; a ZIP download also works. No database server, no Docker.

```
git clone <repo-url> racheli-ost-photo
cd racheli-ost-photo
npm install
npm run dev
```

`npm install` installs the client workspace and the root helper scripts. `npm run dev` starts the API and the Vite dev server together with colour-coded output. On first start the API creates `app.db`, applies the migrations, seeds the demo content and prints the URLs and the admin email.

The first start takes a few minutes while NuGet packages download. Vite prints its URL within seconds, but until the API is up the site shows a "no connection to the server" message. Wait for the line `RacheliOstPhoto API is listening on http://localhost:5000`, then refresh the page.

| What                      | URL                                          |
| ------------------------- | -------------------------------------------- |
| Public site (Hebrew)      | `http://localhost:5173/he`                   |
| Public site (English)     | `http://localhost:5173/en`                   |
| Admin login               | `http://localhost:5173/admin/login`          |
| API                       | `http://localhost:5000`                      |
| Interactive API reference | `http://localhost:5000/scalar/v1`            |
| OpenAPI document          | `http://localhost:5000/openapi/v1.json`      |
| Health (JSON, page)       | `http://localhost:5000/health`, `/health/ui` |

Scalar, the OpenAPI document and `GET /api/v1/dev/throw` (a forced 500 that demonstrates the error contract) exist in Development only.

### Admin login

Email `admin@example.com`. The password is the value of `Seed:AdminPassword` in `src/server/RacheliOstPhoto.Api/appsettings.Development.json`; copy it from there and never paste it into code, tests, logs or documentation. Five wrong attempts lock the account for fifteen minutes; the login screen shows the countdown.

The seed content is placeholders: six categories, 85 photo rows without files, three packages, testimonials and FAQ items. Every photo starts unpublished, so the public gallery shows pastel placeholders until you upload photos in the admin and publish them.

## Scripts

All scripts run from the repository root.

| Script                                      | Does                                                                                                                                                                                                                                               |
| ------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `npm run dev`                               | API (`dotnet watch`) and client (Vite) with hot reload, through `concurrently`                                                                                                                                                                     |
| `npm run dev:api`, `npm run dev:client`     | Each side alone                                                                                                                                                                                                                                    |
| `npm run build`                             | `dotnet build -c Release` of the solution, then `vite build`                                                                                                                                                                                       |
| `npm run build:api`, `npm run build:client` | Each side alone                                                                                                                                                                                                                                    |
| `npm run test`                              | `dotnet test` (Domain, Application, Infrastructure, MediaImport and API integration tests), then `vitest run`                                                                                                                                      |
| `npm run test:api`, `npm run test:client`   | Each side alone                                                                                                                                                                                                                                    |
| `npm run lint`                              | `dotnet format --verify-no-changes`, then ESLint and `prettier --check` on the client                                                                                                                                                              |
| `npm run lint:api`, `npm run lint:client`   | Each side alone                                                                                                                                                                                                                                    |
| `npm run gen:api`                           | Regenerates `src/client/src/api/generated/openapi.d.ts` from the running API's `/openapi/v1.json` (start the API first)                                                                                                                            |
| `npm run reset:db`                          | Deletes `app.db` (and its `-shm` and `-wal` files); the next API start migrates and seeds again                                                                                                                                                    |
| `npm run import:media -- <args>`            | Runs the media import tool (see below)                                                                                                                                                                                                             |
| `npm run check`                             | Repository checks, added with the CI workflow: `npm run check:hebrew` (no Hebrew characters outside `he.json`, `seed/*.json` and `docs/design/`) and `npm run check:domain` (`Domain` has no package references). CI runs the same |
| `dotnet tool restore`                       | Restores `dotnet-ef` as a local tool from `.config/dotnet-tools.json`                                                                                                                                                                              |

## Media import tool

`tools/MediaImport` turns a folder of original JPG, PNG or WebP files into three WebP variants per image (400, 1200 and 2000 px on the long edge, quality 82, metadata removed) and unpublished `Photo` rows. The category comes from the file-name prefix through `seed/media-import-map.json`; unmatched files go to `family`. Originals are never copied or served.

```
npm run import:media -- --source <folder> [options]
npm run import:media -- <folder> [options]

--source <folder>       Folder with the originals (top level only). Required.
--map <file>            Prefix-to-slug mapping. Default: seed/media-import-map.json
--media-root <folder>   Where {variant}/{storageKey}.webp are written. Default: src/server/RacheliOstPhoto.Api/media
--connection <string>   SQLite connection string. Default: Data Source=src/server/RacheliOstPhoto.Api/app.db
--dry-run               Print the plan (file, slug, kept name, sort order) and write nothing.
--help                  Show this text.
```

Relative paths resolve from the repository root. Exit codes: 0 success, 1 usage or fatal error, 2 finished but some files were skipped (the report lists each skipped file with its reason). Run with `--dry-run` first; it needs neither the database nor the media folder. Imported photos appear in the admin Photos screen as unpublished and reach the public site only after you publish them.

## Production notes

The step-by-step VPS deployment (Caddy, systemd, GitHub Actions deploy on every green push to `main`) is in [`deploy/README.md`](deploy/README.md). The settings below are what it writes to the server's environment file.

The values in `appsettings.Development.json` are for local use only. In Production every secret comes from the environment (ASP.NET Core maps `Section__Key` to `Section:Key`):

| Variable                      | Value                                                                                     |
| ----------------------------- | ----------------------------------------------------------------------------------------- |
| `ASPNETCORE_ENVIRONMENT`      | `Production`                                                                              |
| `Jwt__Secret`                 | A random string of at least 32 characters; the host refuses to start without it           |
| `Cors__AllowedOrigins__0`     | The site origin, for example `https://www.example.com`                                    |
| `Media__RootPath`             | A writable folder for the WebP variants, outside the deployment folder so deploys keep it |
| `Seed__Enabled`               | `false` (the seed is demo content; create the admin user once, then turn seeding off)     |
| `ConnectionStrings__Default`  | `Data Source=/path/to/app.db`                                                             |
| `VITE_API_URL` (client build) | The API origin, set when running `npm run build:client`                                   |

The API does not apply migrations in Production. Run them explicitly before starting the new version:

```
dotnet tool restore
dotnet ef database update --project src/server/RacheliOstPhoto.Infrastructure --startup-project src/server/RacheliOstPhoto.Api
```

To add a migration during development: `dotnet ef migrations add <Name> --project src/server/RacheliOstPhoto.Infrastructure --startup-project src/server/RacheliOstPhoto.Api --output-dir Persistence/Migrations`.

Serve the built client (`src/client/dist`) from any static host and point `VITE_API_URL` at the API. Logs go to the console and to `logs/app-<date>.log` next to the API (daily rolling, 14 days, compact JSON); `GET /health` reports the database and the media folder. On Linux hosts the SkiaSharp native package is referenced automatically.

## Troubleshooting

| Symptom                                                                                                          | Fix                                                                                                                                                                                                                                                                                                                                                                                              |
| ---------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Port in use: "Failed to bind to address http://localhost:5000", or Vite: "Port 5173 is already in use"           | Something else is listening. Find it with `netstat -ano \| findstr :5000` (Windows) or `lsof -i :5000` (macOS, Linux) and stop it, or start the API on another port: `ASPNETCORE_URLS=http://localhost:5050 npm run dev:api` and set `VITE_API_URL=http://localhost:5050` in `src/client/.env.local`. On Windows a previous API may still be running: `taskkill /F /IM RacheliOstPhoto.Api.exe`. |
| Old Node version: `npm install` fails with `EBADENGINE`, or `crypto.randomUUID` and `import.meta.dirname` errors | The root `package.json` requires Node 22 or newer. Check with `node -v`; install Node 22 LTS (or run `nvm use`, the repository has an `.nvmrc`), delete `node_modules` and run `npm install` again.                                                                                                                                                                                              |
| Locked `app.db`: "database is locked" or "unable to open database file"                                          | A previous API process still holds the file, or a SQLite browser has it open. Stop the other process (see the port item), close the browser tool, then retry. To start over: stop the API and run `npm run reset:db`; the next start recreates and seeds the database.                                                                                                                           |
| Missing .NET SDK: "The command could not be loaded" or "A compatible .NET SDK was not found"                     | Install .NET SDK 10.0 from the Microsoft download page and reopen the terminal. `global.json` pins 10.0.100 with `rollForward: latestFeature`, so any 10.0.x SDK works; check with `dotnet --list-sdks`.                                                                                                                                                                                         |
| Windows path length: `npm install` or `dotnet build` fails with "path too long" or `ENAMETOOLONG`                | Clone closer to the drive root (for example `C:\src\racheli-ost-photo`) and avoid non-ASCII folder names; enable long paths once with `git config --system core.longpaths true` and, as administrator, set `LongPathsEnabled` to 1 under `HKLM\SYSTEM\CurrentControlSet\Control\FileSystem`.                                                                                                     |

When something fails at runtime, every error response carries a `traceId`; search `logs/app-<date>.log` for it to find the matching log lines. `http://localhost:5000/health/ui` shows whether the database and the media folder are reachable.

## Screenshots

The thirteen screens are documented by the reference HTML in `docs/design/screens/` (`01-home.html` to `13-admin-content.html`); open any of them in a browser to see what the React implementation reproduces, and `docs/design/foundations/` for the palette, typography, vectors and mobile layout.

## Where to look

| Path           | What it is                                                                        |
| -------------- | --------------------------------------------------------------------------------- |
| `src/server`   | The .NET API: Domain, Application, Infrastructure and Api projects, plus tests    |
| `src/client`   | The React client: public site and admin area                                      |
| `docs/design/` | The visual design: tokens, foundations and one HTML reference per screen          |
| `deploy/`      | VPS deployment: Caddy, systemd and the release scripts used by the deploy workflow |
| `tools/`       | The media import tool                                                             |
