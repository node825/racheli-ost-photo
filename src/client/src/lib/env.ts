// Typed access to the few environment values the client needs. Vite exposes only VITE_* variables.
const rawApiUrl = import.meta.env.VITE_API_URL as string | undefined;

export const env = {
  /** Origin of the API, without a trailing slash. */
  apiUrl: (rawApiUrl ?? 'http://localhost:5000').replace(/\/+$/, ''),
  isDevelopment: import.meta.env.DEV,
  isProduction: import.meta.env.PROD,
} as const;

/** Absolute URL for an API path such as `/api/v1/categories`. */
export function apiUrlFor(path: string): string {
  return `${env.apiUrl}${path.startsWith('/') ? path : `/${path}`}`;
}

/** The API returns media paths relative to its origin (`/media/thumb/{key}.webp`); this makes them absolute. */
export const mediaUrlFor = apiUrlFor;
