---
title: "MSBuild properties"
---

# MSBuild properties

All NuGetizer configuration properties can be set in `.csproj`, `.msbuildproj`, `Directory.Build.props`, or passed on the command line with `-p:Property=Value`.

## Core packing control

| Property | Default | Description |
| --- | --- | --- |
| `PackageId` | `$(AssemblyName)` (else `$(MSBuildProjectName)`) when `IsPackable=true` | Package identifier. When set and `IsPackable` is unset, automatically makes the project packable (`IsPackable=true`) |
| `IsPackable` | `true` if `PackageId` is non-empty; otherwise `false` | Controls whether `Pack` creates a package for this project. Non-packable projects still expose `GetPackageContents` |
| `PackageVersion` | `$(Version)` | NuGet version of the generated package (set by `GetPackageVersion`) |
| `EnablePackInference` | `true` | Set to `false` to skip importing `NuGetizer.Inference.props` and `NuGetizer.Inference.targets` so only explicit `PackageFile` items (plus P2P contents and metadata) are packed |
| `EmitPackage` | `true` | Whether `Pack` writes the `.nupkg` archive |
| `EmitNuspec` | `false` | Whether `Pack` writes the generated `.nuspec` file |
| `NuspecFile` | `$(BaseOutputPath)\$(PackageId).nuspec` (or `$(AssemblyName).nuspec`) | Output path when `EmitNuspec=true` |
| `PackageOutputPath` | `$(BaseOutputPath)` | Directory where `.nupkg` packages are written |
| `PackageTargetPath` | `$(PackageOutputPath)\$(PackageId).$(PackageVersion).nupkg` | Exact output `.nupkg` path (resolved to full path in `GetPackageTargetPath`) |
| `IsPackagingProject` | `true` for `.nuproj`, `.msbuildproj`, `.proj`; otherwise unset | Enables packaging project authoring mode (`NuGetizer.Authoring.*`) |
| `BuildingPackage` | `true` when `IsPackagingProject=true` | Tells `AssignPackagePath` to assign final `PackagePath` values for referenced non-packable project contents |
| `IsNuGetized` | `true` | Set by `NuGetizer.props` and emitted on `TargetPathWithTargetPlatformMoniker` so referencing projects verify NuGetizer is installed |

## Build & pack workflow

| Property | Default | Description |
| --- | --- | --- |
| `PackOnBuild` | `false` (or `true` when `GeneratePackageOnBuild=true`) | Automatically runs `Pack` after `Build` (on the outer build when multi-targeting) |
| `BuildOnPack` | `true` | Runs `Build` before `Pack` unless `false`, `NoBuild=true`, `PackOnBuild=true`, or `IsPackagingProject=true` |
| `NoBuild` | *(MSBuild / CLI `--no-build`)* | Skips building both the project and project references during `Pack` |
| `EnablePackCleanup` | `true` | Outside CI (`CI != true`), enables `NuGetizer.Cleanup.targets` to remove older versions from `PackageOutputPath` and local NuGet caches |
| `CleanHttpNuGetCacheOnPack` | `true` | Clears `$(LocalAppData)\NuGet\v3-cache` after `Pack` when cleanup is active |
| `NuGetCache` | `$(UserProfile)\.nuget\packages` | Local NuGet global packages folder cleaned for `$(PackageId)` after `Pack` |
| `EnablePackageValidation` | `true` in `Release` when `$(TargetFrameworks) != ''`; otherwise unset | Enables .NET SDK API compatibility validation across target frameworks |
| `BuildProjectReferences` | `false` inside VS or design-time builds for packaging projects; else `true` | Controls whether packaging projects build referenced projects |

## Content & dependency inference

All properties below apply when `EnablePackInference` is not `false`:

| Property | Default | Description |
| --- | --- | --- |
| `PackFolder` | `lib` (or `Ignore` for packaging projects; `tools` if `IsTool=true` / `PackAsTool=true`) | Default package folder for project build outputs, symbols, docs, satellite DLLs, and `CopyToOutputDirectory` items |
| `PackFrameworkSpecific` | Derived from `@(PackFolderKind)` matching `$(PackFolder)` (`true` for `lib`, `content`, `ref`, `tools`; `false` otherwise) | Overrides whether project build outputs (and framework-specific packaging project outputs) include the target framework subfolder |
| `PackBuildOutput` | `true` (unless `IsPackagingProject=true` or `PackAsTool=true`) | Include primary assembly, key output, XML documentation, and `PrivateAssets="all"` dependency outputs |
| `PackSymbols` | `true` when `PackBuildOutput=true` | Include `.pdb` files from `DebugSymbolsProjectOutputGroupOutput` |
| `PackSatelliteDlls` | `true` when `PackBuildOutput=true` | Include localized `.resources.dll` assemblies from the project and `PrivateAssets="all"` dependencies |
| `PackRefAssembly` | `true` when `PackBuildOutput=true` and `ProduceReferenceAssembly=true` | Include `$(TargetRefPath)` in `ref/<tfm>/` |
| `PackReadme` | `true` | Automatically discover and pack `readme.md` (or `$(PackageReadmeFile)`) at package root |
| `PackSkills` | `true` | Auto-discover `$(PackageSkillsDirectory)/*/SKILL.md` directories |
| `PackageSkillsDirectory` | `skills` | Root directory scanned for skill subdirectories containing `SKILL.md` |
| `PackDependencies` | *(empty, treated as `true`)* | Set `false` to omit all `<PackageReference>` and `<Reference>` framework dependencies |
| `PackFrameworkReferences` | `true` when `PackFolder=lib` and `PackDependencies != false`; `false` if `PackDependencies=false` | Include `<Reference>` items resolved from `{TargetFrameworkDirectory}` |
| `PackProjectReferences` | `true` | Invoke `GetPackageContents` on `<ProjectReference>` items |
| `PackAsTool` | `true` when `ToolCommandName` is non-empty (or `IsTool=true`) | Pack as a .NET CLI tool (`DotnetTool`) via SDK `PackTool` |
| `PackAsPublish` | `true` for `CrossPlatformExecutable` when `IsPublishable=true` and `PackAsTool != true` | Pack `PublishItemsOutputGroupOutputs` into `$(PackFolder)` (framework-independent) instead of `BuildOutput` |

