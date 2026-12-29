const { spawn } = require("child_process");
const http = require("http");
const path = require("path");

const MAX_LOG_CHARS = 6000;

/**
 * Owns the local ASP.NET Core backend lifecycle for the Electron shell.
 * - Waits for /health (including MongoDB availability) before resolving start().
 * - Terminates any spawned backend process tree on stop() or failed startup.
 * - Never leaves an orphaned process when startup times out.
 */
class BackendManager {
  constructor({ port, isDev, backendExePath, devProjectPath, repoRoot }) {
    const numericPort = Number(port);
    if (!Number.isInteger(numericPort) || numericPort < 1 || numericPort > 65535) {
      throw new Error(`Invalid BACKEND_PORT: ${port}`);
    }
    this.port = numericPort;
    this.isDev = Boolean(isDev);
    this.backendExePath = backendExePath;
    this.devProjectPath = devProjectPath;
    this.repoRoot = repoRoot;
    this.baseUrl = `http://127.0.0.1:${numericPort}`;
    this.process = null;
    this.ownsProcess = false;
    this.stopRequested = false;
    this.log = "";
    this.spawnError = null;
    this.onUnexpectedExit = null;
  }

  getBaseUrl() {
    return this.baseUrl;
  }

  async start() {
    this.stopRequested = false;
    this.log = "";
    this.spawnError = null;

    const initial = await this._checkHealth();
    if (initial.status === "healthy") {
      this.ownsProcess = false;
      return;
    }
    if (initial.status === "mongo-unavailable") {
      throw new Error(initial.message);
    }

    let command;
    let args;
    let cwd;

    if (this.isDev) {
      if (!this.devProjectPath) {
        throw new Error("Development backend project path is not configured.");
      }
      command = "dotnet";
      args = [
        "run",
        "--project",
        this.devProjectPath,
        "--no-launch-profile",
        "--urls",
        this.baseUrl,
      ];
      cwd = this.repoRoot || path.dirname(path.dirname(this.devProjectPath));
    } else {
      command = this.backendExePath;
      args = [];
      cwd = this.backendExePath ? path.dirname(this.backendExePath) : undefined;
      if (!command) {
        throw new Error("Production backend executable path is not configured.");
      }
    }

    this.process = spawn(command, args, {
      cwd,
      env: {
        ...process.env,
        ASPNETCORE_URLS: this.baseUrl,
        ASPNETCORE_ENVIRONMENT: this.isDev ? "Development" : "Production",
      },
      stdio: ["ignore", "pipe", "pipe"],
      windowsHide: true,
    });
    this.ownsProcess = true;
    const proc = this.process;

    const appendLog = (chunk) => {
      this.log = (this.log + chunk.toString("utf8")).slice(-MAX_LOG_CHARS);
    };
    proc.stdout?.on("data", appendLog);
    proc.stderr?.on("data", appendLog);
    proc.on("error", (err) => {
      this.spawnError = err;
      appendLog(`\nFailed to launch backend: ${err.message}\n`);
    });
    this._lastExitCode = null;
    proc.on("exit", (code, signal) => {
      this._lastExitCode = code ?? signal;
      if (this.process === proc) this.process = null;
      if (!this.stopRequested && this.onUnexpectedExit) {
        this.onUnexpectedExit({ code, signal, log: this._recentLog() });
      }
    });

    try {
      await this._waitForHealth(25000);
    } catch (err) {
      await this.stop();
      throw err;
    }
  }

  async stop() {
    this.stopRequested = true;
    const proc = this.process;
    this.process = null;
    if (!proc || this.ownsProcess === false) return;

    if (proc.exitCode !== null || proc.signalCode !== null) return;

    await new Promise((resolve) => {
      let settled = false;
      const finish = () => {
        if (settled) return;
        settled = true;
        clearTimeout(fallback);
        resolve();
      };
      proc.once("exit", finish);
      const fallback = setTimeout(finish, 4000);
      fallback.unref?.();

      try {
        if (process.platform === "win32") {
          const killer = spawn(
            "taskkill",
            ["/pid", String(proc.pid), "/T", "/F"],
            { windowsHide: true, stdio: "ignore" }
          );
          // taskkill itself can fail to spawn; always handle 'error' to avoid an uncaught event.
          killer.on("error", finish);
          killer.on("exit", finish);
        } else {
          proc.kill("SIGTERM");
          setTimeout(() => {
            try { proc.kill("SIGKILL"); } catch { /* already exited */ }
            finish();
          }, 2000).unref?.();
        }
      } catch {
        finish();
      }
    });
  }

  _recentLog() {
    return this.log.trim().split(/\r?\n/).slice(-20).join("\n");
  }

  async _waitForHealth(timeoutMs) {
    const started = Date.now();
    while (Date.now() - started < timeoutMs) {
      const status = await this._checkHealth();
      if (status.status === "healthy") return;
      if (status.status === "mongo-unavailable") {
        throw new Error(status.message);
      }
      if (this.spawnError) {
        throw new Error(`Could not launch the backend: ${this.spawnError.message}`);
      }
      if (!this.process) {
        const log = this._recentLog();
        throw new Error(`The backend exited during startup (code ${this._lastExitCode ?? "unknown"}).${log ? `\n\nRecent output:\n${log}` : ""}`);
      }
      await new Promise((resolve) => setTimeout(resolve, 400));
    }
    throw new Error(
      `The backend did not become healthy within ${Math.round(timeoutMs / 1000)} seconds.${this._recentLog() ? `\n\nRecent output:\n${this._recentLog()}` : ""}`
    );
  }

  _checkHealth() {
    return new Promise((resolve) => {
      let body = "";
      const req = http.get(`${this.baseUrl}/health`, (res) => {
        res.setEncoding("utf8");
        res.on("data", (chunk) => {
          if (body.length < 2048) body += chunk;
        });
        res.on("end", () => {
          if (res.statusCode === 200) {
            resolve({ status: "healthy" });
            return;
          }
          const text = body.toLowerCase();
          const mongoIssue = text.includes("mongodb");
          resolve({
            status: mongoIssue ? "mongo-unavailable" : "unhealthy",
            message: mongoIssue
              ? "Local MongoDB is unavailable. Start MongoDB on mongodb://localhost:27017 and retry."
              : `Backend reported status ${res.statusCode}.`,
          });
        });
      });
      req.on("error", () => resolve({ status: "unreachable" }));
      req.setTimeout(1500, () => {
        req.destroy();
        resolve({ status: "unreachable" });
      });
    });
  }
}

module.exports = { BackendManager };
