---
title: "NuGetizer vs. .NET SDK Pack"
---

# NuGetizer vs. .NET SDK Pack

The .NET SDK includes built-in NuGet packing via `NuGet.Build.Tasks.Pack.targets`. For a single standalone class library, SDK Pack works well — and NuGetizer supports all the same package metadata properties (`PackageId`, `Version`, `Authors`, `PackageLicenseExpression`, `PackageReadmeFile`, `PackageIcon`, etc.).

Where SDK Pack becomes brittle is **composition and customization**: bundling a referenced project's DLLs instead of turning it into a NuGet dependency, shipping `PrivateAssets="all"` runtime dependencies, packing multi-project solutions (analyzers + MSBuild targets + libraries + CLI tools), or inspecting exactly what a package will contain before building it.

NuGetizer replaces `NuGet.Build.Tasks.Pack.targets` (`ImportNuGetBuildTasksPackTargetsFromSdk=false`) with a uniform MSBuild model where everything in a package is a `PackageFile` item collected across projects via `GetPackageContents`.

## Side-by-side comparison

| Capability | Built-in .NET SDK Pack | NuGetizer |
| --- | --- | --- |
| **Core packaging model** | Separate item groups and targets (`_BuildOutputInPackage`, `_PackageFiles`, `TfmSpecificPackageFile`, `TargetsForTfmSpecificBuildOutput`) | Uniform `PackageFile` items + `GetPackageContents` target across every project |
| **Turning off inference** | No global switch; must disable individual properties/items | `EnablePackInference=false` skips importing inference targets altogether |
| **Default `IsPackable`** | `true` for most libraries (only `false` for test projects) | `true` when `PackageId` is set (or `IsPackable=true`); `false` otherwise, while still contributing via `GetPackageContents` |
| **Non-packable `<ProjectReference>`** | Always turns `<ProjectReference>` into a `<dependency>` unless `PrivateAssets="all"` (which excludes it instead of bundling its DLLs) | Automatically bundles outputs, symbols, XML docs, satellites, content, and transitive NuGet dependencies into the referencing package |
| **Packable `<ProjectReference>`** | Becomes a `<dependency>` | Becomes a `<dependency>` — or set `PrivateAssets="all"` on `<ProjectReference>` to bundle it and its references privately |
| **Multi-project / `NoTargets` authoring** | No built-in support; requires custom `TargetsForTfmSpecificBuildOutput` scripts per TFM | Native `IsPackagingProject` support (`.msbuildproj`, `.nuproj`, `Microsoft.Build.NoTargets`) aggregating multi-targeted libs, analyzers, tasks, and tools |
| **`PrivateAssets="all"` `<PackageReference>`** | Suppresses `.nuspec` dependency only; does **not** pack its DLLs | Automatically bundles runtime `lib/` assemblies (preferring `lib/` over `ref/`), satellite DLLs, and transitive dependencies (skipping `DevelopmentDependency` packages) |
| **NuGet `include`/`exclude` metadata** | Mirrors `IncludeAssets` / `ExcludeAssets` | Defaults from `IncludeAssets` / `ExcludeAssets`, and lets `PackInclude` / `PackExclude` override `.nuspec` independently |
| **Build task packages (`build/`)** | Must manually set `BuildOutputTargetFolder`, disable dependencies or suppress `Microsoft.Build.*` | `<PackFolder>build</PackFolder>` (or `buildTransitive`) enables `PackNone=true` and auto-excludes `Microsoft.Build*` dependencies |
| **`CopyToOutputDirectory` files** | Packed under `content/` / `contentFiles/` unless manually re-pathed | Inherits project's `$(PackFolder)` and packs from `$(OutputPath)` so build-time transforms apply |
| **Reference assemblies (`ProduceReferenceAssembly`)** | Requires manual `TfmSpecificPackageFile` / `BuildOutputInPackage` rules to pack `ref/<tfm>/` | Automatically packs `$(TargetRefPath)` into `ref/<tfm>/` when `ProduceReferenceAssembly=true` |
| **Debug symbols** | `.symbols.nupkg` or `.snupkg` via `IncludeSymbols=true` | Includes portable PDBs directly inside `$(PackFolder)/<tfm>/` by default (`PackSymbols=true`) |
| **Agent skills (`skills/`)** | Requires manual `<None Pack="true" PackagePath="skills/..." />` entries and offers no manifest checks | Auto-discovers `skills/*/SKILL.md` (`PackSkills=true`), supports `<PackageSkill>`, validates YAML front matter (`NG0015`–`NG0018`), skips dotfiles/symlinks, and prevents duplicates |
| **Package Readme** | Packs `PackageReadmeFile` only when explicitly marked `Pack="true" PackagePath="/"` | Auto-discovers `readme.md` or `$(PackageReadmeFile)`; bundled `Readme` package resolves `<!-- include -->` sections, tokens, and relative GitHub URLs |
| **Package Icon** | Requires explicit `<None Pack="true" PackagePath="/" />` | Auto-discovers `$(PackageIcon)` from `None`, `Content`, `Link`, or disk without leaking into `contentFiles/` |
| **Replacement tokens & XML trimming** | Only with a handwritten `.nuspec`; no multiline XML indentation cleanup | Built-in `$id$`, `$version$`, etc. + custom `<PackageReplacementToken>` in metadata and license files, plus `TrimIndent()` on multiline XML metadata |
| **Executable projects (`Exe`)** | Packs build output only (missing dependencies) unless `PackAsTool=true` | `PackAsPublish` auto-packs publish output for `Exe` helpers without `PackAsTool`, and integrates with `PackTool` when `PackAsTool=true` |
| **Central Package Management** | Supported | Supported, including `VersionOverride` and floating wildcards |
| **Package Validation** | Opt-in (`EnablePackageValidation=true`) | Enabled automatically on `Release` multi-targeted builds |
| **Duplicate file detection** | Warns or overwrites depending on order | Deduplicates identical timestamps/MD5 hashes automatically; errors with `NG0012` when distinct files collide on the same `PackagePath` |
| **Fast CLI preview** | Must run `dotnet pack` and inspect `.nupkg` zip | `dotnet-nugetize` (`nugetize`) renders metadata, `.nuspec` link, dependencies, and contents in seconds via design-time build |
| **Local devloop cache cleanup** | Must manually delete `~/.nuget/packages/<id>` and HTTP cache | Automatically clears stale output `.nupkg`, global package folder, and v3 HTTP cache outside CI (`NuGetizer.Cleanup.targets`) |
| **Parallel build safety** | Custom P2P pack scripts often pass extra global properties causing double builds | Reuses normal build configurations and strips pack-only properties from transitive project builds |

