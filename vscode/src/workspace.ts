import { existsSync, readdirSync, readFileSync } from "node:fs";
import { basename, dirname, join } from "node:path";

/**
 * What a workspace folder holds: Runic Artifex SDK projects (a `.csproj` of a Runic Artifex Views Window or one that references a Runic Artifex
 * SDK package) and Translations projects (`rax.json`). The Runic Artifex SDK views show only for the first; a Translations-only
 * workspace gets the same extension without them.
 */
export interface WorkspaceKind {
  sdkProjects: string[];
  /** The Runic Artifex SDK projects that `dotnet rax dev` runs ({@link isWindowProject}); the others are libraries or tests. */
  windowProjects: string[];
  translationsProjects: string[];
}

/**
 * The Translations project file and message files of either name family through 1.0.x (D079.13, D079.26, D079.29):
 * `rax.json` and `.ramf2` (Translations 0.17), and the former project file and extension of 0.16, current first.
 */
export const formerTranslationsProjectFile = "runic.json";  // rax-rename: keep
export const translationsProjectFiles: readonly string[] = ["rax.json", formerTranslationsProjectFile];
export const isTranslationsProjectFile = (name: string) => translationsProjectFiles.includes(name);
export const formerMessageExtension = "rmf2";  // rax-rename: keep
/** The message file extensions without the dot: `mf2`, `ramf2` and the former one. */
export const messageExtensions: readonly string[] = ["mf2", "ramf2", formerMessageExtension];
export const isMessageFile = (path: string) => messageExtensions.some(extension => path.toLowerCase().endsWith(`.${extension}`));
/** Globs of the project files and of the message files, for a pattern below a folder. */
export const translationsProjectGlob = `{${translationsProjectFiles.join(",")}}`;
export const messageGlob = `*.{${messageExtensions.join(",")}}`;

/** Directories never searched: build output, package installs and version control. */
const skipped = new Set(["bin", "obj", "node_modules", "artifacts", "dist", "www"]);
/** How deep below the folder projects are searched; a solution's projects sit one or two levels down. */
export const searchDepth = 4;

// A project of either name family is a Runic Artifex SDK project through 1.0.x (D079.13): the former package and property names
// of 0.24 and the renamed ones of 0.25. The rename of 0.25 keeps the former names here (rename plan P11).
const formerPackageFamily = "Runic";  // rax-rename: keep
const packageFamily = "RunicArtifex";
const formerPropertyPrefix = "Runic";  // rax-rename: keep
const propertyPrefix = "Rax";
/** The start of a package or project name of either family, as a regular expression. */
const sdkPackage = `(?:${formerPackageFamily}|${packageFamily})\\.`;
/** A Runic Artifex SDK project property of either family, as a regular expression. */
const sdkProperty = (name: string) => `(?:${formerPropertyPrefix}|${propertyPrefix})${name}`;
const windowProjectPattern = new RegExp(`<${sdkProperty("ApplicationFrontendWindowProject")}>\\s*true\\s*<`, "i");
const clientLibraryPattern = new RegExp(`<${sdkProperty("ApplicationFrontendClientLibrary")}>\\s*true\\s*<`, "i");
const sdkReferencePattern = new RegExp(`<(?:PackageReference|ProjectReference)\\b[^>]*\\bInclude\\s*=\\s*"[^"]*\\b${sdkPackage}(?:Application|Desktop|Platform)\\b[^"]*"`, "i");
const testReferencePattern = new RegExp(`<(?:PackageReference|ProjectReference)\\b[^>]*\\bInclude\\s*=\\s*"[^"]*\\b(?:Microsoft\\.NET\\.Test\\.Sdk|TUnit|xunit(?:\\.v3)?|NUnit|MSTest(?:\\.Sdk)?|${sdkPackage}Application\\.Testing)\\b[^"]*"`, "i");

/**
 * True for a project file of the Runic Artifex SDK: a Window project (`RaxApplicationFrontendWindowProject`), or one that
 * references a `RunicArtifex.Application.*`, `RunicArtifex.Desktop*` or `RunicArtifex.Platform.*` package or project, of either name family.
 * A project that references only Runic Artifex Translations packages (`RunicArtifex.Translations*`) is not one.
 */
export function isRaxSdkProject(projectText: string): boolean {
  return windowProjectPattern.test(projectText) || sdkReferencePattern.test(projectText);
}

/**
 * True for a Runic Artifex SDK project that `dotnet rax dev` can run, a Window project: one that sets
 * `RaxApplicationFrontendWindowProject`, or an executable (`OutputType` `Exe` or `WinExe`, or the Web and Worker SDKs
 * without an `OutputType`) that is neither a client library (`RaxApplicationFrontendClientLibrary`) nor a test
 * project (`IsTestProject`, or a reference to a test framework or `RunicArtifex.Application.Testing`). A library is not one:
 * `dev` stops on it with RAXDEV1005, so DevKit lists it as a dependency of the Window project instead
 * (devtools-library-dx §4.1).
 */
