# Runic Artifex editor extensions

The editor extensions for [Runic Artifex](https://github.com/Runic-Artifex): the Runic Artifex
SDK's development loop (`dotnet rax dev`, F5 of the Window, doctor, the
ViewModel/Bridge tree) and authoring direct `.mf2` and grouped `.ramf2` Runic Artifex
Translations resources through the Runic Artifex language server.

| Directory | Extension | Package |
| --- | --- | --- |
| [`vscode/`](vscode/README.md) | **Runic Artifex DevKit** for VS Code: Runic Artifex SDK and Translations. Store ID `runic-artifex.runic-devkit` | `runic-devkit.vsix` |
| [`visualstudio/`](visualstudio/README.md) | **Runic Artifex DevKit** for Visual Studio 2026 (Windows x64): Runic Artifex SDK and Translations. Store ID `runic-artifex.runic-devkit-vs`, VSIX identity `RunicArtifex.DevKit.VisualStudio` | `runic-devkit-vs.vsix` |

Install them from the stores (since 0.22.0) or from a VSIX file:

| Editor | Store | VSIX |
| --- | --- | --- |
| VS Code | [VS Code Marketplace](https://marketplace.visualstudio.com/items?itemName=runic-artifex.runic-devkit) (`code --install-extension runic-artifex.runic-devkit`); release candidates as pre-releases | `runic-devkit.vsix` from the [GitHub releases](https://github.com/Runic-Artifex/editors/releases) |
| Visual Studio 2026 | [Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=runic-artifex.runic-devkit-vs) (**Extensions > Manage Extensions**); final versions only | `runic-devkit-vs.vsix` from the GitHub releases, also for release candidates |
| VSCodium, Cursor, Windsurf and other Open VSX editors | Not on Open VSX (deferred, D070.15) | `runic-devkit.vsix` from the GitHub releases |

Both moved here from
[translations](https://github.com/Runic-Artifex/translations)
with their history (`tools/vscode-rax-translations`,
`tools/visualstudio-rax-translations`). Each release
attaches both VSIX files to
the [GitHub releases](https://github.com/Runic-Artifex/editors/releases)
of this repository and, since 0.22.0, publishes them to the Marketplaces above
([Stores](eng/release/README.md#stores)). Since 0.20 the VS Code
extension is the one Runic Artifex extension for the Runic Artifex SDK and Translations; its Runic Artifex
SDK views stay hidden in workspaces without a Runic Artifex SDK project. Since 0.22 the
Visual Studio extension has them too: `dotnet rax dev`, Debug the Window with
.NET and page breakpoints in one session, doctor and the ViewModels tree. The
[Visual Studio README](visualstudio/README.md#visual-studio-and-vs-code)
compares the two extensions feature by feature.

Since 0.22 both extensions are DevKit (**Runic DevKit**, since 0.25 **Runic Artifex DevKit**) and have new identities. The
editors install them next to the former ones, so uninstall those: **Runic**
(`runic-artifex.runic`, 0.20–0.21) or **Runic MF2 Translations**
(`runic-artifex.runic-translations`, up to 0.11) in VS Code
([Moving from Runic or Runic MF2 Translations](vscode/README.md#moving-from-runic-or-runic-mf2-translations)),
and **Runic MF2 Translations** (`Runic.Artifex.Translations.Rmf2`) in Visual Studio
([Moving from Runic MF2 Translations](visualstudio/README.md#moving-from-runic-mf2-translations)).
Both extensions say so when they find a former one.

## Language server and supported Translations versions

Neither extension bundles a language server. Each runs the workspace's own
`RunicArtifex.Translations.Tool` .NET tool (`dotnet tool run rax-translations -- lsp`),
so the server always matches the project's Translations release. Install it in
the repository or solution root with the same version as the project's
`RunicArtifex.Translations` packages:

```sh
dotnet new tool-manifest --output .config
dotnet tool install RunicArtifex.Translations.Tool --version <VERSION>
```

| Translations (`RunicArtifex.Translations.Tool`) | Extensions |
| --- | --- |
| 0.17.0 | DevKit 0.25.0 and this repository's `main`, the 0.25 release train (the rename to Runic Artifex) with Runic Artifex SDK (sdk) 0.25.0 and Runic Artifex Command Line 0.16.0; CI runs the VS Code host test against this release from NuGet. Its language server speaks protocol 2 in both spellings, the new one (`experimental.rax`) and the former one, so DevKit 0.24 keeps working with it too |
| 0.16.0 | DevKit 0.24.0, the 0.24 release train with Runic Artifex SDK 0.24.0, under the tool's former ID; DevKit 0.25.0 still works with it (a 0.24 project's language server, which speaks only the former spelling). Its language server speaks only protocol 2, which DevKit 0.22 and later ask for; DevKit 0.21 and earlier cannot use it |
| 0.15.1 | DevKit 0.23.0 and 0.23.1, with Runic Artifex SDK 0.23.0; 0.24.0 still works with it |
| 0.15.0 | Use 0.15.1 instead, which fixes a flaw in 0.15.0's pack loading ([GHSA-24g5-pcc5-4fg7](https://github.com/Runic-Artifex/translations/security/advisories/GHSA-24g5-pcc5-4fg7)) |
| 0.14.0 | DevKit 0.22.0, with its protocol 2 refactorings (F2 for inputs and slots, Extract Group and Inline Resource); 0.23.0 still works with it |
| 0.13.0 | DevKit 0.21.0; 0.22.0 still works with it, without the protocol 2 refactorings |
| 0.12.0 | DevKit 0.20.0 |
| 0.11.0 and older | The VSIX files attached to that [Translations release](https://github.com/Runic-Artifex/translations/releases) |

The `lsp` protocol is outside the Translations 1.0 compatibility rules, so use a
Translations release listed here. The tested release is the version in
[`.config/dotnet-tools.json`](.config/dotnet-tools.json); see
[Language server](eng/release/README.md#language-server) for how to move it.

## Development environment

On NixOS (or any system with Nix), the flake provides the pinned .NET SDK
(`global.json`), Node (`.node-version`), Bun, Python and actionlint:

```sh
direnv allow      # or: nix develop
dotnet tool restore
```

Without Nix, install the .NET SDK of `global.json`, Node of `.node-version`, Bun
1.4.4 and Python 3.

## Build, test and package

VS Code extension (any platform), from `vscode/`:

```sh
bun install --frozen-lockfile
bun run --bun check        # TypeScript
bun run --bun test         # unit tests
bun run package            # artifacts/runic-devkit.vsix
bun run test:host          # VS Code extension host against the pinned language server (needs `code`)
```

Visual Studio extension: the installable VSIX needs Visual Studio's full-framework
MSBuild on Windows:

```powershell
msbuild visualstudio/RunicArtifex.DevKit.VisualStudio.csproj /restore /m:1 /p:Configuration=Release
python visualstudio/package.py --configuration Release   # visualstudio/artifacts/runic-devkit-vs.vsix
```

On Linux, `dotnet build visualstudio` cross-compiles the extension (no VSIX) and
`python3 visualstudio/package.py --check-source` checks the source manifest. The
native integration check is described in the
[Visual Studio extension README](visualstudio/README.md#windows-integration-check).

Repository checks: `bun test eng` (version mapping and release scripts),
`bun eng/translations.mjs --check` (bundled `rax.json` schema) and `actionlint`.

Both packages are stamped with the version in `eng/version.json`; see
[Releasing the editor extensions](eng/release/README.md).

## License

[MIT](LICENSE)
