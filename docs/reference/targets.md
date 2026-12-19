---
title: "Targets & extensibility"
---

# Targets & extensibility

NuGetizer cleanly separates **package content discovery** (`GetPackageContents`) from **package archive emission** (`Pack`), giving you predictable extension points in MSBuild without fighting target ordering.

## Target pipeline

```mermaid
flowchart TD
  S["SetIsPacking"] --> R["_InitializeRepositoryProperties"]
  R --> V["GetPackageVersion"]
  V --> M["GetPackageMetadata"]
  M --> TP["GetPackageTargetPath"]
  TP --> GC["GetPackageContents"]
  INF["InferPackageContents<br>(_InferPackageIcon, _CollectInferenceCandidates, _InferPackageSkills,<br>_UpdatePackageReferenceVersions, InferPrimaryOutputDependencies)"] --> GC
  PRE["BeforeTargets='GetPackageContents'<br>(user extensions)"] --> GC
  REF["_GetReferencedPackageContents<br>(_SplitProjectReferencesByIsNuGetized)"] --> GC
  AM["_AddPackageManifest"] --> GC
  GC --> CLEAN["CleanPackageOutput<br>(if cleanup active)"]
  CLEAN --> PK["Pack (CreatePackage task)"]
  PK --> POST["CleanCachedPackageId / CleanHttpNuGetCache<br>(outside CI)"]
```

## Public targets

| Target | Returns | Description |
| --- | --- | --- |
| `Pack` | `@(_PackageTargetPath)` | Builds (unless `BuildOnPack=false`, `NoBuild=true`, `PackOnBuild=true`, or packaging project) and executes `CreatePackage` when `IsPackable=true` |
| `GetPackageContents` | `@(_PackageContent)` | Returns every file, dependency, framework reference, and metadata item contributed by this project and its nugetized references |
| `GetPackageMetadata` | `@(PackageMetadata)` | Resolves repository properties, version, and package manifest metadata items |
| `GetPackageTargetPath` | `@(PackageTargetPath)` | Resolves full `$(PackageTargetPath)` (`$(PackageOutputPath)\$(PackageId).$(PackageVersion).nupkg`) |
| `GetPackageVersion` | `$(PackageVersion)` | Defaults `PackageVersion` to `$(Version)` if empty; override or extend `$(GetPackageVersionDependsOn)` to customize versioning |
| `PackageOutputGroup` | `@(PackageTargetPath)` | Participates in `AllProjectOutputGroups`, delegating to `GetPackageTargetPath` |
| `InferPackageContents` | `@(PackageFile)` | Evaluates project inference rules (when `EnablePackInference != false`) |
| `SetIsPacking` | *(sets `$(IsPacking)`)* | Detects `dotnet pack` (`_IsPacking`), `PackOnBuild=true`, and Visual Studio Pack menu invocation before compiler editorconfig generation |
| `CleanPackageOutput` | — | Deletes prior `$(PackageId).x.y.z*.nupkg` files in `$(PackageOutputPath)` before `Pack` (and before `Clean`) |
| `CleanCachedPackageId` | — | Deletes `$(NuGetCache)\$(PackageId.ToLowerInvariant())` after `Pack` outside CI |
| `CleanHttpNuGetCache` | — | Deletes `$(HttpNuGetCache)` after `Pack` outside CI when `CleanHttpNuGetCacheOnPack=true` |

## Extensibility recipes

### Dynamically adding files before `GetPackageContents`

Hook `BeforeTargets="GetPackageContents"` to compute and inject `<PackageFile>` items dynamically (for example generated docs or build artifacts):

```xml
<Target Name="AddDocs" BeforeTargets="GetPackageContents">
  <ItemGroup>
    <PackageFile Include="$(MSBuildProjectDirectory)\..\docs\**\*.md"
                 PackagePath="docs/" />
  </ItemGroup>
</Target>
```

Because `GetPackageContents` runs after your target, `AssignPackagePath` normalizes `PackagePath` automatically and passes the items to both `dotnet pack` and `nugetize`.

### Customizing package metadata dynamically

Run a target before `GetPackageMetadata` to set properties, or update `@(PackageMetadata)` directly:

```xml
<Target Name="SetDynamicNotes" BeforeTargets="GetPackageMetadata">
  <PropertyGroup>
    <PackageReleaseNotes>Built from $(RepositoryCommit)</PackageReleaseNotes>
  </PropertyGroup>
</Target>
```

### Adding custom `PackInference` item types

```xml
<ItemDefinitionGroup>
  <SqlScript>
    <PackFolder>content</PackFolder>
    <Pack>true</Pack>
    <BuildAction>SqlScript</BuildAction>
    <CopyToOutput>true</CopyToOutput>
    <Flatten>true</Flatten>
    <FrameworkSpecific>false</FrameworkSpecific>
  </SqlScript>
</ItemDefinitionGroup>

<ItemGroup>
  <PackInference Include="SqlScript" PackExclude="**/local/*.sql" />
</ItemGroup>
```

### Adding custom `PackFolderKind` definitions

```xml
<ItemGroup>
  <PackFolderKind Include="Workbooks">
    <PackageFolder>workbooks</PackageFolder>
    <FrameworkSpecific>true</FrameworkSpecific>
  </PackFolderKind>
</ItemGroup>
```

### Inspecting raw items from the command line

Even without `dotnet-nugetize`, you can inspect the exact resolved `@(_PackageContent)` items for a single target framework directly via MSBuild:

```shell-session
dotnet msbuild -restore -target:GetPackageContents -getItem:_PackageContent
```
