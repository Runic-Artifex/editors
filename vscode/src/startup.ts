/** What {@link DevKitStartup} needs from VS Code: the workspace folders and their changes, and DevKit's scan. */
export interface StartupHost {
  /** The file-system paths of the workspace folders. */
  folders(): readonly string[];
  /** Whether a folder has a Runic Artifex project (workspace.ts `hasRaxProject`). */
  hasProject(folder: string): boolean;
  /** Calls `listener` when workspace folders are added or removed. */
  onDidChangeFolders(listener: () => void): { dispose(): void };
}

/**
 * When DevKit starts its features (editors#97). DevKit activates in every folder once VS Code has started, so the
 * activation itself only registers commands and providers. The output channels, status bar items, watchers, polling, the
 * language client and the notices come with {@link start}, which runs once: when the scan finds a project in a workspace
 * folder (at activation, and again when folders change), when a message file opens, or when a DevKit command, task or
 * debug configuration runs ({@link ensure}). A workspace without a project shows nothing of DevKit and has no work left
 * running: only the folder listener, which ends once DevKit has started.
 */
export class DevKitStartup {
  private started = false;
  private listener?: { dispose(): void };

  constructor(private readonly host: StartupHost, private readonly start: () => void) {}

  get isStarted(): boolean { return this.started; }

  /** At activation: scans the folders, and scans them again on each change of the workspace folders until a project is found. */
  activate(): void {
    if (!this.check()) this.listener = this.host.onDidChangeFolders(() => { this.check(); });
  }

  /** Starts DevKit when a workspace folder has a project; true once it has started. */
  check(): boolean {
    if (!this.started && this.host.folders().some(folder => this.host.hasProject(folder))) this.ensure();
    return this.started;
  }

  /** Starts DevKit now (a DevKit command or a message file), once. */
  ensure(): void {
    if (this.started) return;
    this.started = true;
    this.dispose();
    this.start();
  }

  dispose(): void {
    this.listener?.dispose();
    this.listener = undefined;
  }
}
