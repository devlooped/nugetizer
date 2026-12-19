---
title: "Items & metadata"
---

# Items & metadata

NuGetizer exposes dedicated item types (`PackageFile`, `PackageSkill`, `PackageMetadata`, `PackageReplacementToken`, `PackInference`, `PackFolderKind`) and interprets consistent metadata across standard SDK items.

## Item types

| Item | Purpose |
| --- | --- |
| `PackageFile` | Explicit package entry (file, dependency, framework reference, or metadata). Available as an IDE build action via `AvailableItemName` |
| `PackageSkill` | Explicit agent skill manifest (`SKILL.md`) or skill directory to validate and pack under `skills/<name>/` |
| `PackageMetadata` | Manifest item created by `GetPackageMetadata` (`PackFolder=Metadata`) holding all `.nuspec` metadata fields |
| `PackageReplacementToken` | Key-value pair (`Include="TokenName" Value="..."`) expanded case-insensitively as `$tokenname$` in metadata fields and `PackageLicenseFile` |
| `PackInference` | Declares an item type evaluated by inference (`Compile`, `Content`, `None`, etc.) with optional `PackExclude` Minimatch patterns |
| `PackFolderKind` | Maps logical `PackFolder` values (`Lib`, `Content`, `BuildTransitive`, etc.) to `PackageFolder` names and `FrameworkSpecific` defaults |
| `_PackageContent` | Internal/output item collection returned by `GetPackageContents` with fully resolved `PackagePath`, `PackageFolder`, `TargetFramework`, and `PackageId` metadata |

## Metadata on `PackageFile` and inferred items

These metadata keys control packing on `PackageFile` as well as inferred items (`Content`, `None`, `Compile`, `EmbeddedResource`, etc.):

| Metadata | Values / Type | Description |
| --- | --- | --- |
| `Pack` | `true` \| `false` | Force inclusion (`true`) or exclusion (`false`). `Pack="false"` overrides `PackagePath`, `PackFolder`, and project-level `Pack*` properties |
| `PackagePath` | Relative path or directory ending in `/` or `\` | Exact path inside the `.nupkg`. When ending in `/` or `\`, appends `%(Link)`, wildcard `%(RecursiveDir)%(Filename)%(Extension)`, or `%(RelativeDir)%(Filename)%(Extension)`. Implicitly marks item packable unless `Pack="false"` |
| `PackFolder` | `PackFolderKind` or custom folder name | Logical target folder (`lib`, `build`, `buildTransitive`, `analyzers/dotnet/cs`, `tools`, `content`, `none`, etc.). Implicitly marks item packable unless `Pack="false"` |
| `FrameworkSpecific` | `true` \| `false` | Overrides the `PackFolderKind` default for whether `TargetFramework` is inserted into `PackagePath` |
| `TargetPath` | Relative path | Subpath within `PackFolder` (overrides `%(Link)` and default flattening inside well-known folders) |
| `TargetFramework` | TFM (or `any` for `contentFiles`) | Overrides the item's inferred project target framework (`DefaultTargetFramework`) |
| `PackageReference` | Package ID | Resolves `Include` relative to the installed NuGet package directory (requires `GeneratePathProperty="true"`, which NuGetizer sets by default) |
| `Source` | `Explicit` \| `Implicit` | Automatically set (`Explicit` on `<PackageFile>` by default, `Implicit` on inferred items) |

### Additional metadata for `contentFiles` (`PackFolder="content"` / `"contentFiles"`)

| Metadata | Default | Description |
| --- | --- | --- |
| `CodeLanguage` | `any` (or `$(DefaultLanguageSourceExtension)` without leading `.` for `<Compile>`) | Subfolder under `contentFiles/<CodeLanguage>/<TargetFramework>/...`. Supports `%(Extension)` (for example `.cs` -> `cs`) |
| `BuildAction` | Item type name (`Content`, `Compile`, `EmbeddedResource`, `None`, etc.) | Sets `buildAction` attribute on `<files>` in `.nuspec` |
| `CopyToOutput` | *(unset)* | Sets `copyToOutput` (`true` / `false`) on `<files>` in `.nuspec` |
| `Flatten` | *(unset)* | Sets `flatten` (`true` / `false`) on `<files>` in `.nuspec` |

## Metadata on `<PackageReference>`

| Metadata | Default | Description |
| --- | --- | --- |
| `Pack` | *(empty; `false` if `PackDependencies=false` or `Microsoft.Build*` in `build`/`buildTransitive`)* | Set `false` to exclude completely, or `true` to force packing even when `PrivateAssets="all"` or `DevelopmentDependency=true` |
| `PrivateAssets` | *(empty)* | When `all`, omits dependency from `.nuspec` and bundles copy-local runtime assemblies (`lib/` preferred over `ref/`), satellites, and transitive non-development dependencies into `$(PackFolder)`. Partial values (e.g. `lib`) pack matching folders while keeping the dependency |
| `PackTransitive` | *(empty, treated as `true`)* | Set `false` on a `PrivateAssets="all"` reference to bundle direct assets only without its transitive closure |
| `PackInclude` | Falls back to `IncludeAssets` | Overrides the `.nuspec` `<dependency include="..." />` attribute independently of build/restore `IncludeAssets` |
| `PackExclude` | Falls back to `ExcludeAssets` | Overrides the `.nuspec` `<dependency exclude="..." />` attribute independently of build/restore `ExcludeAssets` |
| `GeneratePathProperty` | `true` (via `ItemDefinitionGroup`) | Enables `PackageReference="..."` file lookup from the restored package |
| `VersionOverride` | *(CPM)* | Honored ahead of `Directory.Packages.props` resolved versions when `ManagePackageVersionsCentrally=true` |

## Metadata on `<ProjectReference>`

| Metadata | Description |
| --- | --- |
| `Pack` | Set `false` to skip the reference during `GetPackageContents` (avoids `NG0011` for non-nugetized helper/test references) |
| `PackFolder` | Overrides the referenced project's `$(PackFolder)` when collecting its package contents (e.g., `analyzers/dotnet/cs`) |
| `FrameworkSpecific` | Overrides whether a packable project dependency or its contents are framework-specific |
| `PrivateAssets` | Set `all` to force a packable project reference (and its transitive references) to bundle assets into the caller's `$(PackFolder)` instead of becoming a `.nuspec` dependency |

## Built-in `PackFolderKind` entries

Defined in `NuGetizer.props`:

| Identity | `PackageFolder` | `FrameworkSpecific` |
| --- | --- | --- |
| `Ignore` | *(empty)* | `false` |
| `Content`, `ContentFiles` | `contentFiles` | `true` |
| `None` | *(empty)* | `false` |
| `Lib` | `lib` | `true` |
| `Build` | `build` | `false` |
| `BuildTransitive` | `buildTransitive` | `false` |
| `Tool`, `Tools` | `tools` | `true` |
| `Native` | `native` | `false` |
| `Runtime`, `Runtimes` | `runtimes` | `false` |
| `Ref` | `ref` | `true` |
| `Analyzer`, `Analyzers` | `analyzers` | `false` |
| `Source` | `source` | `false` |
| `Dependency` | *(pseudo)* | `true` |
| `Metadata` | *(pseudo)* | `false` |
| `FrameworkReference` | *(pseudo)* | `true` |

Custom `PackFolderKind` items can be added in your project or `Directory.Build.props` if you need custom folders with `FrameworkSpecific="true"`.
