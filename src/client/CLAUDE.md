# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Scope

This file covers `src/client`: the React 19 public site and admin area, built as one Vite application. The root `CLAUDE.md` covers the root npm scripts, the no-Hebrew rule, deployment and `docs/design/`.

## Commands

From `src/client` (the root `*:client` scripts wrap these):

```
npm run dev                        # Vite on :5173 (strict port); needs the API on :5000
npm run build                      # tsc -b, then vite build; the only script that type-checks
npm test                           # vitest run, once
npm test -- SharePhotoButton       # one test file, by name
npm test -- -t "same keys"         # by test name
npm run test:watch
npm run lint                       # ESLint only
npm run format                     # Prettier, writes; CI also runs format:check, which includes .md files
npm run gen:api                    # regenerates src/api/generated/openapi.d.ts from the running API
```

`VITE_API_URL` (default `http://localhost:5000`) is the API origin. It is fixed at build time; override it locally in `.env.local`.

## Data flow

Each layer uses only the one below it:

```
features/ (pages)  ->  hooks/ (TanStack Query)  ->  services/ (one per API resource)  ->  api/http-client.ts
```

- **`api/http-client.ts` is the only module that calls the API**: `request` (fetch) and `upload` (XHR, for progress). It adds the bearer token, `Accept-Language` and a correlation id, and turns every failure into an `ApiError` (`lib/api-error.ts`). Status 0 means the server was not reached. `lib/share-photo.ts` fetches a media file directly; that is not an API call.
- **Types are generated.** `types/api.ts` gives friendly names to the OpenAPI schemas. Never write a DTO by hand or edit `api/generated/`; after a server contract change run `gen:api` and follow the compiler errors.
- **Query keys live only in `api/query-keys.ts`.** Responses are localised, so the language is part of nearly every key. Mutations invalidate the language-free prefix (`.root` or `.all`), which drops both languages.
- **An admin mutation invalidates every cache it affects**, the public one included: a photo change touches admin photos, public photos, categories and the dashboard. Each `useAdmin*.ts` has one `invalidate...Caches` function or equivalent; extend that rather than invalidating in components.
- **State:** server data stays in TanStack Query. Zustand holds only the session (`auth.store.ts`) and small UI state (`ui.store.ts`).
- Media URLs arrive relative to the API origin; pass them through `mediaUrlFor` (`lib/env.ts`).

### Loading and errors

Most read hooks use `useSuspenseQuery`, so the component calling them must sit inside a `QueryBoundary`, which shows the skeleton, the error state and "try again". Use a plain `useQuery` where suspending would be wrong: the layout shell (`useOptionalSiteSettings`, `useDashboardBadge`) and filtered admin lists that keep the previous rows on screen (`useAdminPhotos`).

Queries do not retry 4xx answers and retry other failures twice; mutations never retry.

## Routing and language

Routes are in `app/router.tsx`. Pages are lazy-loaded by **export name** through the `page()` helper, so renaming a page component means updating the string there.

|                     | Public site                         | Admin                                      |
| ------------------- | ----------------------------------- | ------------------------------------------ |
| URL                 | `/:lang/...` (`/he`, `/en`)         | `/admin/...`, no language segment          |
| Language comes from | the URL                             | `ui.store`, saved in localStorage          |
| Applied by          | `LanguageLayout`                    | `AdminRoot`                                |
| Language hook       | `useLanguage`                       | `useCurrentLanguage`                       |
| On language change  | the tree remounts (keyed by `lang`) | no remount; do not add a `key` (see below) |

- Remounting the admin tree while a suspense query is pending sends React into an endless re-suspend loop.
- Build public links with `useLocalizedPath()`, never with a literal `/he` or `/en`.

## Admin session

- `configureAuth` (called in `main.tsx`) connects the auth store and the router to the HTTP client. It receives the router as a parameter to avoid an import cycle.
- A 401 on a request that **carried a token** means the session ended: sign out and redirect to login. A 401 without a token is a wrong password and belongs to the login form, which is why `useLogin` signs out before sending the request.
- `RequireAuth` decides once, on mount. Later endings are handled by `useLogout` or the 401 handler, each of which navigates itself.
- The login URL and its `reason` parameter are defined in `lib/auth-redirect.ts`.

## Text and translations

- All display text goes through `t()`, with keys in both `i18n/locales/he.json` and `en.json`; `locales.test.ts` fails if the key sets differ. Hebrew plurals also use `_two` and `_many`.
- Headings rendered by `DancingHeading` use mini-markup in the locale string: `[x]` is a rotated coloured letter, `*word*` a light highlight, a newline a line break.
- Format prices and dates with `lib/format.ts`.

## Forms

React Hook Form with a Zod schema. Public and login schemas are in `schemas/`; admin schemas sit next to their screen as `*.schema.ts`.

