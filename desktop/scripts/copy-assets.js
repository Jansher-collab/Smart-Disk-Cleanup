const fs = require("fs");
const path = require("path");

const desktopDir = path.resolve(__dirname, "..");
const repoRoot = path.resolve(desktopDir, "..");
const target = process.argv[2];

const mappings = {
  frontend: {
    from: path.join(repoRoot, "frontend", "dist"),
    to: path.join(desktopDir, "resources", "frontend"),
  },
  backend: {
    from: path.join(repoRoot, "backend", "publish"),
    to: path.join(desktopDir, "resources", "backend"),
  },
};

function copyRecursive(from, to, skipExtensions) {
  const stat = fs.statSync(from);
  if (stat.isDirectory()) {
    fs.mkdirSync(to, { recursive: true });
    for (const entry of fs.readdirSync(from)) {
      copyRecursive(path.join(from, entry), path.join(to, entry), skipExtensions);
    }
    return;
  }
  if (skipExtensions.has(path.extname(from).toLowerCase())) return;
  fs.copyFileSync(from, to);
}

if (!mappings[target]) {
  console.error("Usage: node scripts/copy-assets.js <frontend|backend>");
  process.exit(1);
}

const { from, to } = mappings[target];
if (!fs.existsSync(from)) {
  console.error(`Source not found: ${from}`);
  process.exit(1);
}

fs.rmSync(to, { recursive: true, force: true });
copyRecursive(from, to, new Set([".pdb"]));
console.log(`Staged ${target} assets: ${from} -> ${to}`);
