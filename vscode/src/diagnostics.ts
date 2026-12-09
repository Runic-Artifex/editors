/**
 * Runic Artifex diagnostic codes from `dotnet rax` (`RAXTOOL`, `RAXDEV`, `RAXPKG`, `RAXCLI`), the Bridge generator and build
 * targets (`RAXBRIDGE`), and the Vite plugin (`RAXVITE`: frontend errors after `dev`'s `[vite] ` label, SDK 0.23).
 * They reach the Problems panel through the `$msCompile`-based problem matchers of the `dev` and build tasks; each has
 * an entry in sdk's diagnostics catalog under its lowercase code.
 */
/** The former families, which a tool of 0.24 or earlier prints (D079.13, D093.5). */
const formerCodeFamilies = "RUNICBRIDGE|RAPPCLI|RAPPDEV|RAPPPKG|RCLI|RUNICP";  // rax-rename: keep
export const raxCodePattern = new RegExp(`^(?:RAXBRIDGE|RAXTOOL|RAXDEV|RAXPKG|RAXCLI|RAXVITE|${formerCodeFamilies})\\d{3,4}$`);

// D080 Q14: a release before the rename (0.24 and earlier) keeps its names at its tag: its docs live under the former
// repository name and the former tool README path (GitHub redirects the repository; the anchors are that release's).
const formerRepository = "Runic-Artifex/runic-sdk";  // rax-rename: keep
const formerToolReadme = "tools/dotnet-runic/README.md";  // rax-rename: keep
const helpRef = (toolVersion?: string) => toolVersion && /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/.test(toolVersion) ? `v${toolVersion}` : "main";
/** Whether the version is a release before the rename (0.25.0): its tag has the former names. */
export const isFormerRelease = (toolVersion?: string) => { const ref = helpRef(toolVersion); const m = /^v0\.(\d+)\./.exec(ref); return !!m && Number(m[1]) < 25; };

export function isRaxCode(code: string): boolean {
  return raxCodePattern.test(code);
}

/**
 * The code's entry in docs/diagnostics.md at the release tag of the project's `RunicArtifex.Tool` tool (`v<version>`, as the
 * tool's own `helpUri` links), or on `main` when the version is unknown.
 */
export function diagnosticHelpUri(code: string, toolVersion?: string): string {
  const repository = isFormerRelease(toolVersion) ? formerRepository : "Runic-Artifex/sdk";
  return `https://github.com/${repository}/blob/${helpRef(toolVersion)}/docs/diagnostics.md#${code.toLowerCase()}`;
}

/** The README section of a doctor check (its ids are listed under "Doctor JSON output"). */
export function doctorHelpUri(toolVersion?: string): string {
  const ref = toolVersion && /^\d+\.\d+\.\d+/.test(toolVersion) ? `v${toolVersion}` : "main";
  return isFormerRelease(toolVersion) ? `https://github.com/${formerRepository}/blob/${ref}/${formerToolReadme}#doctor-json-output`
    : `https://github.com/Runic-Artifex/sdk/blob/${ref}/tools/RunicArtifex.Tool/README.md#doctor-json-output`;
}

/** The diagnostic code as VS Code stores it: a string, a number, or `{ value, target }`. */
export function codeValue(code: string | number | { value: string | number } | undefined): string | undefined {
  if (code === undefined) return undefined;
  return String(typeof code === "object" ? code.value : code);
}
