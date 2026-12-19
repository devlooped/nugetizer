# NuGetizer: design notes

Build, test and formatting commands are in [.github/copilot-instructions.md](.github/copilot-instructions.md).

## Agent skill packing

`_InferPackageSkills` runs after candidate collection in each packable inner build.
`CollectPackageSkills` validates discovered and explicit manifests, respects candidate
`Pack=false` exclusions and emits framework-independent `PackageFile` paths. Remove matching
inference candidates by full path so `PackNone` and content inference cannot add a second copy.
YamlDotNet is internalized in the task assembly. The Tasks project removes its own skill from
the general build assets and packs it through discovery. See `given_package_skills`.

## Project reference traversal and parallel builds

`_GetReferencedPackageContents` (src/NuGetizer.Tasks/NuGetizer.targets) calls `GetPackageContents` on each
nugetized project reference. MSBuild starts a separate configuration of a project for each distinct set of
global properties, and global properties are inherited by every project a configuration calls. A configuration
that builds compiles into the same `obj` folder as the normal build, so in a parallel build two of them race
(`CS2012`, file in use).

Rules that keep packing from building anything twice:

- References are called with the global properties a normal build uses: `SetConfiguration`, `SetPlatform`,
  `SetTargetFramework` and the reference's own `AdditionalProperties`. Packaging projects add no
  `AdditionalProperties` to their references.
- The referencing project decides package paths for referenced contents (`IsPackaging` metadata from its own
  `BuildingPackage`); `BuildingPackage` isn't passed down.
- Two inputs change what a reference infers, so they are passed as global properties, for `GetPackageContents` only:
  - `PackFolder`/`PackFrameworkSpecific`, from `PackFolder` metadata on the reference, or the referencing project's
    own for `PrivateAssets=all`. They drive item folders, `PackNone`, `PackFrameworkReferences` and the
    `Microsoft.Build*` dependency defaults inside the reference.
  - `_PackAsPrivateAssets=true`, for `PrivateAssets=all`. NuGetizer.props and NuGetizer.Shared.targets turn it into
    `IsPackable=false`. `IsPackable` itself isn't passed, since it can't be told apart from a command-line
    `-p:IsPackable=false` of the whole build.
- NuGetizer.Shared.targets adds those three properties to `_GlobalPropertiesToRemoveFromProjectReferences`, which
  every project reference call of the common targets (`ResolveProjectReferences` and the rest) removes. So they
  reach the reference's own references through `GetPackageContents` (keeping their inherited meaning), never
  through a build.

`given_parallel_builds` checks these rules from the global properties of started projects.

## Website

`docs/` is the website, a [Lunet](https://lunet.io) site (`config.scriban`) published to GitHub Pages
at https://www.devlooped.com/nugetizer by `.github/workflows/site.yml`. `pwsh docs/build.ps1` builds
it into `docs/.lunet/build/www` and `pwsh docs/build.ps1 -Serve` serves it (`dotnet tool install -g lunet`).
It follows the `jqlite` and `jsontron` websites (`lunet-io/templates`, custom palette from
`img/nugetizer.svg` in `docs/css/nugetizer.scss`, three-state theme toggle and Mermaid loader in
`docs/.lunet/js/nugetizer.js`).

- `docs/guide/` covers installation, `PackageFile` and inference, dependencies, project references,
  packaging projects/tools, readmes/tokens, agent skills, and `dotnet-nugetize`/inner devloop.
- `docs/sdk-pack/` compares NuGetizer with the built-in .NET SDK Pack, lists compatibility mappings
  from `NuGetizer.Compatibility.props`, and provides migration steps.
- `docs/reference/` documents MSBuild properties, items/metadata/`PackFolderKind`, targets, and `NG*` diagnostics.
- `docs/project/` documents repository layout, CI dogfooding feeds, and imports `changelog.md` (plus
  screenshots and logos from `img/`) via `docs/import.ps1` into `docs/.lunet/extends/repo`. Edit the
  repository source files, not the imported copies.
- A page is a Scriban template: two opening or two closing braces in a row must not appear in its
  text or its code.
