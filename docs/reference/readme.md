---
title: "Reference overview"
---

# MSBuild reference

NuGetizer executes entirely inside MSBuild using modular `.props` and `.targets` files shipped in `build/` and `buildMultiTargeting/` of the `NuGetizer` package.

## How NuGetizer integrates into a project

| File | Imported when | Responsibility |
| --- | --- | --- |
| `NuGetizer.props` | Always (single and multi-target) | Declares `AvailableItemName` (`PackageFile`, `PackageSkill`), `PackFolderKind` defaults, `PackageFile` / `PackageReference` defaults, disables SDK Pack (`ImportNuGetBuildTasksPackTargetsFromSdk=false`), and points `NuGetBuildTasksPackTargets` at `NuGetizer.PackageMetadata.targets` |
| `NuGetizer.Inference.props` | `EnablePackInference != false` | Declares default `<PackInference>` candidate item groups (`Compile`, `Content`, `EmbeddedResource`, `None`, XAML/Android/Apple item types) |
| `NuGetizer.Authoring.props` | `IsPackagingProject == true` | Configures `.msbuildproj`/`.nuproj`/`.proj` packaging projects (`PackBuildOutput=false`, `PackFolder=Ignore`, `TargetExt=.nupkg`, `BuildProjectReferences`) and imports `NuGetizer.Authoring.NoTargets.props` |
| `NuGetizer.targets` | Inner / single-TFM builds | Defines `GetPackageContents`, `_AddPackageManifest`, `_GetReferencedPackageContents`, `_SplitProjectReferencesByIsNuGetized`, `_SetPackFrameworkSpecific`, `_SetPackTargetFramework` |
| `NuGetizer.Shared.targets` | Single and cross-targeting builds | Core `Pack`, `GetPackageVersion`, `GetPackageMetadata`, `GetPackageTargetPath`, `PackageOutputGroup`, `SetIsPacking`, `_InitializeRepositoryProperties`, and parallel-build `_GlobalPropertiesToRemoveFromProjectReferences` |
| `NuGetizer.Compatibility.props` | Imported from `NuGetizer.Shared.targets` | Translates SDK Pack and legacy NuGetizer properties into current NuGetizer properties |
| `NuGetizer.Inference.targets` | `EnablePackInference != false` and not cross-targeting outer build | Evaluates content inference, readme/icon/skill discovery, `PackAsTool`/`PackAsPublish`, `CopyToOutputDirectory`, `PackageReference`/`PrivateAssets`, `ProduceReferenceAssembly`, and CPM version resolution |
| `NuGetizer.MultiTargeting.props` / `.targets` | Cross-targeting outer build (`buildMultiTargeting/`) | Fans out `GetTargetPathWithTargetPlatformMoniker` and `GetPackageContents` across `@(_InnerBuildProjects)`, deduplicating per-TFM `Metadata` items |
| `NuGetizer.PackageMetadata.targets` | Imported last via `NuGetBuildTasksPackTargets` (or directly for non-SDK projects) | Sets default `PackageId`/`Description`, detects CI `RepositoryBranch`, and populates `<PackageMetadata>` defaults including `PackageTypes=DotnetTool` when `PackAsTool=true` |
| `NuGetizer.PackageValidation.targets` | `EnablePackageValidation == true` | Provides `_GetTargetFrameworksOutput` and `NuGetPackInput` integration with SDK package validation |
| `NuGetizer.Cleanup.targets` | `CI != true` and `EnablePackCleanup != false` and packable | Cleans stale `.nupkg` outputs, local `%userprofile%\.nuget\packages\<id>`, and NuGet v3 HTTP cache on `Pack` |
| `dotnet-nugetize.props` / `.targets` | `$(dotnet-nugetize) != ''` | Skips `CopyFilesToOutputDirectory` and serializes `@(PackageMetadata)` and `@(PackageContent)` for `nugetize` |

## Sections in this reference

| Page | Covers |
| --- | --- |
| [MSBuild properties](properties.md) | Every property controlling packability, inference, metadata, SourceLink, validation, cleanup, and compatibility |
| [Items &amp; metadata](items.md) | `PackageFile`, `PackageSkill`, `PackageMetadata`, `PackageReplacementToken`, `PackInference`, `PackFolderKind`, and item metadata |
| [Targets &amp; extensibility](targets.md) | Target execution graph, P2P contract, and customization recipes |
| [Diagnostics](diagnostics.md) | All `NG0010`–`NG0018`, `NG1001`–`NG1004` pack errors and `NG0101`–`NG0111` metadata analyzer diagnostics |