## Where NuGetizer enhances SDK Pack

### 1. Project references that Just Work

With SDK Pack, splitting a library into `MyLib.csproj` and `MyLib.Core.csproj` forces you into one of two painful choices:

- Publish `MyLib.Core` as a separate NuGet package (because SDK Pack emits `<dependency id="MyLib.Core" />` by default), or
- Mark the `<ProjectReference PrivateAssets="all" />` and write custom MSBuild targets (`TargetsForTfmSpecificBuildOutput`) to copy `MyLib.Core.dll`, `.pdb`, `.xml`, and satellite DLLs into `BuildOutputInPackage`, while also manually forwarding `MyLib.Core`'s NuGet dependencies!

With NuGetizer, leaving `<PackageId>` unset on `MyLib.Core.csproj` is enough. `MyLib.Core` defaults to `IsPackable=false`, and `GetPackageContents` hands its outputs, XML docs, symbols, satellite resources, and NuGet dependencies straight to `MyLib.csproj` — even across multi-targeted TFMs.

### 2. Bundling `PrivateAssets="all"` dependencies cleanly

In SDK Pack, setting `PrivateAssets="all"` on `<PackageReference Include="Scriban" ... />` suppresses the dependency from `.nuspec` without packing `Scriban.dll`. Package authors often resort to `CopyLocalLockFileAssemblies=true` plus custom `TargetsForTfmSpecificBuildOutput` loops, which frequently pick `ref/` assemblies instead of `lib/` or miss transitive dependencies.

NuGetizer resolves copy-local runtime assets, swaps `ref/` stubs for their `lib/` runtime equivalents, walks the transitive non-development dependency graph via `InferImplicitPackageReference`, packs satellite `.resources.dll` files, and places everything in `$(PackFolder)`.

### 3. First-class multi-project authoring (`.msbuildproj`)

Packing an analyzer (`analyzers/dotnet/roslyn4.0`), MSBuild tasks (`buildTransitive/`), a multi-targeted library (`lib/<tfm>/`), and a CLI tool (`tools/`) into a single NuGet package is tedious with SDK Pack. NuGetizer's `IsPackagingProject` targets (`NuGetizer.Authoring.*`) let a clean `Microsoft.Build.NoTargets` project aggregate any combination of component projects with almost zero MSBuild boilerplate.

### 4. Richer authoring ergonomics

Modern NuGet package authoring involves much more than DLLs:

- **Agent skills**: drop `skills/<name>/SKILL.md` into your project and NuGetizer discovers, validates YAML front matter, filters dotfiles/symlinks, and prevents `PackNone` duplicates automatically.
- **Composable readmes**: `readme.md` is packed automatically and processed through the bundled `Readme` package for `<!-- include ...#section -->` fragments, `$token$` placeholders, and commit-pinned GitHub URLs.
- **Instant inspection**: `nugetize` lets you iterate on `PackagePath`, `PackFolder`, and dependencies in seconds without waiting for compiler invocations or inspecting `.nupkg` zip archives.
- **Tight local devloop**: local builds clean stale `.nupkg` files and NuGet caches automatically so sample/consumer projects immediately restore your fresh package.

See [Compatibility &amp; differences](compatibility.md) for the exact property mappings from SDK Pack and [Migrating from SDK Pack](migration.md) for step-by-step migration recipes.
