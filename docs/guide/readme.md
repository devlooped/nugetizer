---
title: "Getting started"
---

# Getting started

NuGetizer replaces the .NET SDK's built-in `Pack` targets with an MSBuild-native pipeline built around two concepts: a single uniform item type (`PackageFile`) and a project-to-project discovery target (`GetPackageContents`).

## Installation

Install the [NuGetizer](https://www.nuget.org/packages/NuGetizer) package on **every** project that is directly or indirectly packed — both the projects you pack and any referenced class libraries, analyzers, or task projects whose outputs or dependencies flow into a package.

```shell-session
dotnet add package NuGetizer
```

Or add it directly in MSBuild (or `Directory.Build.props`):

```xml
<ItemGroup>
  <PackageReference Include="NuGetizer" Version="*" />
</ItemGroup>
```

> [!TIP]
> You do **not** need `PrivateAssets="all"` on the `NuGetizer` reference. NuGetizer marks itself `PrivateAssets="all"`, `Pack="false"`, and `PackTransitively="false"` so it never appears as a runtime dependency or leaks transitively across project references.

Also install the companion `dotnet-nugetize` global tool to preview package contents in seconds without creating a `.nupkg`:

```shell-session
dotnet tool install -g dotnet-nugetize
```

## Your first package

Create a standard SDK project with a `PackageId` and optional metadata properties:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>

    <PackageId>Quickstart</PackageId>
    <Authors>NuGetizer</Authors>
    <Description>NuGetized quickstart</Description>
    <PublishRepositoryUrl>true</PublishRepositoryUrl>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <PackageReference Include="Microsoft.SourceLink.GitHub" Version="8.0.0" PrivateAssets="all" />
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>

  <ItemGroup>
    <None Include="none.txt" Pack="true" />
    <Content Include="content.txt" Pack="true" />
    <Compile Update="@(Compile)" Pack="true" />
  </ItemGroup>

</Project>
```

Running `nugetize` in the project directory renders the exact metadata, dependency groups, and file layout that `dotnet pack` will emit:

![nugetize output for quickstart project](../img/quickstart.png)

Notice what happened automatically without extra `.nuspec` rules:

- `Quickstart.dll`, portable `.pdb` symbols, and XML documentation landed under `lib/netstandard2.0/`.
- `Newtonsoft.Json` became a `netstandard2.0` NuGet dependency; `NuGetizer` and `Microsoft.SourceLink.GitHub` did not.
- `PublishRepositoryUrl=true` populated `RepositoryUrl`, `RepositoryType`, `RepositoryBranch`, short 9-character `RepositoryCommit`, and defaulted `PackageProjectUrl`.
- `readme.md` alongside the project was automatically detected and packed at the package root with `Readme` manifest metadata set.

## How NuGetizer works

Every asset inside a package — compiled binaries, symbols, satellite resources, content files, dependencies (`PackFolder=Dependency`), framework references (`PackFolder=FrameworkReference`), and even the package manifest itself (`PackFolder=Metadata`) — flows through the pipeline as `PackageFile` items:

```mermaid
flowchart LR
  P["Project items and references<br>(Outputs, Content, None, PackageReference, Skills)"] --> I["InferPackageContents<br>(skipped if EnablePackInference=false)"]
  R["Referenced projects"] -- "GetPackageContents" --> PR["_GetReferencedPackageContents"]
  M["PackageMetadata"] --> PM["_AddPackageManifest"]
  I --> A["AssignPackagePath"]
  PR --> A
  PM --> A
  A --> C["@(_PackageContent)"]
  C -- "dotnet pack" --> N["CreatePackage (.nupkg / .nuspec)"]
  C -- "nugetize" --> T["Terminal preview tree"]
```

1. **Inference (`InferPackageContents`)** turns standard MSBuild items and references into `PackageFile` items with `Source="Implicit"`. Set `EnablePackInference=false` to skip importing inference targets altogether and pack **only** explicit `PackageFile` items (plus project reference contents and metadata).
2. **Project references (`_GetReferencedPackageContents`)** invoke `GetPackageContents` on every nugetized `<ProjectReference>`, merging contents from non-packable libraries and turning packable projects into dependencies.
3. **Path assignment (`AssignPackagePath`)** resolves every item's `PackagePath` from explicit paths or from `PackFolder`, `FrameworkSpecific`, `TargetPath`, and `CodeLanguage`.
4. **Package creation (`CreatePackage`)** deduplicates identical paths by content hash, performs token replacement and indentation cleanup, and writes the `.nupkg` (and `.nuspec` if `EmitNuspec=true`).

## Packability rules

NuGetizer differs intentionally from .NET SDK Pack on when a project produces a `.nupkg`:

| Project setting | `IsPackable` | Behavior |
| --- | --- | --- |
| `<PackageId>MyLib</PackageId>` | `true` | Emits `MyLib.<version>.nupkg` on `Pack` |
| `<IsPackable>true</IsPackable>` (no `PackageId`) | `true` | `PackageId` defaults to `$(AssemblyName)` (or `$(MSBuildProjectName)`) |
| Neither `PackageId` nor `IsPackable` set | `false` | Skips `Pack`, but **still contributes** outputs via `GetPackageContents` |
| `<IsPackable>false</IsPackable>` | `false` | Skips `Pack`, even if `PackageId` is set; still contributes to referencing packages |

Because helper libraries without a `PackageId` default to `IsPackable=false`, running `dotnet pack` on a multi-project solution never accidentally packs internal helper projects, while any packable project or packaging project referencing them automatically includes their outputs.

## Where to go next

- Learn how heuristics and explicit `PackageFile` metadata work in [Content inference &amp; PackageFile](inference.md).
- See how NuGet dependencies, `PrivateAssets="all"`, and Central Package Management work in [Dependencies &amp; PrivateAssets](dependencies.md).
- Understand multi-project bundling and parallel build safety in [Project references](project-references.md).
- Coming from built-in `dotnet pack`? Read [NuGetizer vs .NET SDK Pack](../sdk-pack/readme.md).
