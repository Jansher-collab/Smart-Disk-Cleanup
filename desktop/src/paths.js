const path = require("path");
const fs = require("fs");

/**
 * Resolves packaged/staging assets without depending on the repository layout.
 *
 * Packaged (electron-builder extraResources):
 *   <resources>/frontend/index.html
 *   <resources>/backend/SmartDiskCleanup.API.exe
 *
 * Unpackaged production staging (npm run prepare:assets):
 *   desktop/resources/frontend/index.html
 *   desktop/resources/backend/SmartDiskCleanup.API.exe
 */
function getResourceRoot(app, resourcesPath) {
  return app.isPackaged ? resourcesPath : path.join(__dirname, "..", "resources");
}

function resolveProductionPaths(app, resourcesPath = process.resourcesPath) {
  const root = getResourceRoot(app, resourcesPath);
  return {
    resourceRoot: root,
    frontendIndex: path.join(root, "frontend", "index.html"),
    backendExe: path.join(root, "backend", "SmartDiskCleanup.API.exe"),
  };
}

function hasProductionAssets(paths) {
  return fs.existsSync(paths.frontendIndex) && fs.existsSync(paths.backendExe);
}

module.exports = { resolveProductionPaths, hasProductionAssets };
