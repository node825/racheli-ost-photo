# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Scope

This file covers the repository root only: npm scripts, `scripts/`, `seed/`, `tools/`, `deploy/`, `docs/design/` and `.github/workflows/`.

RacheliOstPhoto is a photographer's public website plus admin area: a .NET 10 API and a React 19 client, Hebrew first (RTL) with an English version.

## Commands

Run everything from the repository root. Requires .NET SDK 10.0.x (`global.json`) and Node 22 or newer (`.nvmrc`; CI runs 22 and 24).

```
npm install
npm run dev          # API on :5000 and site on :5173, hot reload
npm run build
npm run test
npm run lint         # verifies only, does not fix: dotnet format, ESLint, Prettier
npm run check        # repository checks (check:hebrew, check:domain)
npm run gen:api      # regenerates the client's API types; the API must be running
npm run reset:db     # deletes the local database; stop the API first, the next start migrates and reseeds
```

`dev`, `build`, `test` and `lint` each have `:api` and `:client` variants.

Running a single test:

```
npm run test:api -- --filter "FullyQualifiedName~PrefixMap"
npm run test:client -- SharePhotoButton          # by file name
npm run test:client -- -- -t "test name"         # by test name; flags need the second --
```

CI runs `check`, `lint`, `build`, `test`, in that order.

## Repository-wide rules

- **Chat in any language, write files in English.** The user may write to the agent in any language; reply in the language they use. Code, comments, documentation and agent context files (`CLAUDE.md`, `AGENTS.md`) are always in English, whatever the language of the conversation.
- **No Hebrew outside the allowed files.** `check:hebrew` fails on any Hebrew character in `.cs`, `.ts`, `.tsx`, `.json` or `.md` files, including this one. Only the client's Hebrew locale file, `seed/*.json` and `docs/design/` are exempt.
- **The Domain project has no package or project references.** `check:domain` enforces this.
- Line endings are LF on every OS (`.gitattributes`).

## Seed data (`seed/`)

The API loads these files into an empty database only, so edits take effect locally after `npm run reset:db`. Display text comes in `*He` / `*En` pairs. The content is placeholder data, and every photo starts unpublished, so an empty-looking public gallery is expected on a fresh database.

`media-import-map.json` is not seed content: it maps file-name prefixes to category slugs for the media import tool.

## Media import tool (`tools/MediaImport`)

A console app that turns a folder of original images into three WebP variants per image plus unpublished photo rows:

```
npm run import:media -- --source <folder> --dry-run    # prints the plan, writes nothing
```

- It reuses the API's Infrastructure layer for image processing, storage and persistence; change that behaviour there, not in the tool.
- The `tools/Directory.*` files are shims that import the API solution's build settings and central package versions. Do not define versions in `tools/`.
- It needs categories in the database, so run `npm run dev` once before the first import.
- Exit code 2 means it finished but skipped some files.

## Deployment (`deploy/`, `.github/workflows/`)

**A push to `main` deploys to production** once CI passes. `deploy.yml` builds a self-contained API, the site and an EF Core migration bundle, uploads them over SSH as a new release, and runs `deploy/activate-release.sh` on the server: back up the database, migrate, switch the `current` symlink, restart, check `/health`, and restore the previous release if unhealthy.

- The automatic rollback restores the release but not the database; after a schema change, the matching `app.db.before-<id>` copy must be restored by hand.
- The API does not apply migrations itself in Production; only the bundle does.
- `TARGET_RUNTIME` in `deploy.yml` must match the server's CPU (currently `linux-arm64`).
- Production settings and secrets live in `/etc/racheli/api.env` on the server, not in the repository.

Server setup and operations are in `deploy/README.md`.

## Visual design (`docs/design/`)

The approved design and the source of truth for look and feel: `tokens.css`, `foundations/` and one HTML reference per screen in `screens/`. Use the HTML as a reference for sizes, colours and spacing, not as code to copy. `docs/design/README.md` lists the rules every screen must keep, such as asymmetric corner radii, a single accent colour for buttons, no icon libraries and 44 px touch targets.
