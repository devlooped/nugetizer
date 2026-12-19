---
title: "Compatibility & differences"
---

# Compatibility & differences

NuGetizer is designed as a drop-in replacement for .NET SDK Pack (`NuGet.Build.Tasks.Pack.targets`). `NuGetizer.Compatibility.props` automatically translates common SDK Pack properties and legacy NuGetizer properties so existing projects work with minimal changes.

## Standard NuGet metadata properties

NuGetizer reads all standard NuGet MSBuild metadata properties supported by SDK Pack:

- Identity & version: `PackageId`, `Version`, `PackageVersion`, `PackageType` (plus `DotnetTool` automatically when `PackAsTool=true`), `DevelopmentDependency`, `MinClientVersion`
- Authors & legal: `Authors`, `Owners`, `Copyright`, `PackageLicenseExpression`, `PackageLicenseFile`, `PackageLicenseUrl`, `PackageRequireLicenseAcceptance`
- Presentation: `Title`, `Description` (and `PackageDescription`), `Summary`, `PackageReleaseNotes`, `PackageTags`, `PackageProjectUrl`, `PackageIcon`, `PackageIconUrl`, `PackageReadmeFile`, `NeutralLanguage`
- Source control: `RepositoryType`, `RepositoryUrl`, `RepositoryBranch`, `RepositoryCommit`, `PublishRepositoryUrl`, `UseShortSourceRevisionId`

## SDK Pack property compatibility map

`NuGetizer.Compatibility.props` automatically translates the following SDK Pack properties into NuGetizer equivalents:

| SDK Pack property | NuGetizer equivalent | Notes |
| --- | --- | --- |
| `GeneratePackageOnBuild` | `PackOnBuild` | Bidirectional: setting `GeneratePackageOnBuild=true` sets `PackOnBuild=true`, and setting `PackOnBuild=true` sets `GeneratePackageOnBuild=true` if unset |
| `IncludeBuildOutput` | `PackBuildOutput` | Controls whether compiled build outputs are packed |
| `BuildOutputTargetFolder` | `PackFolder` | Sets the destination folder for build outputs (`lib`, `build`, `tools`, etc.) |
| `IsTool` / `PackAsTool` | `PackFolder="tools"` | Sets `PackFolder=tools`; when `PackAsTool=true` (or `ToolCommandName` is set), delegates to SDK `PackTool` |
| `IncludeSymbols` | `PackSymbols` | Controls whether PDB symbol files are packed |
| `IncludeContentInPack` | `PackContent` | Controls whether `<Content>` items are packed by default |
| `IncludeSource` | `PackCompile` | Controls whether `<Compile>` source files are packed |
| `SuppressDependenciesWhenPacking` | `PackDependencies="false"` | Setting `SuppressDependenciesWhenPacking=true` suppresses package & framework dependencies |
| `PackageDescription` | `Description` | Falls back to `PackageDescription` when `Description` is empty |

### Legacy NuGetizer compatibility properties

For projects upgrading from early NuGetizer releases, `NuGetizer.Compatibility.props` also maps:

- `PackFolder="tool"` -> `tools`
- `BuildOutputKind` / `PrimaryOutputKind` -> `PackFolder`
- `IncludeContentInPackage` -> `PackContent`
- `IncludeNoneInPackage` -> `PackNone`
- `IncludeOutputsInPackage` -> `PackBuildOutput`
- `IncludeSymbolsInPackage` -> `PackSymbols`
- `IncludeFrameworkReferencesInPackage` -> `PackFrameworkReferences`
- `PackProjectReference` -> `PackProjectReferences="true"`
- `IsDevelopmentDependency` -> `DevelopmentDependency`
- `BuildOutputFrameworkSpecific` -> `PackFrameworkSpecific`

## Compatible items & targets

- **Item metadata**: `<Content>`, `<None>`, `<Compile>`, `<EmbeddedResource>`, `<PackageReference>`, `<ProjectReference>`, and `<Reference>` all honor `Pack="true|false"` and `PackagePath="..."` just as in SDK Pack — with NuGetizer adding `PackFolder`, `FrameworkSpecific`, `TargetPath`, and `PackageReference="..."`.
- **.NET CLI Tools (`PackAsTool=true` / `ToolCommandName`)**: `InferToolContents` invokes the SDK's `PackTool` target and consumes `@(TfmSpecificPackageFile)`, packing `DotnetToolSettings.xml`, `.deps.json`, `.runtimeconfig.json`, and localized assemblies under `tools/<tfm>/any/` with `PackageType=DotnetTool`.
- **Package Validation (`EnablePackageValidation`)**: `NuGetizer.PackageValidation.targets` implements `_GetTargetFrameworksOutput` and feeds `@(NuGetPackInput)` so the SDK's `Microsoft.DotNet.ApiCompat.ValidatePackage` targets run seamlessly (and NuGetizer enables this automatically on `Release` multi-targeted builds).
- **`NoBuild=true` (`dotnet pack --no-build`)**: honored cleanly across projects and transitive project references.

## Intentional differences from SDK Pack

Keep these deliberate design differences in mind when migrating or troubleshooting:

| Area | SDK Pack behavior | NuGetizer behavior |
| --- | --- | --- |
| **Default `IsPackable`** | `true` for all non-test projects | `false` unless `PackageId` is non-empty or `IsPackable=true` is explicit |
| **Project references** | Always a NuGet dependency unless `PrivateAssets="all"` (which excludes it completely) | Non-packable references bundle into your package; packable references become dependencies unless `PrivateAssets="all"` bundles them |
| **Non-nugetized project references** | Works without extra packages | Requires `NuGetizer` on referenced projects (`NG0011`) unless excluded with `Pack="false"` |
| **Custom TFM extensibility hook** | `TargetsForTfmSpecificBuildOutput` / `TargetsForTfmSpecificContentInPackage` populating `BuildOutputInPackage` / `TfmSpecificPackageFile` | `BeforeTargets="GetPackageContents"` populating `<PackageFile>` items (run per inner build when cross-targeting) |
| **Symbols packaging** | Separate `.symbols.nupkg` or `.snupkg` via `SymbolPackageFormat` | Portable PDBs packed directly into `$(PackFolder)/<tfm>/` by default (`PackSymbols=true`); no `.snupkg` emitted |
| **`.nuspec` files** | `NuspecFile` can be an input handwritten manifest | NuGetizer generates the manifest purely from MSBuild items (`NuspecFile` is the output path when `EmitNuspec=true`) |
| **Custom output filename** | `OutputFileNamesWithoutVersion` | Controlled via `PackageOutputPath` or `PackageTargetPath` |
| **Auto-packed Readme & Icon** | Requires `Pack="true" PackagePath="/"` on `None` | Automatically discovered and packed without `None` boilerplate when `PackReadme=true` / `PackageIcon` is set |
| **`PackageReference` `PrivateAssets="all"`** | Suppresses `.nuspec` dependency only | Suppresses `.nuspec` dependency **and** bundles runtime `lib/` + transitive dependencies when `PackBuildOutput=true` |
