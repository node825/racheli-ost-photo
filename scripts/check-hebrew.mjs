// Fails when a Hebrew character appears in a source or documentation file.
// Display text belongs in src/client/src/i18n/locales/he.json and seed/*.json; everything else stays English.
// docs/design/** is also exempt (approved design inputs, not deliverables).
// Complements the client ESLint rule src/client/eslint/no-hebrew.js, which only sees .ts/.tsx files.
// Usage: npm run check:hebrew
import { readdirSync, readFileSync } from "node:fs";
import { relative, resolve, sep } from "node:path";

const root = resolve(import.meta.dirname, "..");

const CHECKED_EXTENSIONS = new Set([".cs", ".ts", ".tsx", ".json", ".md"]);
const SKIPPED_DIRECTORIES = new Set([".git", "node_modules", "bin", "obj", "dist", "coverage", "logs", "media"]);

// Paths are compared with forward slashes, relative to the repository root.
const ALLOWED_FILES = new Set(["src/client/src/i18n/locales/he.json"]);
const ALLOWED_PREFIXES = ["docs/design/"];
const SEED_JSON = /^seed\/[^/]+\.json$/;

// The Hebrew Unicode block (U+0590 to U+05FF), built from character codes so this file passes its own check.
const HEBREW_CHARACTERS = new RegExp("[" + String.fromCharCode(0x0590) + "-" + String.fromCharCode(0x05ff) + "]");

function isAllowed(path) {
  return ALLOWED_FILES.has(path) || ALLOWED_PREFIXES.some((prefix) => path.startsWith(prefix)) || SEED_JSON.test(path);
}

function* walk(directory) {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const full = resolve(directory, entry.name);
    if (entry.isDirectory()) {
      if (!SKIPPED_DIRECTORIES.has(entry.name)) {
        yield* walk(full);
      }
    } else if (entry.isFile()) {
      yield full;
    }
  }
}

const findings = [];
let checked = 0;

for (const file of walk(root)) {
  const extension = file.slice(file.lastIndexOf(".")).toLowerCase();
  if (!CHECKED_EXTENSIONS.has(extension)) {
    continue;
  }
  const path = relative(root, file).split(sep).join("/");
  if (isAllowed(path)) {
    continue;
  }
  checked += 1;
  const lines = readFileSync(file, "utf8").split("\n");
  lines.forEach((line, index) => {
    if (HEBREW_CHARACTERS.test(line)) {
      findings.push(`${path}:${index + 1}`);
    }
  });
}

if (findings.length > 0) {
  console.error(`Hebrew characters found in ${findings.length} line(s) outside the allowed files:`);
  for (const finding of findings) {
    console.error(`  ${finding}`);
  }
  console.error("Move the text to src/client/src/i18n/locales/he.json or seed/*.json.");
  process.exit(1);
}

console.log(`No Hebrew characters in ${checked} checked files.`);