### Item-type switches (`Pack[ItemType]`)

| Property | Default | Item group controlled |
| --- | --- | --- |
| `PackContent` | `true` | `<Content>` |
| `PackNone` | `true` when `PackFolder` is `build`/`buildTransitive` or `IsPackagingProject=true`; otherwise empty (`false`) | `<None>` |
| `PackCompile` | *(empty, `false`)* | `<Compile>` (automatically excludes intermediate files under `$(IntermediateOutputPath)`) |
| `PackEmbeddedResource` | *(empty, `false`)* | `<EmbeddedResource>` |
| `PackApplicationDefinition` | *(empty, `false`)* | `<ApplicationDefinition>` |
| `PackPage` | *(empty, `false`)* | `<Page>` |
| `PackResource` | *(empty, `false`)* | `<Resource>` |
| `PackSplashScreen` | *(empty, `false`)* | `<SplashScreen>` |
| `PackDesignData` | *(empty, `false`)* | `<DesignData>` |
| `PackDesignDataWithDesignTimeCreatableTypes` | *(empty, `false`)* | `<DesignDataWithDesignTimeCreatableTypes>` |
| `PackCodeAnalysisDictionary` | *(empty, `false`)* | `<CodeAnalysisDictionary>` |
| `PackAndroidAsset` | *(empty, `false`)* | `<AndroidAsset>` |
| `PackAndroidResource` | *(empty, `false`)* | `<AndroidResource>` |
| `PackBundleResource` | *(empty, `false`)* | `<BundleResource>` |

## Metadata & SourceLink

| Property | Default | Description |
| --- | --- | --- |
| `Authors`, `Owners`, `Title`, `Description`, `Summary`, `Copyright`, `PackageReleaseNotes`, `PackageTags` | Standard NuGet/SDK defaults (`Description` falls back to `PackageDescription`, then `Package Description`) | Manifest text metadata (`Title`, `Description`, `Summary`, `Copyright`, `PackageReleaseNotes` support replacement tokens; `Title`, `Description`, `Summary`, `PackageReleaseNotes` apply `TrimIndent()`) |
| `DevelopmentDependency` | *(empty)* | Set `true` for build/analyzer/tool packages that should not flow transitively to downstream consumers |
| `PackageLicenseExpression`, `PackageLicenseFile`, `PackageLicenseUrl`, `PackageRequireLicenseAcceptance` | *(empty)* | Package licensing metadata (`PackageLicenseFile` supports `$token$` replacement) |
| `PackageIcon`, `PackageIconUrl`, `PackageReadmeFile`, `PackageProjectUrl`, `PackageType`, `NeutralLanguage`, `MinClientVersion` | *(empty)* | Icon, readme, homepage, semicolon-delimited package types (`Name[, Version]`), culture, and minimum NuGet client version |
| `PublishRepositoryUrl` | *(empty)* | When `true`, exposes `$(PrivateRepositoryUrl)` as `RepositoryUrl` and defaults `PackageProjectUrl` if unset |
| `RepositoryType`, `RepositoryUrl`, `RepositoryBranch`, `RepositoryCommit` | Auto-populated from SourceLink and CI environment variables | Repository provenance in `.nuspec` |
| `UseShortSourceRevisionId` | `true` | Truncates `SourceRevisionId` to 9 characters (`RepositorySha`) for `RepositoryCommit` and `AssemblyInformationalVersion` |

## SDK Pack & legacy compatibility

See [Compatibility &amp; differences](../sdk-pack/compatibility.md) for the complete mapping of `GeneratePackageOnBuild`, `IncludeBuildOutput`, `BuildOutputTargetFolder`, `IsTool`, `IncludeSymbols`, `IncludeContentInPack`, `IncludeSource`, `SuppressDependenciesWhenPacking`, `PackageDescription`, and legacy NuGetizer properties.
