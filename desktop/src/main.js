const { app, BrowserWindow, dialog, ipcMain, session, shell } = require("electron");
const path = require("path");
const fs = require("fs");
const { BackendManager } = require("./backendManager");
const { resolveProductionPaths, hasProductionAssets } = require("./paths");

const BACKEND_PORT = Number(process.env.BACKEND_PORT || 5295);
const isDev = !app.isPackaged && process.env.SMARTDISK_MODE !== "production";

const devUrl = (() => {
  try {
    const url = new URL(process.env.FRONTEND_DEV_URL || "http://localhost:5173");
    if (url.protocol !== "http:" || !["localhost", "127.0.0.1"].includes(url.hostname)) {
      throw new Error("Dev frontend URL must be a local http URL.");
    }
    return url.origin;
  } catch {
    return "http://localhost:5173";
  }
})();

const productionPaths = resolveProductionPaths(app);
const repoRoot = path.join(__dirname, "..", "..");
const backendManager = new BackendManager({
  port: BACKEND_PORT,
  isDev,
  backendExePath: productionPaths.backendExe,
  devProjectPath: path.join(repoRoot, "backend", "SmartDiskCleanup.API", "SmartDiskCleanup.API.csproj"),
  repoRoot,
});

let mainWindow = null;
let isQuitting = false;

function quitApp() {
  isQuitting = true;
  app.quit();
}

if (!app.requestSingleInstanceLock()) {
  app.quit();
} else {
  app.on("second-instance", () => {
    if (mainWindow && !mainWindow.isDestroyed()) {
      if (mainWindow.isMinimized()) mainWindow.restore();
      mainWindow.focus();
    }
  });

  app.whenReady().then(bootstrap).catch(async (err) => {
    await showErrorDialog("Startup failed", "The desktop application could not start.", err?.message || String(err));
    quitApp();
  });
}

function applyContentSecurityPolicy() {
  if (isDev) return;
  const backendUrl = backendManager.getBaseUrl();
  const csp = [
    "default-src 'self'",
    "script-src 'self'",
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self' data:",
    `connect-src 'self' ${backendUrl}`,
    "object-src 'none'",
    "base-uri 'none'",
    "frame-ancestors 'none'",
  ].join("; ");

  session.defaultSession.webRequest.onHeadersReceived((details, callback) => {
    callback({
      responseHeaders: {
        ...details.responseHeaders,
        "Content-Security-Policy": [csp],
      },
    });
  });
}

function isAllowedNavigation(url) {
  if (isDev) {
    try {
      const parsed = new URL(url);
      return parsed.origin === devUrl && !parsed.pathname.startsWith("/../");
    } catch {
      return false;
    }
  }
  // Only the packaged index.html (with optional hash routes) is allowed.
  try {
    const parsed = new URL(url);
    if (parsed.protocol !== "file:") return false;
    const filePath = decodeURIComponent(parsed.pathname.replace(/^\/(?=[A-Za-z]:)/, ""));
    return path.resolve(filePath).toLowerCase() === path.resolve(productionPaths.frontendIndex).toLowerCase();
  } catch {
    return false;
  }
}

async function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1360,
    height: 860,
    minWidth: 1100,
    minHeight: 720,
    backgroundColor: "#111827",
    title: "Smart Disk Cleanup & Storage Analyzer",
    webPreferences: {
      preload: path.join(__dirname, "preload.js"),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
      webSecurity: true,
    },
    show: false,
  });

  mainWindow.once("ready-to-show", () => {
    if (mainWindow && !mainWindow.isDestroyed()) mainWindow.show();
  });

  mainWindow.webContents.setWindowOpenHandler(({ url }) => {
    // Only allow opening http/https links externally.
    if (/^https?:\/\//i.test(url)) {
      shell.openExternal(url).catch(() => {});
    }
    return { action: "deny" };
  });

  mainWindow.webContents.on("will-navigate", (event, url) => {
    if (!isAllowedNavigation(url)) event.preventDefault();
  });

  mainWindow.webContents.on("did-fail-load", async (_event, errorCode, errorDescription, validatedURL, isMainFrame) => {
    if (!isMainFrame) return;
    await showErrorDialog(
      "Failed to load interface",
      "The application interface could not be loaded.",
      `${errorDescription || "Unknown error"} (code ${errorCode})\n\n${validatedURL}`
    );
  });

  if (isDev) {
    await mainWindow.loadURL(devUrl);
  } else {
    if (!fs.existsSync(productionPaths.frontendIndex)) {
      throw new Error(
        `Built frontend not found at ${productionPaths.frontendIndex}. Run "npm --prefix desktop run prepare:assets" first.`
      );
    }
    await mainWindow.loadFile(productionPaths.frontendIndex);
  }

  mainWindow.on("closed", () => {
    mainWindow = null;
  });
}

function registerIpcHandlers() {
  ipcMain.handle("app:getInfo", () => ({
    name: app.getName(),
    version: app.getVersion(),
    isPackaged: app.isPackaged,
    platform: process.platform,
  }));

  ipcMain.handle("app:getBackendUrl", () => backendManager.getBaseUrl());
}

async function showErrorDialog(title, message, detail, buttons = ["Retry", "Quit"]) {
  const { response } = await dialog.showMessageBox({
    type: "error",
    title,
    message,
    detail,
    buttons,
    defaultId: 0,
    cancelId: buttons.length - 1,
  });
  return buttons[response] || "Quit";
}

async function ensureBackendWithRetry() {
  while (true) {
    try {
      await backendManager.start();
      return;
    } catch (err) {
      console.error("Backend startup failed:", err?.message || err);
      const action = await showErrorDialog(
        "Local backend unavailable",
        "The local Smart Disk Cleanup backend could not be started.",
        `${err?.message || String(err)}\n\nMake sure local MongoDB is running at mongodb://localhost:27017, then retry.`
      );
      if (action !== "Retry") {
        quitApp();
        return;
      }
    }
  }
}

async function handleUnexpectedBackendExit({ code, signal, log }) {
  if (isQuitting || !mainWindow || mainWindow.isDestroyed()) return;
  const action = await showErrorDialog(
    "Local backend stopped",
    "The local Smart Disk Cleanup backend stopped unexpectedly.",
    `Exit status: ${code ?? signal ?? "unknown"}${log ? `\n\nRecent output:\n${log}` : ""}`,
    ["Restart backend", "Quit"]
  );
  if (action !== "Restart backend") {
    quitApp();
    return;
  }
  await ensureBackendWithRetry();
  if (!isQuitting && mainWindow && !mainWindow.isDestroyed()) {
    mainWindow.reload();
  }
}

backendManager.onUnexpectedExit = (info) => {
  handleUnexpectedBackendExit(info).catch((err) => console.error("Backend recovery failed:", err));
};

async function bootstrap() {
  registerIpcHandlers();
  applyContentSecurityPolicy();

  await ensureBackendWithRetry();
  if (isQuitting) return;
  await createWindow();

  app.on("activate", () => {
    if (BrowserWindow.getAllWindows().length === 0) {
      createWindow().catch((err) => console.error("Window creation failed:", err));
    }
  });
}

// before-quit cannot await async cleanup; defer actual termination until the backend stops.
app.on("before-quit", (event) => {
  if (isQuitting) return;
  event.preventDefault();
  isQuitting = true;
  backendManager
    .stop()
    .catch((err) => console.error("Backend shutdown failed:", err))
    .finally(() => app.quit());
});

app.on("window-all-closed", () => {
  if (process.platform !== "darwin") {
    app.quit();
  }
});