export function isWindowProject(projectText: string): boolean {
  if (!isRaxSdkProject(projectText)) return false;
  if (windowProjectPattern.test(projectText)) return true;
  if (clientLibraryPattern.test(projectText) || /<IsTestProject>\s*true\s*</i.test(projectText)) return false;
  if (testReferencePattern.test(projectText)) return false;
  const outputs = [...projectText.matchAll(/<OutputType(?:\s[^>]*)?>\s*([A-Za-z]+)\s*</gi)].map(match => match[1].toLowerCase());
  if (outputs.length) return outputs.some(output => output === "exe" || output === "winexe");
  return /<Project\b[^>]*\bSdk\s*=\s*"Microsoft\.NET\.Sdk\.(?:Web|Worker)\b/i.test(projectText);
}

/**
 * A Runic Artifex tool as a tool manifest names it. The rename (D079, D080.7) gives the core tool the ID `RunicArtifex.Tool` and
 * the command `rax` (`dotnet rax` from a manifest) in place of `dotnet-runic` (`dotnet runic`), and the Translations  // rax-rename: keep
 * tool `RunicArtifex.Translations.Tool` / `rax-translations` in place of `dotnet-runic-translations` /  // rax-rename: keep
 * `runic-translations`. DevKit accepts both and decides by what the manifest contains; the new ID wins when a manifest  // rax-rename: keep
 * lists both (mid-migration).
 */
export interface RaxToolId {
  /** The NuGet package ID (the manifest's key; NuGet IDs are case-insensitive). */
  readonly id: string;
  /** The tool's command. */
  readonly command: string;
  /** What follows `dotnet` to run it from a manifest: `dotnet runic …`, `dotnet rax …`. */  // rax-rename: keep
  readonly verb: string;
  /** True for the IDs before the rename, which `rax migrate` rewrites. */
  readonly former: boolean;
}

export const coreTool: RaxToolId = { id: "RunicArtifex.Tool", command: "rax", verb: "rax", former: false };
export const formerCoreTool: RaxToolId = { id: "dotnet-runic", command: "dotnet-runic", verb: "runic", former: true };  // rax-rename: keep
export const translationsTool: RaxToolId = { id: "RunicArtifex.Translations.Tool", command: "rax-translations", verb: "rax-translations", former: false };
export const formerTranslationsTool: RaxToolId = { id: "dotnet-runic-translations", command: "runic-translations", verb: "runic-translations", former: true };  // rax-rename: keep
/**
 * The core tool of a project whose tool manifests list none: `RunicArtifex.Tool` in 0.24. The rename of 0.25 makes it
 * {@link coreTool} (rename plan P11), as it makes the new IDs current.
 */
export const defaultCoreTool: RaxToolId = coreTool;
/** Newest first: the order in which a manifest's tools are looked up. */
export const coreTools: readonly RaxToolId[] = [coreTool, formerCoreTool];
export const translationsTools: readonly RaxToolId[] = [translationsTool, formerTranslationsTool];

/**
 * The tool manifests of one directory in the order .NET reads them: `.config/dotnet-tools.json`, then
 * `dotnet-tools.json` at the root (which `dotnet new tool-manifest` writes since .NET 10).
 */
export const toolManifestNames: readonly string[] = [join(".config", "dotnet-tools.json"), "dotnet-tools.json"];

/** The directory a tool manifest belongs to: the parent of `.config` for `.config/dotnet-tools.json`. */
export function manifestDirectory(manifest: string): string {
  const directory = dirname(manifest);
  return basename(directory) === ".config" ? dirname(directory) : directory;
}

/** A Runic Artifex tool a manifest lists: which one, and its pinned version when the manifest has one. */
export interface ManifestTool { tool: RaxToolId; version?: string; manifest?: string }

type ManifestJson = { isRoot?: unknown; tools?: Record<string, { version?: unknown; commands?: unknown }> };
function parseManifest(text: string): ManifestJson | undefined {
  try { const value = JSON.parse(text) as unknown; return value && typeof value === "object" ? value as ManifestJson : undefined; } catch { return undefined; }
}
function manifestEntry(manifest: ManifestJson | undefined, id: string) {
  const key = Object.keys(manifest?.tools ?? {}).find(name => name.toLowerCase() === id.toLowerCase());
  const entry = key === undefined ? undefined : manifest!.tools![key];
  return entry && typeof entry === "object" ? entry : undefined;
}

/** The first of `tools` that a manifest's text lists (by package ID, any case), with its version. */
export function manifestTool(manifestText: string, tools: readonly RaxToolId[] = coreTools): ManifestTool | undefined {
  const manifest = parseManifest(manifestText);
  for (const tool of tools) {
    const entry = manifestEntry(manifest, tool.id);
    if (entry) return { tool, ...(typeof entry.version === "string" ? { version: entry.version } : {}) };
  }
  return undefined;
}

/** The core tool version a tool manifest pins (`RunicArtifex.Tool` or `dotnet-runic`), or undefined. */  // rax-rename: keep
export function raxToolVersion(manifestText: string): string | undefined {
  return manifestTool(manifestText)?.version;
}

