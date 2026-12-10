import { mock, test, expect } from "bun:test";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { tmpdir } from "node:os";
import { DevKitStartup } from "../src/startup.js";
import { formerCoreTool, formerTranslationsProjectFile, formerMessageExtension, hasRaxProject } from "../src/workspace.js";

// editors#97: DevKit activates in every folder once VS Code has started. A folder without a Runic Artifex project gets
// nothing of DevKit: no output channel, status bar item, watcher or polling; they come once a project is found.

const temporary = (prefix: string) => mkdtempSync(join(tmpdir(), `rax-vscode-${prefix}-`));
const write = (root: string, path: string, text: string) => { mkdirSync(join(root, path, ".."), { recursive: true }); writeFileSync(join(root, path), text); };
const windowProject = `<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><RaxApplicationFrontendWindowProject>true</RaxApplicationFrontendWindowProject></PropertyGroup></Project>`;

test("a folder has a Runic Artifex project by its tool manifest or DevKit's scan, of either name family, and not by node_modules", () => {
  const root = temporary("has-project");
  try {
    expect(hasRaxProject(root)).toBe(false);
    write(root, ".config/dotnet-tools.json", JSON.stringify({ isRoot: true, tools: { "dotnet-ef": { version: "10.0.0", commands: ["dotnet-ef"] } } }));
    write(root, "Frontend/node_modules/decoy/Decoy.csproj", windowProject);
    write(root, "Frontend/node_modules/decoy/rax.json", "{}");
    write(root, "bin/Debug/Copy.csproj", windowProject);
    write(root, "src/Library/Library.csproj", `<Project><ItemGroup><PackageReference Include="Newtonsoft.Json" Version="13.0.3" /></ItemGroup></Project>`);
    expect(hasRaxProject(root)).toBe(false);
    const cases: [string, string, string][] = [
      ["current tool manifest", ".config/dotnet-tools.json", JSON.stringify({ tools: { "RunicArtifex.Tool": { version: "0.25.0", commands: ["rax"] } } })],
      ["0.24 tool manifest", "dotnet-tools.json", JSON.stringify({ tools: { [formerCoreTool.id]: { version: "0.24.0", commands: [formerCoreTool.command] } } })],
      ["Window project", "src/App/App.csproj", windowProject],
      ["rax.json", "Frontend/translations/rax.json", "{}"],
      ["0.24 project file", `Frontend/translations/${formerTranslationsProjectFile}`, "{}"],
      ["0.24 message file", `Frontend/translations/en.${formerMessageExtension}`, "hello = Hello\n"],
    ];
    for (const [name, path, text] of cases) {
      const folder = temporary("has-project-case");
      try { write(folder, path, text); expect([name, hasRaxProject(folder)]).toEqual([name, true]); }
      finally { rmSync(folder, { recursive: true, force: true }); }
    }
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test("DevKit starts once: when a folder has a project at activation or after a folder change, or when DevKit is asked", () => {
  const folders: string[] = [];
  const projects = new Set<string>();
  let listener: (() => void) | undefined;
  let listening = 0;
  let starts = 0;
  const startup = new DevKitStartup({
    folders: () => folders,
    hasProject: folder => projects.has(folder),
    onDidChangeFolders: callback => { listener = callback; listening++; return { dispose: () => { listener = undefined; listening--; } }; },
  }, () => starts++);
  startup.activate();
  expect([starts, listening, startup.isStarted]).toEqual([0, 1, false]);
  folders.push("/w/empty"); listener?.();
  expect([starts, listening]).toEqual([0, 1]);
  folders.push("/w/app"); projects.add("/w/app"); listener?.();
  // Started, and the folder listener is gone: DevKit's own rescan follows the folders from now on.
  expect([starts, listening, startup.isStarted]).toEqual([1, 0, true]);
  startup.ensure(); expect(startup.check()).toBe(true);
  expect(starts).toBe(1);

  const asked = new DevKitStartup({ folders: () => [], hasProject: () => false, onDidChangeFolders: () => ({ dispose: () => {} }) }, () => starts++);
  asked.activate();
  expect(starts).toBe(1);
  asked.ensure();
  expect(starts).toBe(2);
});

// ---- The extension against a stand-in of the VS Code API ----------------------------------------------------------------

/** What DevKit created through the API. */
const created = { outputChannels: [] as string[], statusBarItems: [] as string[], watchers: [] as string[], codeActionProviders: 0 };
const commands = new Map<string, (...args: unknown[]) => unknown>();
const workspaceFolders: { uri: ReturnType<typeof fileUri>; name: string; index: number }[] = [];
const folderListeners = new Set<() => void>();

/** Any other member of the API: callable, constructible (classes such as TreeItem are extended) and with any property. */
function anything(): any {
  const members = new Map<PropertyKey, unknown>();
  return new Proxy(function () { /* stand-in */ }, {
    get: (target, property) => {
      if (property === "then" || property === Symbol.iterator) return undefined;
      if (property === Symbol.toPrimitive) return () => "";
      if (property === "prototype") return (target as { prototype: unknown }).prototype;
      if (!members.has(property)) members.set(property, anything());
      return members.get(property);
    },
    set: (_target, property, value) => { members.set(property, value); return true; },
    apply: () => anything(),
    construct: () => anything(),
  });
}
const disposable = () => ({ dispose: () => {} });
function fileUri(path: string) {
  return { scheme: "file", fsPath: path, path, toString: () => `file://${path}`, with: () => fileUri(path) };
}
function withFallback<T extends object>(members: T): T {
  const rest = anything();
  return new Proxy(members, { get: (target, property) => property in target ? (target as Record<PropertyKey, unknown>)[property] : rest[property] });
}
const channel = (name: string) => { created.outputChannels.push(name); return withFallback({ name, show: () => {}, dispose: () => {} }); };

// The module's own members are copied when it is loaded, so every class, enum and namespace of the API is one: the
// declared names of @types/vscode, each a stand-in unless given below. vscode-languageclient extends some at load time.
const apiNames = [...readFileSync(join(import.meta.dir, "..", "node_modules", "@types", "vscode", "index.d.ts"), "utf8")
  .matchAll(/^\texport (?:class|enum|namespace) (\w+)/gm)].map(match => match[1]);
const api = (members: Record<string, unknown>) => Object.fromEntries([...apiNames.map(name => [name, anything()]), ...Object.entries(members)]);
mock.module("vscode", () => api({
  window: withFallback({
    createOutputChannel: channel,
    createStatusBarItem: (id: string) => { created.statusBarItems.push(id); return withFallback({ show: () => {}, hide: () => {}, dispose: () => {} }); },
    activeTextEditor: undefined,
    showInformationMessage: async () => undefined, showWarningMessage: async () => undefined, showErrorMessage: async () => undefined,
  }),
  workspace: withFallback({
    get workspaceFolders() { return workspaceFolders.length ? [...workspaceFolders] : undefined; },
    onDidChangeWorkspaceFolders: (listener: () => void) => { folderListeners.add(listener); return { dispose: () => { folderListeners.delete(listener); } }; },
    createFileSystemWatcher: (pattern: string) => { created.watchers.push(String(pattern)); return withFallback({ dispose: () => {} }); },
    textDocuments: [],
    isTrusted: true,
    getConfiguration: () => withFallback({ get: (_key: string, fallback?: unknown) => fallback, inspect: () => undefined }),
    getWorkspaceFolder: (uri: { fsPath: string }) => workspaceFolders.find(folder => uri.fsPath.startsWith(folder.uri.fsPath)),
    findFiles: async () => [],
    asRelativePath: (path: unknown) => String(path),
  }),
  commands: withFallback({
    registerCommand: (id: string, run: (...args: unknown[]) => unknown) => { commands.set(id, run); return { dispose: () => { if (commands.get(id) === run) commands.delete(id); } }; },
    executeCommand: async () => undefined,
  }),
  languages: withFallback({
    registerCodeActionsProvider: () => { created.codeActionProviders++; return disposable(); },
  }),
  extensions: withFallback({ getExtension: () => undefined }),
  Uri: withFallback({ file: fileUri, parse: (value: string) => fileUri(value.replace(/^file:\/\//, "")) }),
}));

const packageJSON = JSON.parse(readFileSync(join(import.meta.dir, "..", "package.json"), "utf8"));
const context = () => ({ subscriptions: [] as { dispose(): unknown }[], extension: { packageJSON }, workspaceState: { get: () => undefined, update: async () => {} }, globalState: { get: () => undefined, update: async () => {}, setKeysForSync: () => {} } });
const reset = () => { created.outputChannels = []; created.statusBarItems = []; created.watchers = []; created.codeActionProviders = 0; };
const nothingCreated = () => ({ outputChannels: [], statusBarItems: [], watchers: [], codeActionProviders: 0 });

test("activated in a workspace without a project, DevKit creates nothing until a folder with a project is added", async () => {
  const { activate } = await import("../src/extension.js");
  const empty = temporary("empty"), app = temporary("app");
  const intervals: unknown[] = [];
  const setIntervalBefore = globalThis.setInterval;
  globalThis.setInterval = ((...args: Parameters<typeof setInterval>) => { const id = setIntervalBefore(...args); intervals.push(id); return id; }) as typeof setInterval;
  const extension = context();
  try {
    write(empty, "Frontend/node_modules/decoy/Decoy.csproj", windowProject);
    write(empty, "README.md", "not a Runic Artifex project");
    workspaceFolders.push({ uri: fileUri(empty), name: "empty", index: 0 });
    reset();
    activate(extension as never);
    // Commands are registered (they start DevKit when they run); nothing shows and nothing runs.
    expect(commands.has("rax.dev.start") && commands.has("rax.translations.showOutput")).toBe(true);
    expect(created).toEqual(nothingCreated());
    expect(intervals).toEqual([]);
    expect(folderListeners.size).toBe(1);

    // A folder with a project is added: DevKit starts, once.
    write(app, "RaxWindowApp.csproj", windowProject);
    write(app, "Frontend/translations/rax.json", "{}");
    workspaceFolders.push({ uri: fileUri(app), name: "app", index: 1 });
    for (const listener of [...folderListeners]) listener();
    expect(created.outputChannels.sort()).toEqual(["Runic Artifex SDK", "Runic Artifex Translations"]);
    expect(created.statusBarItems.sort()).toEqual(["rax.dependencies", "rax.dev", "rax.translations.status"]);
    expect(created.watchers.length).toBeGreaterThan(0);
    expect(created.codeActionProviders).toBe(1);
    expect(intervals.length).toBe(1);
    const channels = created.outputChannels.length;
    for (const listener of [...folderListeners]) listener();
    await commands.get("rax.translations.showOutput")?.();
    expect(created.outputChannels.length).toBe(channels);
  } finally {
    for (const item of extension.subscriptions) await item.dispose();
    globalThis.setInterval = setIntervalBefore;
    workspaceFolders.length = 0;
    rmSync(empty, { recursive: true, force: true }); rmSync(app, { recursive: true, force: true });
  }
});

test("in a workspace without a project, a DevKit command starts DevKit", async () => {
  const { activate } = await import("../src/extension.js");
  const empty = temporary("empty-command");
  const extension = context();
  try {
    workspaceFolders.push({ uri: fileUri(empty), name: "empty", index: 0 });
    reset();
    activate(extension as never);
    expect(created).toEqual(nothingCreated());
    await commands.get("rax.showOutput")?.();
    expect(created.outputChannels.sort()).toEqual(["Runic Artifex SDK", "Runic Artifex Translations"]);
  } finally {
    for (const item of extension.subscriptions) await item.dispose();
    workspaceFolders.length = 0;
    rmSync(empty, { recursive: true, force: true });
  }
});
