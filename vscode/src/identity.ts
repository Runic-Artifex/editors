/**
 * The extension's identity. 0.20 merged the Translations extension (`runic-artifex.runic-translations`) into the one
 * Runic extension (`runic-artifex.runic`); its settings and commands moved from `runicTranslations.*` to `rax.*`.
 * The former settings are still read when the new ones are not set, and the former command IDs still run, so
 * keybindings and settings of the Translations extension keep working. 0.22 renamed the extension to Runic Artifex DevKit
 * (`runic-artifex.runic-devkit`, D070.5) before its first Marketplace listing; command IDs and settings stay.
 */
export const extensionId = "runic-artifex.runic-devkit";

/** The extension's former identities, newest first. Each registers the same `rax.*` commands as this one. */
export const formerExtensions: readonly { id: string; name: string }[] = [
  { id: "runic-artifex.runic", name: "Runic" },  // rax-rename: keep
  { id: "runic-artifex.runic-translations", name: "Runic MF2 Translations" },  // rax-rename: keep
];

/**
 * The one notice for the former extensions that are still installed, or undefined when none is. While one is
 * installed, both register the same `rax.*` commands and start a language server for the same files.
 */
export function formerExtensionsNotice(installed: (id: string) => boolean): { ids: string[]; message: string; action: string } | undefined {
  const found = formerExtensions.filter(extension => installed(extension.id));
  if (!found.length) return undefined;
  const names = found.map(extension => `${extension.name} (${extension.id})`);
  const list = names.length === 1 ? names[0] : `${names.slice(0, -1).join(", ")} and ${names[names.length - 1]}`;
  return {
    ids: found.map(extension => extension.id),
    message: `DevKit replaces ${list}, ${found.length === 1 ? "which is" : "which are"} still installed. Both register the same Runic Artifex commands and language server; uninstall ${found.length === 1 ? "it" : "them"} and reload the window.`,
    action: found.length === 1 ? `Uninstall ${found[0].name}` : "Uninstall both",
  };
}

/**
 * DevKit's own IDs before the rename (D080 Q11, D101.2): DevKit 0.24 named its commands, settings, context keys, debug
 * type, task type, problem matchers and problem patterns with the former prefix, 0.25 names them `rax`. The former IDs
 * stay as aliases through 1.0.x, so a user's keybindings, settings, launch.json and tasks.json keep working (D079.13).
 */
const formerPrefix = "runic";  // rax-rename: keep
/** The former spelling of one of DevKit's own IDs (`rax.dev.start`, `rax-dev`, `rax`), or undefined for another ID. */
export function formerId(id: string): string | undefined {
  if (id === "rax") return formerPrefix;
  return /^rax[.-]/.test(id) ? formerPrefix + id.slice("rax".length) : undefined;
}
/** Commands DevKit registers without contributing them to the palette (a notification's button runs them). */
const uncontributedCommands = ["rax.tools.restore"];
/** Each of DevKit's own commands (the manifest's and the uncontributed ones) with the former ID that runs it too. */
export function formerCommandAliases(manifest: { contributes?: { commands?: readonly { command: string }[] } }): [former: string, current: string][] {
  const commands = [...(manifest.contributes?.commands ?? []).map(item => item.command), ...uncontributedCommands];
  return commands.flatMap(command => { const former = formerId(command); return former ? [[former, command] as [string, string]] : []; });
}

/**
 * New setting → the setting it replaces. The map chains: DevKit 0.24's own setting replaced the Translations
 * extension's, and 0.25's `rax.x` replaces 0.24's (D079.13, D080.7, D101.2), so {@link settingValue} reads `rax.x`,
 * then DevKit 0.24's, then `runicTranslations.x`.
 */
export const formerSettings: Readonly<Record<string, string>> = {
  "rax.dotnetPath": "runic.dotnetPath",  // rax-rename: keep
  "runic.dotnetPath": "runicTranslations.dotnetPath",  // rax-rename: keep
  "rax.translations.serverAssembly": "runic.translations.serverAssembly",  // rax-rename: keep
  "runic.translations.serverAssembly": "runicTranslations.serverAssembly",  // rax-rename: keep
  "rax.translations.trace.server": "runic.translations.trace.server",  // rax-rename: keep
  "runic.translations.trace.server": "runicTranslations.trace.server",  // rax-rename: keep
};
/** The setting a former setting applies to: the end of its chain in {@link formerSettings}. */
export function currentSetting(former: string): string {
  const previous = Object.entries(formerSettings).find(([, value]) => value === former)?.[0];
  return previous ? currentSetting(previous) : former;
}

/** The Translations commands; each runs as `rax.translations.<name>` and, for compatibility, as `runicTranslations.<name>`. */
export const translationsCommands = [
  "restart", "showOutput", "preview", "previewSamples", "previewLocale", "previewRequestedLocale", "previewTimeZone",
  "renameInput", "renameSlot", "extractGroup", "inlineResource", "renameResource", "exportXliff", "importXliffDryRun",
  "overrideLibraryMessage", "showStatus", "importCatalog",
] as const;
export const commandId = (name: string) => `rax.translations.${name}`;
const formerCommandPrefix = "runicTranslations.";  // rax-rename: keep
export const formerCommandId = (name: string) => formerCommandPrefix + name;

/** What `WorkspaceConfiguration.inspect` returns, reduced to the scopes a user sets. */
export interface SettingInspection<T> { globalValue?: T; workspaceValue?: T; workspaceFolderValue?: T; defaultValue?: T }
const isSet = <T>(inspection: SettingInspection<T> | undefined) =>
  inspection !== undefined && (inspection.globalValue !== undefined || inspection.workspaceValue !== undefined || inspection.workspaceFolderValue !== undefined);

/**
 * A setting's value: the new setting when it is set in any scope, else the nearest former setting along `formers` that
 * is set, else the new setting's default. `inspect(key)` and `get(key)` read the configuration of the resource.
 */
export function settingValue<T>(key: string, fallback: T, read: { inspect(key: string): SettingInspection<T> | undefined; get(key: string): T | undefined },
  formers: Readonly<Record<string, string>> = formerSettings): T {
  if (!isSet(read.inspect(key))) {
    const seen = new Set([key]);
    for (let former = formers[key]; former && !seen.has(former); former = formers[former]) {
      seen.add(former);
      if (isSet(read.inspect(former))) return read.get(former) ?? fallback;
    }
  }
  return read.get(key) ?? fallback;
}

/** Whether any former setting (DevKit 0.24's, or the `runicTranslations.*` ones) is still set, so the extension can say where it moved. */
export function formerSettingsInUse(inspect: (key: string) => SettingInspection<unknown> | undefined): string[] {
  return Object.values(formerSettings).filter(key => isSet(inspect(key)));
}