/** The Runic Artifex tools before the rename that a manifest's text lists, as their package IDs. */
export function formerToolIds(manifestText: string): string[] {
  const manifest = parseManifest(manifestText);
  return [formerCoreTool, formerTranslationsTool].filter(tool => manifestEntry(manifest, tool.id)).map(tool => tool.id);
}

/** Whether a manifest's text is the last one .NET reads (`"isRoot": true`). */
export function isRootManifest(manifestText: string): boolean {
  return parseManifest(manifestText)?.isRoot === true;
}

/** The tool manifests from `directory` up to the first root manifest or the file system's root, nearest first. */
export function* toolManifestsAbove(directory: string): Generator<{ path: string; text: string }> {
  for (;;) {
    let root = false;
    for (const name of toolManifestNames) {
      const path = join(directory, name);
      if (!existsSync(path)) continue;
      let text = "";
      try { text = readFileSync(path, "utf8"); } catch { /* Unreadable: keep looking. */ }
      yield { path, text };
      root ||= isRootManifest(text);
    }
    const parent = dirname(directory);
    if (root || parent === directory) return;
    directory = parent;
  }
}

/** The core tool of the nearest tool manifest at or above the project's directory that lists one, if any. */
export function projectCoreTool(project: string): ManifestTool | undefined {
  for (const { path, text } of toolManifestsAbove(dirname(project))) {
    const found = manifestTool(text);
    if (found) return { ...found, manifest: path };
  }
  return undefined;
}

/**
 * The verb of the project's core tool, which DevKit runs and its texts name: `rax`, or the former tool's for a 0.24
 * project (editors#95). Without a project, or when its manifests list none, the current tool's.
 */
export function projectVerb(project?: string): string {
  return ((project ? projectCoreTool(project)?.tool : undefined) ?? defaultCoreTool).verb;
}

/** The verb that texts about several projects name: theirs when they all run the same core tool, else the current tool's. */
export function projectsVerb(projects: readonly string[]): string {
  return commonName(projects.map(project => projectVerb(project)), defaultCoreTool.verb);
}

/** The one name of `names`, or `fallback` when there is none or there are several. */
function commonName(names: readonly string[], fallback: string): string {
  const distinct = [...new Set(names)];
  return distinct.length === 1 ? distinct[0] : fallback;
}

/**
 * Visits the files below `root` as DevKit's scan does: at most `depth` levels, not in build output, package installs
 * (`node_modules`) or dot directories (`.git`). Stops, and returns true, as soon as `visit` returns true.
 */
function scan(root: string, depth: number, visit: (path: string, name: string) => boolean): boolean {
  const walk = (directory: string, level: number): boolean => {
    let entries;
    try { entries = readdirSync(directory, { withFileTypes: true }); } catch { return false; }
    for (const entry of entries) {
      const path = join(directory, entry.name);
      if (entry.isFile()) { if (visit(path, entry.name)) return true; }
      else if (entry.isDirectory() && level < depth && !entry.name.startsWith(".") && !skipped.has(entry.name) && walk(path, level + 1)) return true;
    }
    return false;
  };
  return walk(root, 0);
}

function readText(path: string): string {
  try { return readFileSync(path, "utf8"); } catch { return ""; /* An unreadable file is not a project. */ }
}

/** Finds the Runic Artifex SDK and Translations projects below `root` (at most `searchDepth` levels), sorted. */
export function detectWorkspace(root: string, depth = searchDepth): WorkspaceKind {
  const sdkProjects: string[] = [];
  const windowProjects: string[] = [];
  const translationsProjects: string[] = [];
  scan(root, depth, (path, name) => {
    if (name.endsWith(".csproj")) {
      const text = readText(path);
      if (isRaxSdkProject(text)) sdkProjects.push(path);
      if (isWindowProject(text)) windowProjects.push(path);
    } else if (isTranslationsProjectFile(name)) translationsProjects.push(path);
    return false;
  });
  return { sdkProjects: sdkProjects.sort(), windowProjects: windowProjects.sort(), translationsProjects: translationsProjects.sort() };
}

/**
 * Whether a workspace folder has anything of Runic Artifex, either name family, so that DevKit starts its features
 * there (editors#97): a tool manifest at its root that lists a Runic Artifex tool, or, as {@link detectWorkspace} scans,
 * a Runic Artifex SDK project, a Translations project file or a message file. It stops at the first it finds.
 */
export function hasRaxProject(root: string, depth = searchDepth): boolean {
  const tools = [...coreTools, ...translationsTools];
  if (toolManifestNames.some(name => manifestTool(readText(join(root, name)), tools))) return true;
  return scan(root, depth, (path, name) =>
    name.endsWith(".csproj") ? isRaxSdkProject(readText(path)) : isTranslationsProjectFile(name) || isMessageFile(name));
}

/** The core tool version of the nearest tool manifest at or above the project's directory, if any. */
export function projectRaxToolVersion(project: string): string | undefined {
  return projectCoreTool(project)?.version;
}