- **Zod messages are error codes, not text** (`booking.phone.invalid`), the same codes the server's validators emit, so either side renders the same sentence. Limits and patterns mirror the server's Domain and validators; change both together.
- Shared codes are translated under `errors`. Codes of a single admin screen live under `admin.<screen>.errors`, read by that screen's helper (`catalog-errors.ts`, `form-errors.ts`, `photo-errors.ts`, `bookingErrors.ts`). A new server error code needs a translation in one of these places.
- On a 400, put `ApiError.fieldErrors` on the matching form fields; show anything else as a form-level message.
- Wrap controls in `FormField` and spread `fieldAria(...)` on the control, so errors are announced.

## Components

- `components/ui/` holds shadcn-style primitives (Radix, `cva`, `cn`), `components/common/` the shared site components, `features/<area>/` the screens with their private parts.
- Import `toast` from `@/components/ui/toaster`. Both layouts already host a `Toaster`.
- Reordering uses `useDragReorder` with `ReorderControls`, which adds move up/down buttons for keyboard and touch; there is no drag-and-drop library.
- Log through `lib/logger.ts`, not `console`: in Production its `error` entries are also sent to the server log.

## Visual style

Before building or changing a screen, open its reference in `docs/design/screens/`.

- **Tokens:** Tailwind 4 has no config file here. The theme is the `@theme` block in `styles/globals.css`, based on `docs/design/tokens.css` with shorter names (`--color-pastel-sage` there is `bg-sage` here). Use token classes; hex values belong only in SVG shapes and gradients.
- **Colour:** text is `ink`, `ink-soft` or `ink-muted`, never black. `accent` is the one button colour. Pastels are for backgrounds, badges and vectors, not text; the exception is `lilac` on the dark admin sidebar. `plum`, `sea` and `apricot` are for `DancingHeading` letters and highlights, plus a few large headings and figures (FAQ sections, About statistics); do not use them for buttons or body text.
- **Status badges:** pastel background with ink text. Reuse `BookingStatusChip` and the catalog's `StatusBadge`.
- **Type:** use the classes from `globals.css` (`display-1` to `display-3`, `eyebrow`, `lead`, `nav-link`). Fonts are `font-display` (headings), `font-label` (navigation, labels) and the default body font, weight 300 with 600 for emphasis.
- **Shape:** cards have one large asymmetric corner over a small radius, for example `rounded-[28px] rounded-ee-[70px]`. Buttons and badges are full pills. Surfaces are flat: no shadows.
- **Layout:** `container-content` is the page column. Write phone styles first, then `sm:` and `lg:`. There is no dark mode.
- **Both directions must work.** Use logical utilities (`ms-`, `pe-`, `start-`, `text-start`, `rounded-ee-`), not left/right ones, and mirror directional glyphs with `rtl:-scale-x-100`. Arrow keys follow the reading direction (see `Lightbox.tsx`).
- **Buttons:** use `Button` with its `variant` and `size`, and `asChild` around a `Link`. Touch targets are at least 44 px.
- **Illustrations:** no icon library. Use `Vectors.tsx` and `Backgrounds.tsx`; decorative SVGs are `aria-hidden`.
- Merge classes with `cn()`, with the caller's `className` last. Inline `style` is only for values known at run time, such as a photo's dominant colour.

## Code style

- Prettier: single quotes, semicolons, trailing commas, 100 columns, sorted Tailwind classes (also inside `cn` and `cva`).
- Import across folders with `@/`, and with `./` inside the same folder. ESLint enforces import groups, alphabetical order and `import type`.
- Components are named `function` declarations with named exports, not arrow functions or `React.FC`. Props are an `interface` named `<Component>Props`.
- No `enum` and no `any`: use string unions or `as const` objects.
- `noUncheckedIndexedAccess` is on: indexing an array gives `T | undefined`.
- Comments explain why, in full English sentences; exported items usually have a short `/** */` description.

## Tests

Vitest with Testing Library in jsdom; test files sit next to the code. Globals are off, so import `describe`, `it`, `expect` and `vi` from `vitest`.

- Screen tests render the real routes and replace only `fetch`, answering by path and method. Helpers are in `src/test/`: `public-app.tsx` (fixtures, `jsonResponse`, `renderPublicApp`) and `fake-xhr.ts` (uploads).
- Create a fresh client with `createQueryClient()`; never use the app's shared `queryClient`.
- Assert text through `i18next.t(...)`: Hebrew literals fail lint in tests too.
- Stores and storage outlive a test. Reset them in `beforeEach`: clear localStorage and sessionStorage, `signOut()`, and `applyLanguage(DEFAULT_LANGUAGE)`.
- `test/setup.ts` strips `AbortSignal` from requests, so request cancellation cannot be tested through `fetch`.
