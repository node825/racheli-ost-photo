# AGENTS.md

Instructions for AI coding agents working in this repository. The full guidance is in the `CLAUDE.md` files, which apply to every agent, not only Claude Code. They are the single source of truth: update them, not this file, when a convention changes.

## Read before working

| Working on                                    | Read first                                     |
| --------------------------------------------- | ---------------------------------------------- |
| Anything                                      | `CLAUDE.md`                                    |
| The React client (`src/client`)               | `src/client/CLAUDE.md`                         |
| A screen's look and feel                      | `docs/design/README.md` and its HTML reference |
| Server setup or deployment                    | `deploy/README.md`                             |
| Local setup, or a problem running the project | `README.md`                                    |

## Essentials

- Run commands from the repository root. Before finishing, run what CI runs, in this order: `npm run check`, `npm run lint`, `npm run build`, `npm run test`.
- The user may chat in any language; reply in the language they use. Code, comments, documentation and agent context files (`CLAUDE.md`, `AGENTS.md`) are always in English. Hebrew characters outside the allowed files fail `npm run check`.
- Do not push to `main` unless explicitly asked: a push deploys to production once CI passes.
- Do not edit generated files, such as `src/client/src/api/generated/`. Regenerate them.
