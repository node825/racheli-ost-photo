// Fails when the Domain project references a package or another project.
// Domain is the innermost layer: everything depends on it, it depends only on the base class library.
// Usage: npm run check:domain
import { readFileSync } from "node:fs";
import { resolve } from "node:path";

const csproj = resolve(
  import.meta.dirname,
  "..",
  "src",
  "server",
  "RacheliOstPhoto.Domain",
  "RacheliOstPhoto.Domain.csproj",
);

// XML comments may describe the rule in words; only real elements count.
const xml = readFileSync(csproj, "utf8").replace(/<!--[\s\S]*?-->/g, "");
const references = [...xml.matchAll(/<(PackageReference|ProjectReference)\b[^>]*>/gi)].map((match) => match[0].trim());

if (references.length > 0) {
  console.error(`RacheliOstPhoto.Domain.csproj must not reference packages or projects, but it contains ${references.length}:`);
  for (const reference of references) {
    console.error(`  ${reference}`);
  }
  process.exit(1);
}

console.log("RacheliOstPhoto.Domain.csproj has no package or project references.");
