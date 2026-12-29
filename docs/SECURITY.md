# Security

## Local-First Model
- The application runs locally on Windows; user files remain on the local machine.
- The API binds to loopback only (`localhost` / `127.0.0.1` / `::1`). Startup rejects any configured non-loopback URL, including LAN/wildcard addresses. CORS is not treated as a security boundary for non-browser clients.
- MongoDB connection strings are validated at startup (`ValidateOnStart`) to allow only loopback hosts (`localhost`, `127.0.0.1`, `::1`, including `[::1]`); remote MongoDB servers are rejected with `OptionsValidationException`.
- MongoDB stores **metadata, history, settings, and capped finding summaries only** — never file contents. Verified via `mongosh` inspection of `scan_records`, `cleanup_records`, `app_settings`, and `scan_findings`.

## Backend Security
- **Binding:** loopback-only enforced in `Program.cs`; production defaults to `http://127.0.0.1:5295` and Electron always starts the backend on a loopback port.
- **CORS:** allowlist `http://localhost:5173`, `http://127.0.0.1:5173`, plus literal `"null"` origin required by packaged Electron `file://` frontend; all other origins are denied.
- **Errors:** `GlobalExceptionMiddleware` + `AddProblemDetails()` return sanitized ProblemDetails with `traceId`; stack traces and internal connection strings are not returned to clients. 4xx responses are sanitized to safe messages.
- **Mongo health:** `/health` runs `LocalMongoHealthCheck`; `503 Unhealthy` signals a local MongoDB outage while the app remains alive. Short 2 s connect/server-selection timeouts keep startup responsive.
- **Filesystem operations:** paths are normalized and checked for fully qualified local drive roots, traversal (`..`), wildcards, invalid characters, protected roots (`Windows`, `Program Files`, `Program Files (x86)`, `ProgramData`), sensitive directories (`$Recycle.Bin`, `System Volume Information`, `Recovery`, `$WinREAgent`, `Config.Msi`), and reparse points/symbolic links in **every parent segment** as well as the target (fix applied in `CleanupEligibilityRules.HasReparsePointInPath`). Directories, non-temp files, and changed size/modified-time candidates are rejected.
- **Cleanup:** Recycle Bin only via `SHFileOperationW` (`FOF_ALLOWUNDO`), with explicit `confirm` and `useRecycleBin` flags; no permanent deletion or fallback. Every file is revalidated immediately before the Shell call, and only files verified absent afterwards are counted as succeeded. Overlapping active cleanups are blocked (`409 Conflict`).
- **Background jobs:** decoupled from `HttpContext.RequestAborted` and linked only to host `ApplicationStopping`; reservations rolled back on startup failure; `CancellationTokenSource` cancel/dispose synchronized; completed jobs trimmed via `TrimJobs`.

## Electron Security
- `contextIsolation: true`, `nodeIntegration: false`, `sandbox: true`, `webSecurity: true`.
- Minimal read-only preload API via `contextBridge`: `app:getInfo` and `app:getBackendUrl` only; renderer has no backend process controls or filesystem APIs.
- Single-instance lock (`requestSingleInstanceLock`).
- Navigation allowlist (`will-navigate`): dev origin only in dev; the single packaged `index.html` file in production. `setWindowOpenHandler` denies child windows and only forwards `http(s)` links to `shell.openExternal`.
- Production CSP: `default-src 'self'`, `script-src 'self'`, `connect-src 'self' <local backend>`, `object-src 'none'`, `base-uri 'none'`, `frame-ancestors 'none'`.
- Dev frontend URL is validated to be local `http:` (`localhost` / `127.0.0.1`).
- Startup/termination failures surface error dialogs with Retry/Restart options; backend is stopped on `before-quit` before Electron exits.
- Production paths (`app.getAppPath()` / `process.resourcesPath`) are independent of dev repository paths.

## Data Safety
- No actual file contents stored in MongoDB.
- No silent deletions; cleanup requires explicit selection and confirmation.
- Cleanup outcomes and errors are persisted as metadata in `cleanup_records`.

## Secrets / Config / Dependencies
- No hardcoded API keys, passwords, tokens, or credentials in source (source-wide audit passed).
- Local MongoDB connection configured in `appsettings.json` (`mongodb://localhost:27017`) and overridable via `MongoDB__ConnectionString`.
- No duplicate package dependencies between `frontend/package.json` and `desktop/package.json`; `electron-builder` added only to desktop devDependencies.

## Known Limitations
- The API is unauthenticated HTTP on loopback; any local process on the same Windows user session can call it. This is intentional for the local desktop model, but the app should not be exposed to a LAN (enforced by loopback-only binding).
- The Windows NSIS installer is **not code-signed** (no signing certificate configured) and uses the default Electron icon; Windows SmartScreen may warn on first run.
- No OS-level sandboxing of the local MongoDB service beyond loopback URL validation.
