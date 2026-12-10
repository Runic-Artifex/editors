# Runic Artifex DevKit for VS Code

Before 1.0, a minor release can still change commands and settings; the
release notes list every change.

## Install

- **VS Code Marketplace** (from 0.22.0): search for **Runic Artifex DevKit** in the
  Extensions view, open
  [runic-artifex.runic-devkit](https://marketplace.visualstudio.com/items?itemName=runic-artifex.runic-devkit),
  or run `code --install-extension runic-artifex.runic-devkit`. Release
  candidates (`1.0.0-rc.N`) are Marketplace pre-releases: choose **Switch to
  Pre-Release Version** to get them.
- **VSIX file:** download `runic-devkit.vsix` from the
  [GitHub releases](https://github.com/Runic-Artifex/editors/releases) of
  editors and run `code --install-extension runic-devkit.vsix` (or
  **Extensions: Install from VSIX…**). `SHA256SUMS` and a build-provenance
  attestation come with each release.
- **Open VSX:** DevKit is not on Open VSX for now. In VSCodium, Cursor,
  Windsurf and other editors that install from Open VSX, install the VSIX file
  from the GitHub release.

One extension for the Runic Artifex SDK and Runic Artifex Translations:

- **Runic Artifex SDK** (in a workspace with a Runic Artifex SDK project): start and stop
  `dotnet rax dev` and follow it through its session file, F5 of the Window
  under the debugger with `dotnet rax dev --no-window`, `dotnet rax doctor`
  results, Runic Artifex diagnostics with code actions, and a ViewModels tree from the
  development source map that opens the C# members.
- **Translations** (in every workspace): direct `.mf2` and grouped `.ramf2`
  resources through the shared Runic Artifex language server: highlighting,
  diagnostics, symbols, folding, completion, hover, definition/reference
  navigation, formatting and versioned resource edits, the message preview,
  XLIFF, library overrides and translation status. It synchronizes open
  `rax.json` buffers so mounted/slot configuration changes participate in
  refactors without requiring an intermediate save.

## Moving from Runic or Runic MF2 Translations

This extension has had three identities:

| Releases | Name | Extension ID | VSIX |
| --- | --- | --- | --- |
| 0.22 and later | **Runic DevKit**, since 0.25 **Runic Artifex DevKit** | `runic-artifex.runic-devkit` | `runic-devkit.vsix` |
| 0.20–0.21 | Runic | `runic-artifex.runic` | `runic.vsix` |
| up to 0.11 | Runic MF2 Translations (Translations only) | `runic-artifex.runic-translations` | `runic-translations.vsix` |

0.22 only renames the extension, before its first Marketplace listing: its
commands, settings, views and Command Palette titles stay the same. Since 0.20
Translations-only workspaces use the same extension; the Runic Artifex SDK views stay
hidden there. VS Code treats each identity as another extension, so a `.vsix`
install does not replace the former one:

1. Uninstall the former extension (Extensions view, or
   `code --uninstall-extension runic-artifex.runic` and
   `code --uninstall-extension runic-artifex.runic-translations`). While one is
   installed, both register the same `runic.*` commands and start a language
   server for the same files. On activation DevKit shows one notification
   that names the former extensions it finds and offers to uninstall them; reload
   the window afterwards.
2. Install DevKit from the Marketplace or the release ([Install](#install))
   (`code --install-extension runic-devkit.vsix`).

From Runic MF2 Translations, settings and commands also moved to the `rax.`
namespace. The former settings still apply while the new ones are not set (and are marked deprecated in the Settings
editor), and the former command IDs still run, so keybindings keep working:

| Former (Translations extension) | Now |
| --- | --- |
| `runicTranslations.dotnetPath` | `rax.dotnetPath` (also runs `dotnet rax`) |
| `runicTranslations.serverAssembly` | `rax.translations.serverAssembly` |
| `runicTranslations.trace.server` | `rax.translations.trace.server` |
| `runicTranslations.<command>`, such as `runicTranslations.preview` | `rax.translations.<command>`, such as `rax.translations.preview` |

The Command Palette titles are the same; since 0.25 their category is **Runic Artifex**
(`Runic Artifex: Preview Message`).

## Moving to the Runic Artifex tool IDs

Runic Artifex renames its tools (SDK 0.25, Translations 0.17):

| Tool | Former ID and command | Since the rename |
| --- | --- | --- |
| Runic Artifex SDK tool | `dotnet-runic`, `dotnet runic …` | `RunicArtifex.Tool`, `dotnet rax …` (`rax …` when global) | <!-- rax-rename: keep -->
| Translations tool | `dotnet-runic-translations`, `runic-translations` | `RunicArtifex.Translations.Tool`, `rax-translations` | <!-- rax-rename: keep -->

DevKit runs whichever IDs the workspace's tool manifest lists
(`.config/dotnet-tools.json` or, since .NET 10, `dotnet-tools.json` at the root).
When a manifest lists both, the new one runs. The dev session file is
`obj/rax/dev-session.json` with `RunicArtifex.Tool` and `obj/runic/` with <!-- rax-rename: keep -->
`dotnet-runic`. A `rax dev` counts as running whether it runs under `dotnet` or <!-- rax-rename: keep -->
as the native `rax` program. Messages, views and output name the command that runs:
`dotnet runic dev`, `dotnet runic doctor` and `runic-translations` for a project <!-- rax-rename: keep -->
whose manifest lists the former IDs. Command titles, which are the same for every
project, and texts where no project is known say `dotnet rax` and `rax-translations`.

When a manifest still lists a former ID and `RunicArtifex.Tool` is available
(a tool manifest lists it, or `dotnet rax --version` or `rax --version` runs),
a notification offers the move once per workspace. Before the rename ships it shows
nothing. `rax migrate` rewrites the project: the tool manifest, package
references, MSBuild names, namespaces, `rax.json` and catalogs. **Migrate to
Runic Artifex** runs `rax migrate --dry-run --json` in the manifest's folder,
writes the report to the **Runic Artifex Translations** output channel and asks before it runs `rax migrate`.
Commit or stash your changes first: `migrate` refuses a dirty Git tree. Without
the tool, run it once with `dnx RunicArtifex.Tool migrate --dry-run`, then
without `--dry-run`. DevKit's own command and setting names stay as they
are.

## Runic Artifex SDK features

### Workspace detection

A workspace folder has a Runic Artifex SDK project when a `.csproj` up to four levels
below it (not in `bin`, `obj`, `node_modules`, `artifacts`, `dist`, `www` or a
dot directory) is a Runic Artifex Views Window project
(`RaxApplicationFrontendWindowProject`) or references a `RunicArtifex.Application.*`,
`RunicArtifex.Desktop*` or `RunicArtifex.Platform.*` package or project. Only then does the
**Runic Artifex** view container show **Dev Session**, **ViewModels** and **Doctor**, and
the status bar **Runic Artifex dev** item. A project that references only Runic Artifex
Translations packages is not a Runic Artifex SDK project. The **Translations** view shows
in any workspace with a `rax.json`. Adding or removing a project file updates
the views.

DevKit runs this scan itself: it starts once VS Code has finished starting, in
any folder, and finds the projects of either name family (`runic.json` and <!-- rax-rename: keep -->
`.rmf2` files of 0.24 too). It starts earlier, with a single file lookup and no <!-- rax-rename: keep -->
search of the folder, when the folder has `.config/dotnet-tools.json`,
`dotnet-tools.json`, `rax.json`, `translations/rax.json` or
`Frontend/translations/rax.json`, when a message file opens and when a `rax`
debug session starts. VS Code's own search for `**/*.csproj` could time out in a
folder with a large `node_modules`, so DevKit no longer depends on it.

In a folder without a Runic Artifex project DevKit shows nothing and leaves
nothing running: no output channel, status bar item, watcher or polling. A
project counts when the scan finds one, when a tool manifest at the folder's
root lists a Runic Artifex tool (either family), or when the folder has message
files. DevKit starts them once one of these is found, also in a workspace folder
added later, and when a message file opens or one of its commands, tasks or
debug configurations runs.

Only Window projects are targets of `dev`, F5, the `runic` tasks and doctor: a
project that sets `RaxApplicationFrontendWindowProject`, or an executable
(`OutputType` `Exe` or `WinExe`, or the Web or Worker SDK) that is neither a
client library (`RaxApplicationFrontendClientLibrary`) nor a test project
(`IsTestProject`, a test framework or `RunicArtifex.Application.Testing`). `dev` stops
on a library with `RAXDEV1005`, so a library is not offered; its frontend
package shows under the Window project that uses it
([Frontend dependencies](#frontend-dependencies)). A folder with only libraries
shows "No Window project" in the **Dev Session** view.

### Dev Session: `dotnet rax dev`

**Start dotnet rax dev** runs the development server and the Window, restarted
after each C# edit; **Start dotnet rax dev --no-window (frontend only)** runs
only the frontend, for a Window that the debugger starts. **Stop dotnet rax
dev** ends it. Both run as VS Code tasks: when the workspace folder has the
template's `.vscode/tasks.json` (`dotnet new rax-app --editor vscode`), the
extension runs its `rax: dev` or `rax: dev --no-window` task; otherwise it
runs its own task of type `runic`:

```jsonc
// .vscode/tasks.json
{ "type": "rax", "command": "dev", "noWindow": true }  // also "build" and "doctor"; "project" with several projects
```

Its `$rax-dev` and `$rax-dev-no-window` problem matchers are the template's:
`$msCompile`'s pattern for `dev`'s faults (`RAXDEV`) and the build's errors
(`CS`, `RAXBRIDGE`), and a background task that is ready at each
`[dev] Ready`. The pattern skips the label that `dev` writes before each line
of a process it runs (`[host] `, `[vite] `). With `RunicArtifex.Tool` 0.22 and later,
the extension runs `dev` in its own terminal and reports its problems itself,
because a problem matcher keeps every problem of a build cycle: a C# error
leaves Problems at the `[dev] Ready` after its fix (`dev` is ready only after a
build that succeeded), and warnings stay until the next cycle.

From `RunicArtifex.Tool` 0.23, `dev` also prints each frontend (Vite) error as one
line with code `RAXVITE008`, for example
`[vite] /…/Frontend/src/App.tsx(29,50): error RAXVITE008: [vite:oxc] …`, and
`[vite] [runic] Frontend errors cleared` once the files compile again
(sdk#1212). The extension's terminal shows those errors in Problems and
removes them, and only them, at the clear line; `[dev] Ready` leaves them in
place. A process task's problem matcher shows them too, but keeps them until
the next build cycle (editors#52).

The extension follows `obj/rax/dev-session.json`
(`rax.application.tool.dev-session/1`, see "Session file" in the
[RunicArtifex.Tool README](https://github.com/Runic-Artifex/sdk/blob/v0.25.0/tools/RunicArtifex.Tool/README.md#ide-contract)),
which `dev` replaces on each change, wherever `dev` was started: a task, a
terminal or another tool. The **Dev Session** view shows the state, the
development server (open it in the browser), the Window's process or "started by
the IDE", the pages, the debug endpoints and the generated clients' directory.
`"starting"` and `"ready"` count only while the file's top-level `processId` is a
running `dotnet rax dev`: a `dev` that was killed (for example when VS Code
quit while its task ran) leaves `"ready"` behind, and the extension shows it as
stopped (`stopped (process 41250 exited)`). On Linux and macOS it checks the
process's command line, so a process ID that another program reuses also reads
as stopped; on Windows it checks that the process is `dotnet.exe` or
`RunicArtifex.Tool.exe`. The file is read again on each change and every 2 seconds.
For such a killed `dev`, the extension touches `obj/rax/dev-stopped` beside the
session file once, as `dev` does when it stops, so the next build puts the
production frontend back in `www/`.
**Stop dotnet rax dev** ends the task; a `dev` started in a terminal gets the
signal of Ctrl+C after you confirm (on Windows, stop it in its terminal).

With `RunicArtifex.Tool` 0.22 and later (the tool manifest's version, else
`dotnet rax --version`), the extension's own `dev` task passes
`--debug-endpoint` when `dev` runs its Window, so a CS-WebUI Window opens its
DevTools Protocol port (D070.17), and runs `dev` with `RAX_DEV_STOP_ON_INPUT=1`
in a terminal of its own. **Stop dotnet rax dev**, Ctrl+C in that terminal and
closing it write `stop` to `dev`'s standard input and close it, so `dev` stops
as on Ctrl+C on every platform, also on Windows: the session file says
`"stopped"` and the development pages leave `www/`. Only when `dev` has not
exited within 10 seconds is it ended by force: on Windows its process tree; on
Linux and macOS SIGINT, then SIGKILL, to the process group that holds the
`dotnet` launcher, `dev` and the processes `dev` started, as Ctrl+C in a
terminal does. The launcher forwards neither signal, so signalling it alone
left `dev` running (editors#53). With an older tool, and for the
template's own `rax: dev` tasks, the task runs and stops as before.

### F5: debug the Window

**Debug the Window (F5 with dotnet rax dev --no-window)** starts the
template's `Window` configuration (`.vscode/launch.json`, `preLaunchTask`
`rax: window`) when the folder has one. Otherwise, and for F5 in a workspace
without a `launch.json`, it uses the extension's `runic` configuration:

```jsonc
// .vscode/launch.json
{ "type": "rax", "request": "launch", "name": "Runic Artifex: Window" }
```

It starts `dotnet rax dev --no-window` (or reuses one that runs; a `dev` that
runs the Window itself is restarted after you confirm), waits until the session
file says ready, builds the project, and starts the program that `dotnet run`
would start (MSBuild's `RunCommand`; on macOS the development bundle's
executable) under the C# extension's `coreclr` debugger. It needs the
[C# extension](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csharp).

The build is the `coreclr` configuration's `preLaunchTask` (the folder's `build`
task when its `tasks.json` has one, else DevKit's own), so **Restart**
(Ctrl+Shift+F5) builds again before it starts the Window, with the same
arguments under the same `dev`. A build with errors stops the launch as any
`preLaunchTask` does (`debug.onTaskErrors`). When your `runic` configuration
has a `preLaunchTask` of its own, DevKit builds before it, and Restart builds
through `preRestartTask` unless you set that too. Restart doesn't stop or
restart `dev`, and stopping the session leaves `dev` running.

The `runic` configuration debugs the Window's .NET code only: it gives the
Window no DevTools port and attaches no JavaScript debugger to the page. For a
page breakpoint, use the template's "Window + WebView2 (Windows)" or "Window +
WebKitGTK (Linux)" compound, or attach to the page yourself.

When the `dev` that F5 started exits before its session is ready, F5 stops at
once with `dev`'s exit code and last output lines (all of them in the Runic Artifex
output and the task terminal). On a fresh clone whose local tools aren't
restored (`Run "dotnet tool restore" …`), the error offers **Restore tools**,
which runs `dotnet tool restore` in the project's folder as a task; press F5
again afterwards. DevKit doesn't restore by itself. The template's `Window`
configuration restores the tools in its `preLaunchTask`.

**Run and Debug** lists one `runic` entry per Window project and `Project`
launch profile ("Runic Artifex: Acme.App (Mock data)"; "Runic Artifex: Acme.App" when the
project has one profile or none), under the project's folder, and a new
`launch.json` gets the same entries.

**Arguments, variables and working directory.** DevKit builds the Window's
command line the same way for every launch:

1. **Arguments:** the project's (MSBuild's `RunArguments`, which the SDK makes
   from `StartArguments`), then the launch profile's `commandLineArgs`, then the
   configuration's `args`. All three are passed; `dotnet run` alone drops the
   profile's arguments when the project sets some. Each command line is split as
   .NET splits one, so `/config:"C:\Program Files\Acme\dev.json"` stays one
   argument with its backslashes, and slash options such as `/mock` pass
   unchanged.
2. **Variables**, lowest first: `DOTNET_ENVIRONMENT=Development`, the profile's
   `environmentVariables`, `envFile`, `env`, and last the variables the session
   file names for the Window (`RAX_APPLICATION_DEVELOPMENT_ASSETS` without a
   development server).
3. **Working directory:** `cwd`, else the profile's `workingDirectory` (relative
   to the project folder), else MSBuild's `RunWorkingDirectory`, else the
   project folder.

The profile is the first `Project` profile of the project's
`Properties/launchSettings.json`, or the one `launchProfile` names (`null` for
none). DevKit applies it itself, so the C# debugger does not apply it again. As
Visual Studio does, it refuses a `launchSettings.json` whose variable,
`commandLineArgs` or `workingDirectory` is not a string (`"PORT": 8080`), and
says how to write it (`"PORT": "8080"`).

| Attribute | |
| --- | --- |
| `project` | The Window's project, relative to the workspace folder; optional with one Window project |
| `launchProfile` | A `Project` profile's name, or `null` for none; the C# debugger's `launchSettingsProfile` is read the same way. A name that isn't a `Project` profile stops F5 with an error |
| `launchSettingsFilePath` | Another `launchSettings.json` |
| `args` | More arguments, after the project's and the profile's: an array as it is, or a command line |
| `cwd`, `env`, `envFile` | As in a `coreclr` configuration, in the order above |
| `devArgs` | More options for the `dotnet rax dev --no-window` that F5 starts (not for one that already runs); they replace the profile's `rax.devArguments` |

Every other attribute (`console`, `stopAtEntry`, `justMyCode`, `logging`,
`symbolOptions`, …) is passed to the C# debugger unchanged, including options of
a newer C# extension that DevKit doesn't list.

**Arguments for Debug builds only**, such as a `/mock` mode, go in MSBuild's
`StartArguments`, in a `PropertyGroup` for the Debug configuration.
`launchSettings.json` has no configuration conditions, so a profile's
`commandLineArgs` reach Release runs too:

```xml
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <StartArguments>/mock</StartArguments>
</PropertyGroup>
```

`dotnet run`, `dotnet rax dev`, Visual Studio's F5 and DevKit's F5 all pass
it, with or without an application host, and Release builds don't get it.
Don't set `RunArguments` itself: without an application host it holds
`exec "<dll>"`. Keep profiles, variables, the working directory and per-run
arguments in `launchSettings.json`. A plain `coreclr` configuration (the
template's "Window") reads the first profile but not `StartArguments`; give it
`args` instead.

### Frontend dependencies

A Window project's page can import the frontend packages of other projects: a
client library's package or a JavaScript workspace package
([Library packages](https://github.com/Runic-Artifex/sdk/blob/v0.25.0/packages/dotnet/RunicArtifex.Application.Views/README.md#library-packages),
SDK 0.24). The **Dev Session** view lists them under **Frontend
dependencies**, dependencies first, one row per package with its owning project,
its state and how `dev` keeps it current: `built`, `building`, `failed` (with
`dev`'s message below it), `not built` (an exported file is missing), `source`
(no build step), `build off`, and "rebuilt on change", "watched by its watch
script" or "watched by Vite". Selecting a row opens its `package.json`.

- **While `dev` runs**, the rows come from the session file's `dependencies`
  (`RunicArtifex.Tool` 0.24, see "Library packages under dev" in the
  [RunicArtifex.Tool README](https://github.com/Runic-Artifex/sdk/blob/v0.25.0/tools/RunicArtifex.Tool/README.md#library-packages-under-dev)).
- **Otherwise**, and with a `dev` before 0.24, whose session file has no
  `dependencies`, they come from the graph the last build wrote
  (`obj/rax/frontend-graph.json`, `rax.frontend-graph/1`): a compiled package
  is built when every file it exports exists. The view also says when the
  frontend is not a member of its workspace (`RAXBRIDGE087`) or the workspace
  has no lock file (`RAXBRIDGE026`). Without the graph (a fresh clone, or Views
  targets before 0.24) the view shows the last session's list, or none.

**Build Frontend Dependencies (dotnet build)** builds the Window project (the
template's `build` task when the folder has one). The Views targets install the
workspace and build every package the page depends on, so DevKit has no build
logic of its own.

On a fresh clone, when the frontend declares dependencies and its workspace root
has no `node_modules`, the status bar shows **Install frontend dependencies**,
and the **Dev Session** view a "not installed" row. Clicking either asks to run
the install the Views targets run, at the workspace root
(`bun install --frozen-lockfile --ignore-scripts`,
`pnpm install --frozen-lockfile --ignore-scripts` or `npm ci --ignore-scripts`)
in a task terminal. After a build whose graph lists packages that are not built,
the status bar offers **Build frontend dependencies** instead. DevKit never
installs or builds by itself: both run package-manager code, so they wait for
your click, and `dotnet build`, `dev` and F5 install and build through MSBuild
anyway. Workspace trust applies, since the extension does not run in Restricted
Mode.

### Doctor and Runic Artifex diagnostics

**Run dotnet rax doctor** runs `dotnet rax doctor --format json --fail-on never`
for the project and lists every check in the **Doctor** view, failures first,
with its remediation. Failing checks and warnings also appear in the Problems
panel on the project file; their quick fix **Run dotnet rax doctor again**
checks again. Diagnostics with Runic Artifex codes (`RAXBRIDGE`, `RAXDEV`, `RAXTOOL`,
`RAXPKG`, `RAXCLI`), from the `dev` and build tasks' problem matchers, get the quick
fix **Show <code> in the Runic Artifex diagnostics catalog**, which opens the code's entry
at the release tag of the project's `RunicArtifex.Tool` tool; `RAXDEV1007`,
`RAXDEV1008` and `RAXTOOL1009` also offer to run doctor.

The frontend workspace and dependency diagnostics of SDK 0.24 point at the
file to change and offer the change:

| Code | Quick fixes |
| --- | --- |
| `RAXBRIDGE026` (no lock file) | Create the lock: run `<manager> install --ignore-scripts` in the workspace root (or the frontend) in a terminal; open its `package.json` |
| `RAXBRIDGE087` (not a workspace member) | Add the frontend to the root `package.json`'s `workspaces`; open it (`pnpm-workspace.yaml` for pnpm) |
| `RAXBRIDGE088` (exports missing) | **Build frontend dependencies**, or add a `build` script when the package has none; open the package's `exports` |
| `RAXBRIDGE089` (package manager mismatch) | Remove the member's `packageManager`; open the workspace's `package.json` |
| `RAXBRIDGE090` (Node.js, Bun or the package manager does not run) | Open the install page of Node.js, Bun or pnpm |
| `RAXDEV1018` (a dependency failed under `dev`) | Show the frontend dependencies, and the `package.json` of the package the line names (`[shared-ui]`) |

### ViewModels

The **ViewModels** view lists the ViewModels with a generated Bridge and their
members (state, setters, command state, commands, interactions, View requests)
from the development source map that each build writes
(`obj/<Configuration>/<TargetFramework>/rax-bridge/sources.json`, the newest
one; see "Development source map" in the
[RunicArtifex.Application.Views README](https://github.com/Runic-Artifex/sdk/blob/v0.25.0/packages/dotnet/RunicArtifex.Application.Views/README.md#development-source-map)).
Selecting an entry (**Open C# Member**) opens its C# location: a command at its
handler, a CommunityToolkit `[ObservableProperty]` at its field. The view follows
each build, also the rebuilds of `dotnet rax dev`. Entries without a location
(a build without a PDB) are listed without one.

### Translations

The **Translations** view shows `rax-translations status` for each
`rax.json` project of the workspace: per locale the coverage, with the details
of **Show Translation Status** in its tooltip. It follows saved changes, as the
status bar coverage does.

### Commands

| Command | What it does |
| --- | --- |
| Runic Artifex: Start dotnet rax dev | The development server and the Window |
| Runic Artifex: Start dotnet rax dev --no-window (frontend only) | The frontend; the debugger starts the Window |
| Runic Artifex: Stop dotnet rax dev | Ends the task, or a `dev` started in a terminal |
| Runic Artifex: Debug the Window (F5 with dotnet rax dev --no-window) | The template's `Window` configuration, or the extension's |
| Runic Artifex: Open the Development Server | The session's development server in the browser |
| Runic Artifex: Open the dev Session File | `obj/rax/dev-session.json` |
| Runic Artifex: dotnet rax dev Actions… | The status bar item's choices |
| Runic Artifex: Run dotnet rax doctor | The Doctor view and Problems |
| Runic Artifex: Build Frontend Dependencies (dotnet build) | Builds the Window project, and with it its frontend packages |
| Runic Artifex: Install Frontend Dependencies | The workspace's locked install, after you confirm |
| Runic Artifex: Show Frontend Dependencies | The **Dev Session** view's dependency tree |
| Runic Artifex: Open package.json | From a dependency row |
| Runic Artifex: Run Package Manager | From the `RAXBRIDGE026` quick fix |
| Runic Artifex: Refresh ViewModels | Rereads the development source map |
| Runic Artifex: Open C# Member | From the ViewModels view |
| Runic Artifex: Refresh Translation Status | The Translations view |
| Runic Artifex: Show SDK Output | The **Runic Artifex SDK** output (dev session changes, doctor) |

## Install the tool

The extension runs the workspace's own `rax-translations` .NET tool, so the
language server always matches the project's Translations release. It does not
install or restore tools for you. In the repository (or solution) root:

```sh
dotnet new tool-manifest --output .config
dotnet tool install RunicArtifex.Translations.Tool --version <VERSION>
dotnet tool restore
```

Use the same exact version as the project's Translations packages, and
commit `.config/dotnet-tools.json`; collaborators then run only
`dotnet tool restore`. The tool needs the .NET 10 runtime. Projects created with
the `rax-translations` templates already contain the manifest.

## Starting and status

Open a trusted workspace containing a restored local `rax-translations` .NET
tool. The extension starts `dotnet tool run rax-translations -- lsp` from the
nearest tool-manifest directory.
If the server cannot start (no tool manifest, an unrestored tool, a missing
.NET runtime), a notification says why once per workspace folder, with
**Show output** and **How to install the tool**; **Runic Artifex: Restart Language
Server** tries again. The status bar shows the server state for the active
`.mf2`, `.ramf2` or `rax.json` file and, while the server runs, the catalog ID
and the file's locale (`Runic Artifex: app · de`). Select it, or run **Runic Artifex: Show
Output**, for the server log.

For SDK development, set `rax.translations.serverAssembly` to the built tool DLL;
`rax.dotnetPath` selects the installed .NET executable. Separate
workspace folders get separate server instances; the server's `runic.*` commands
(such as the **Mark reviewed** quick fix's) are registered once and run against
the folder of the file they name. Restarting reopens unsaved
buffers; stopping releases watchers and terminates the language-server client.
For grouped projects, declared `sourceRoots` inside the opened workspace are
covered by one canonical recursive watch plan, so mounted add/change/delete/rename
events outside the config directory are reconciled without duplicate nested
watchers. Open a common containing workspace for such mounts; roots outside that
boundary and symlink/reparse-point escapes are not watched.

## Diagnostics, hover and `rax.json`

Diagnostics cover the whole catalog, not only open files: while any file of a
project is open, catalog errors and warnings in its closed translations and in
`rax.json` appear in the Problems view, and they are cleared when the last
file of the project closes. Each `RAXTR` code links to its entry in the
[diagnostics reference](https://github.com/Runic-Artifex/translations/blob/v0.17.0/docs/guides/translations/diagnostics.md)
at the release tag of the tool. Hover over a message in a translation shows the
base-locale text with its comments and `@param` descriptions, and its review
state from the project's review file (`<catalog>.review.json` beside
`rax.json`, the file `rax-translations review mark` and the Translations
Editor write), marked stale when the source changed since it was recorded.

A stale review entry is reported as `RAXTR0090`; its quick fix **Mark … reviewed**
records the entry's state again for the source on disk in the review file. It is
offered, and runs, only while the files with the base message and the translation
have no unsaved changes. Review warnings, hover and quick fixes also work while
the catalog has errors elsewhere, such as a locale that misses keys.
`RAXTR0095` (plural categories that fall to `*`) has a quick fix that adds the
missing variants as copies of the `*` variant.

`rax.json` files are validated and completed against the project schema
bundled with the extension, copied from the specification on every build. A
file that declares `$schema` uses that schema instead (VS Code downloads the
published URL); templates write the published `project-v1.schema.json` URI.

## Commands and preview

| Command | What it does |
| --- | --- |
| Runic Artifex: Restart Language Server | Stops and starts the language server; reopens unsaved buffers |
| Runic Artifex: Show Output | The language server's log |
| Runic Artifex: Preview Message | The message preview panel |
| Runic Artifex: Change Preview Samples | Another `@example` sample set, or custom values |
| Runic Artifex: Change Preview Locale | The open panel's language, pseudo-locales included |
| Runic Artifex: Change Preview Regional Locale | The locale a user requests, such as `de-CH` for `de` text |
| Runic Artifex: Change Preview Time Zone | The zone `timeZone=local` formats in |
| Runic Artifex: Rename Input in Resource Sources | F2 on the input (protocol 2), or a pick list and an input box (0.13) |
| Runic Artifex: Rename Slot in Resource Sources | F2 on the slot reference (protocol 2), or a pick list and an input box (0.13) |
| Runic Artifex: Rename Resource in Resource Sources | F2 on the resource (protocol 2); renames in resource sources only |
| Runic Artifex: Extract Group to Directory | The Extract code action (protocol 2) |
| Runic Artifex: Inline Resource into Ancestor | The Inline code action (protocol 2), or a file dialog (0.13) |
| Runic Artifex: Export XLIFF | One XLIFF 2.1 document per translated locale |
| Runic Artifex: Import XLIFF (dry run) | What an import would do, written to the output |
| Runic Artifex: Override Library Message… | Adds a library message to the application's overrides |
| Runic Artifex: Show Translation Status | Coverage per locale |
| Runic Artifex: Import .resx or i18next Catalog | A dry run, then the import after you confirm |
| Runic Artifex: Refresh Translation Status | The Translations view |

**Export XLIFF** writes one XLIFF 2.1 document per translated locale into a
folder you choose, and **Import XLIFF (dry run)** reports what importing a
translated document would do, unit by unit, without writing anything (the
output goes to **Runic Artifex: Show Output**). Both use the project of the active file (the
nearest `rax.json` above it), or ask which project when no file of one is
active and the workspace has several. Both run the workspace's local
`rax-translations xliff` tool, the same code as the Translations Editor; apply
an import with `rax-translations xliff import` or the editor.

## Library catalogs and overrides

An application overrides the text of a library catalog that an installed package packs (rax.json `"overrides"`,
`translations/overrides/<catalog>/<locale>.ramf2`). The language server finds the library in the restore output
(`obj/project.assets.json`) or in `node_modules`, as the build and the Vite plugin do, and treats override sources as
overlays on it: an unknown key (`RAXTR0103`), changed inputs and markup in a plain-text message are reported as the build
reports them, completion offers the library's keys and inputs, hover shows the library's base text (and its text in the
file's locale, or the fallback of a locale the application adds), and **Go to Definition** opens the library's source as
a read-only document. A library update that changes the base text of an overridden message is reported (`RAXTR0090`).
Restore the project first; without the package the override sources report `RAXTR0104`. The extension watches the restore output
(`obj/project.assets.json`) and the package managers' install state and lockfiles, so the language server picks up a restore or an install
without a restart.

**Override Library Message…** asks for an installed library catalog, one of its messages and a locale (a library locale,
or another one the application adds; a typed tag is canonicalized, so `de_ch` becomes `de-CH`), then runs the workspace's local `rax-translations overrides add`: it adds the
message to `translations/overrides/<catalog>/<locale>.ramf2`, seeded with the library's text and with the base text as
comments, records that base text, lists the catalog in rax.json `"overrides"` when needed, and opens the file at the
message.
**Show Translation Status** shows `rax-translations status` for the project:
per locale the messages translated, served by a fallback locale, missing and
stale, the coverage, and whether missing translations are errors or warnings
(the locale's `validation.translationCompleteness`), the same report as the
command line and the Translations Editor. The status bar adds the coverage of
the active file's locale (`Runic Artifex: app · de 87.5%`, details in the tooltip); it
follows saved changes.

**Import .resx or i18next Catalog** migrates an existing catalog into the
project's `.ramf2` sources with `rax-translations import`: it runs a dry run
first, shows its outcome per message in **Runic Artifex: Show Output**, and imports
after you confirm, optionally replacing the text of messages that already exist.

The Translations commands in the Command Palette provide inert example previews,
group extraction/inlining for `.ramf2`, and explicitly source-only
input/slot/resource renames. Preview asks the server to execute the selected
semantic contract's verified .NET runtime plan and renders the returned inert runs. Links/actions are
inert, icons are placeholders and custom markup is labeled; no application
callbacks or application startup are involved. Custom renderer code is never
loaded by the extension.

**Preview Message** offers every `@example` sample set plus custom values. The
selected locale and values are remembered per message during the extension
session; reopening a preview reuses them. **Change Preview Samples** lets you
choose another example or edit custom values. **Change Preview Locale** switches
the open panel's language; it also lists the pseudo-locales that `rax.json`
configures (`pseudoLocales`: `en-XA`, `ar-XB`), which the server generates from
the base locale exactly as a `--pseudo-locales` build does (read-only).
**Change Preview Regional Locale** sets the locale a user requests, such as
`de-CH` for `de` text: numbers and dates then format as the runtime formats a
`de-CH` request that resolved to `de`. **Change Preview Time Zone** sets the zone
that `timeZone=local`, the default of `:datetime` styles, formats in (`utc`, an
IANA zone, or the host's). The panel names the requested locale, how it relates
to the shown locale (exact, parent or related), the locale numbers and dates
formatted in and the time zone, and lays the text out in the locale's direction.
The regional locale and time zone stay for the next message. Samples for the
128 most recently previewed message/locale combinations are retained. The panel refreshes from
the latest unsaved resource/configuration buffers and watched source changes.
Out-of-order requests and cancelled selections cannot replace a newer preview.

The LSP owns direct and grouped MF2 plus configuration synchronization. Existing C#, TypeScript,
Svelte language services retain their files. Resource-source edits are not
application-call-site refactors. In a workspace containing application or other
non-resource sources or unindexable links, standard resource F2 asks before it
renames in resource sources only (Translations 0.14), or refuses (Translations
0.13), where the explicit **Rename Resource in Resource Sources** command
intentionally applies the narrower transaction. Use the native language service
for generated API usages and review source-only input/slot operations against
application bindings. Unsupported language operations must not be treated as a
successful whole-application rename.

### Refactorings: F2 and the light bulb

With Translations 0.14 (the language server's protocol 2, which the extension
requests with `initializationOptions.raxProtocol: 2`), the Translations
refactorings take the editor's standard paths, and the server applies their
edits. The host test runs them against `RunicArtifex.Translations.Tool` 0.14.0:

- **F2** renames a resource, an MF2 local, a caller input (on `$name`, in every
  locale's resource) or a slot reference (on the value of `ref=`, also in the
  `rax.json` slot contracts).
- **The light bulb** (Ctrl+.) on a group's name offers **Extract group 'x' to
  x/en.ramf2**; in a feature-local resource it offers **Inline into
  ../en.ramf2**, one action per ancestor resource of the same locale (this
  replaces the file dialog). VS Code deletes the inlined file as part of the
  edit. Visual Studio cannot delete files through LSP, so there the server
  empties the file and DevKit for Visual Studio deletes it once it is
  saved (see its
  [README](../visualstudio/README.md#refactorings-f2-and-the-light-bulb)).
- A resource rename in a workspace with application sources asks first, with
  **Rename in resource sources** or **Cancel** (the server's
  `window/showMessageRequest`).
- The server builds a light-bulb refactoring's edit when VS Code resolves the
  action, and rejects it as outdated when files changed meanwhile, for example
  through the file watcher after a save. The extension then resolves the action
  once more; if that is outdated too, it says so in a warning (run the action
  again) instead of applying nothing silently (editors#32).

The palette commands remain: **Rename Input**, **Rename Slot** and **Rename
Resource in Resource Sources** move the cursor to the symbol and open the F2
rename box; **Extract Group to Directory** and **Inline Resource into Ancestor**
open the code action of that kind. With Translations 0.13 they keep their 0.21
behaviour (a pick list and an input box, a file dialog for Inline), and F2
renames resources and MF2 locals only. The extension asks the server for
protocol 2 and falls back when it does not offer it; **Runic Artifex: Show Output**
logs `Runic Artifex protocol 1` or `2` for each workspace folder.

## VS Code and Visual Studio

DevKit for Visual Studio has the same Runic Artifex SDK and Translations
features, with Visual Studio's own menus, tool window and Error List. The
[Visual Studio README](../visualstudio/README.md#visual-studio-and-vs-code)
compares the two extensions feature by feature and lists what Visual Studio
does not have yet.

## Build and test

Build and test in the editors development shell (see the repository
README), from the `vscode` directory:

```sh
bun install --frozen-lockfile
bun run check
bun run test
bun run build
bun run test:host
bun run package
```

The host check uses the installed `code`, or `VSCODE_EXECUTABLE_PATH`, with an
isolated profile, extension directory and a multi-root workspace of a copy of
`fixtures/ramf2` (Translations only), of `fixtures/sdk-app` (a Runic Artifex SDK
project) and a second copy of `fixtures/ramf2`, whose own language server shows
that the folders share the server's `runic.*` commands. Each Translations fixture gets the repository's
`.config/dotnet-tools.json`, and `dotnet tool restore` installs that
`RunicArtifex.Translations.Tool` release from NuGet, so the extension starts the
language server as it does in a user's workspace. The SDK fixture is never
built: the test writes the session file and the source map that `dotnet rax
dev` and the build would, with a stand-in `dotnet rax dev` process whose death
the session must follow, and a stand-in `dotnet` answers `dotnet rax doctor`. Set
`RAX_TRANSLATIONS_SERVER_ASSEMBLY` (or `RAX_TRANSLATIONS_SERVER`) to a built
`RunicArtifex.Translations.Tool.dll` to test a local server build instead. The test
follows the protocol the server offers: against a protocol 2 server (Translations
0.14) it also runs F2 on an input and the Inline Resource and Extract Group code
actions through the palette commands, and checks that the `runic.*` commands
apply their edits. `bun run test:host:protocol2` requires protocol 2 and fails
against an older server:

```sh
RAX_TRANSLATIONS_SERVER=<rax-translations-sdk>/tools/RunicArtifex.Translations.Tool/bin/Release/net10.0/RunicArtifex.Translations.Tool.dll \
  bun run test:host:protocol2
```
 The check requires an assertion
report, not merely a zero CLI exit code. Failure logs are retained under
`artifacts/host-failure`. Packaging produces `artifacts/runic-devkit.vsix`;
no marketplace upload or user-profile installation is part of these commands.

The `version` in `package.json` is a placeholder. `bun run package` (`package.mjs`)
stamps the release version of `eng/version.json`, mapped to `x.y.z`, into a
staged copy and packs that: the plain `0.8.0` becomes `0.8.1000`, `1.0.0-rc.N`
becomes `1.0.(500 + N)` packaged with `--pre-release`, and the final `1.0.0`
becomes `1.0.1000`. It fails if the VSIX does not carry that version, the
pre-release flag of a `-preview.N`/`-rc.N` release, and the Preview label. See
[IDE extension versions](https://github.com/Runic-Artifex/editors/blob/main/eng/release/README.md#ide-extension-versions) for
the full mapping. Each GitHub release attaches the attested VSIX that CI built.

The language client follows Microsoft's [Language Server Extension Guide](https://code.visualstudio.com/api/language-extensions/language-server-extension-guide).
