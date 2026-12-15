// Deletes the SQLite database so the API recreates, migrates and reseeds it on the next start.
// Usage: npm run reset:db
import { existsSync, rmSync } from "node:fs";
import { resolve } from "node:path";

const apiDir = resolve(import.meta.dirname, "..", "src", "server", "RacheliOstPhoto.Api");
const files = ["app.db", "app.db-shm", "app.db-wal"];

let removed = 0;
for (const name of files) {
  const file = resolve(apiDir, name);
  if (existsSync(file)) {
    rmSync(file);
    removed += 1;
    console.log(`removed ${file}`);
  }
}

console.log(
  removed === 0
    ? "No database file found; nothing to reset."
    : "Database removed. Run `npm run dev` to recreate and reseed it.",
);
