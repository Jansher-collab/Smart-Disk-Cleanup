const { contextBridge, ipcRenderer } = require("electron");

const api = Object.freeze({
  getAppInfo: () => ipcRenderer.invoke("app:getInfo"),
  getBackendUrl: () => ipcRenderer.invoke("app:getBackendUrl"),
});

contextBridge.exposeInMainWorld("desktopApi", api);
