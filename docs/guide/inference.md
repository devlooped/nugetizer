---
title: "Content inference & PackageFile"
---

# Content inference & PackageFile

At the core of NuGetizer is a single MSBuild item type: `PackageFile`. Everything packed into a `.nupkg` is ultimately a `PackageFile`, whether you declare it explicitly or let NuGetizer infer it from your project items.

## Explicit `PackageFile` items

When you want total precision — or when you disable heuristics with `EnablePackInference=false` — declare `<PackageFile>` items directly:

```xml
<ItemGroup>
  <PackageFile Include="docs/guide.md" PackagePath="docs/guide.md" />
  <PackageFile Include="assets/**/*" PackagePath="assets/" />
  <PackageFile Include="tools/helper.exe" PackFolder="tools" />
</ItemGroup>
```

Trailing slashes on `PackagePath` (either `\` or `/`) tell `AssignPackagePath` to treat `PackagePath` as a target directory and append the file path:

- If `Link` metadata is set, `PackagePath` appends `%(Link)`.
- If the include uses a recursive wildcard (`**`), `PackagePath` appends `%(RecursiveDir)%(Filename)%(Extension)` (including files directly under the wildcard root).
- Otherwise, it appends `%(RelativeDir)%(Filename)%(Extension)`, or just `%(Filename)%(Extension)` if the item's `RelativeDir` is rooted outside the project directory.

> [!NOTE]
> Rooted paths outside the project drive/root are normalized safely so NuGetizer never embeds filesystem paths inside a `.nupkg` (avoiding `NU1402` extraction errors). Items with an explicit `PackageFile` metadata `Source` default to `Explicit`, while inferred items receive `Source="Implicit"`.

### Packing files from referenced NuGet packages

Any `PackageFile` (or inferred item such as `None` or `Content`) can pull files directly out of a NuGet package referenced by the project using `PackageReference="..."` metadata:

```xml
<ItemGroup>
  <PackageReference Include="ThisAssembly" Version="2.1.5" Pack="false" />
  <PackageFile Include="icon-128.png" PackagePath="icon.png" PackageReference="ThisAssembly" />
</ItemGroup>
```

NuGetizer defaults `<GeneratePathProperty>true</GeneratePathProperty>` on all `<PackageReference>` items in `NuGetizer.props`, so `$(Pkg...)` properties are available automatically. If a referenced package has `GeneratePathProperty="false"` explicitly set, NuGetizer stops with error `NG0014`.

Because `PackageReference="ThisAssembly"` is item metadata on the file, you can pull assets even from a `Pack="false"` or `PrivateAssets="all"` build dependency without turning that package into a runtime dependency.

## `PackFolder` and `FrameworkSpecific`

Instead of hardcoding target frameworks inside `PackagePath`, set `PackFolder` (and optionally `FrameworkSpecific` and `TargetPath`). `AssignPackagePath` computes `PackagePath` automatically from `@(PackFolderKind)`:

| `PackFolder` | Package folder | `FrameworkSpecific` default | Notes |
| --- | --- | --- | --- |
| `Lib` | `lib` | `true` | Default project `$(PackFolder)` |
| `Content` / `ContentFiles` | `contentFiles` | `true` | Interchangeable; both emit `contentFiles/<lang>/<tfm>/...` |
| `Ref` | `ref` | `true` | Reference assemblies when `ProduceReferenceAssembly=true` |
| `Tool` / `Tools` | `tools` | `true` | Framework-specific tools append `<tfm>/any/<targetPath>` |
| `Build` | `build` | `false` | MSBuild props/targets and tasks |
| `BuildTransitive` | `buildTransitive` | `false` | Transitive MSBuild props/targets and tasks |
| `Native` | `native` | `false` | Native libraries |
| `Runtime` / `Runtimes` | `runtimes` | `false` | RID-specific runtime assets |
| `Analyzer` / `Analyzers` | `analyzers` | `false` | Roslyn analyzers and source generators |
| `Source` | `source` | `false` | Source assets |
| `None` | *(package root)* | `false` | Preserves `%(RelativeDir)` unless `TargetPath` or `Link` is set |
| `Ignore` | *(none)* | `false` | Used by packaging projects to skip primary build output |
| `Dependency` | *(nuspec)* | `true` | NuGet `<dependency>` groups |
| `FrameworkReference` | *(nuspec)* | `true` | `<frameworkAssembly>` entries |
| `Metadata` | *(nuspec)* | `false` | Package manifest item |

Any unknown `PackFolder` value (such as `Workbooks` or `analyzers/dotnet/roslyn4.0`) automatically camel-cases the leading character (`workbooks`, `analyzers/dotnet/roslyn4.0`) with `FrameworkSpecific=false` unless overridden.

### Rules for well-known folders vs root (`None`)

- For well-known folders (`lib`, `build`, `tools`, etc.), NuGetizer places files at the root of that folder (`%(Filename)%(Extension)`) by default, unless you specify `TargetPath`, `Link`, or `PackagePath`.
- For `None` (no `PackageFolder`), NuGetizer preserves the project-relative directory (`%(RelativeDir)%(Filename)%(Extension)`).
- Platform-suffixed target frameworks such as `net10.0-windows` automatically resolve to include `$(TargetPlatformVersion)` (for example `lib/net10.0-windows7.0/`).
- Set `PackFrameworkSpecific="false"` on a project (or `FrameworkSpecific="false"` on an item) to omit the target framework segment — useful for tools or build tasks that shouldn't include `<tfm>/any/`.

## Turning inference on, off, or customizing rules

Set `<EnablePackInference>false</EnablePackInference>` to skip importing `NuGetizer.Inference.props` and `NuGetizer.Inference.targets` completely. With inference disabled, only explicit `<PackageFile>` items, referenced project contents, and package metadata are packed.

With inference enabled (the default), NuGetizer evaluates `@(PackInference)` candidate groups controlled by `Pack[ItemType]` properties and per-item `Pack="true|false"` metadata:

| Property | Default | What it controls |
| --- | --- | --- |
| `PackBuildOutput` | `true` (unless packaging project or `PackAsTool=true`) | Primary assembly, key output, XML documentation (`DocumentationProjectOutputGroupOutput`) |
| `PackSymbols` | `true` when `PackBuildOutput=true` | Portable PDB symbol files (`DebugSymbolsProjectOutputGroupOutput`) |
| `PackSatelliteDlls` | `true` when `PackBuildOutput=true` | Culture-specific `.resources.dll` files (including from `PrivateAssets="all"` dependencies) |
| `PackRefAssembly` | `true` when `PackBuildOutput=true` and `ProduceReferenceAssembly=true` | Reference assembly (`$(TargetRefPath)`) packed under `ref/<tfm>/` |
| `PackContent` | `true` | `<Content>` items (packed unless `Pack="false"`) |
| `PackNone` | `true` when `PackFolder` is `build`/`buildTransitive` or `IsPackagingProject=true`; otherwise empty | `<None>` items |
| `PackCompile` | empty (`false`) | `<Compile>` items (excludes `$(IntermediateOutputPath)/**/*$(DefaultLanguageSourceExtension)`) |
| `PackReadme` | `true` | Auto-discovers `readme.md` or `$(PackageReadmeFile)` |
| `PackSkills` | `true` | Auto-discovers `$(PackageSkillsDirectory)/*/SKILL.md` |
| `PackDependencies` | empty (treated as `true`) | `<PackageReference>` items (set `false` to omit all dependencies) |
| `PackFrameworkReferences` | `true` when `PackFolder=lib` and `PackDependencies != false` | `<Reference>` items from `{TargetFrameworkDirectory}` |
| `PackProjectReferences` | `true` | Invoking `GetPackageContents` on `<ProjectReference>` items |

Other built-in item types supported via `Pack[ItemType]` properties and `<PackInference>` include `EmbeddedResource`, `ApplicationDefinition`, `Page`, `Resource`, `SplashScreen`, `DesignData`, `DesignDataWithDesignTimeCreatableTypes`, `CodeAnalysisDictionary`, `AndroidAsset`, `AndroidResource`, and `BundleResource`.

### Filtering candidates with `PackExclude`

Each `<PackInference>` item supports a semicolon-separated list of Minimatch glob patterns in `PackExclude`:

```xml
<ItemGroup>
  <PackInference Update="Content" PackExclude="docs/**/*.*;**/*grpc*.*" />
</ItemGroup>
```

You can also introduce entirely new item types to inference by adding a `<PackInference Include="Data" />` item and configuring its metadata defaults in an `<ItemDefinitionGroup>`.

### Item metadata precedence

An item in an inferred group is packed whenever any of `Pack="true"`, `PackagePath`, `PackFolder`, or `PackageReference` is set — **unless** `Pack="false"` is set (`Pack="false"` always wins). You can turn off inference for a whole item type via `<ItemDefinitionGroup>`:

```xml
<ItemDefinitionGroup>
  <PackageReference>
    <Pack>false</Pack>
  </PackageReference>
</ItemDefinitionGroup>
```

## `CopyToOutputDirectory` behavior

Whenever a packable item sets `CopyToOutputDirectory` to `PreserveNewest` (or any value other than empty or `Never`) and does not declare an explicit `PackFolder`:

1. Its `PackFolder` changes automatically to match the project's `$(PackFolder)` (for instance `lib`, `build`, or `tools`) instead of `content` or `none`.
2. NuGetizer packs the file from the build output directory (`$(OutputPath)%(TargetPath)`) rather than the project source directory, so any MSBuild target that transforms the copied file during build has its changes packed.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackageId>GeneratorTasks</PackageId>
    <PackFolder>build</PackFolder>
  </PropertyGroup>
  <ItemGroup>
    <!-- Automatically lands in build/Template.sbntxt from $(OutputPath) -->
    <Content Update="Template.sbntxt" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

> [!WARNING]
> Prefer `CopyToOutputDirectory="PreserveNewest"` over `Always` so MSBuild incremental builds stay fast. Also note that `CopyToOutputDirectory` (MSBuild's build-time copy) is distinct from `CopyToOutput` (NuGet's `contentFiles` attribute in `.nuspec`).

## Working with `contentFiles`

Files whose `PackFolder` resolves to `content` or `contentFiles` generate NuGet `<contentFiles>` entries in `.nuspec` and obey NuGet v4+ `contentFiles` metadata on the MSBuild item:

- `CodeLanguage`: subfolder under `contentFiles/` (defaults to `any`; supports `%(Extension)` such as `.cs` -> `cs`). For `<Compile>` items, defaults to `$(DefaultLanguageSourceExtension)` trimmed of the leading dot.
- `TargetFramework`: defaults to the project's target framework (or `any` when empty). Override explicitly with `TargetFramework="any"`.
- `BuildAction`: sets `buildAction` in `.nuspec` (defaults to the item type name, e.g., `Content`, `Compile`, `EmbeddedResource`).
- `CopyToOutput`: sets `copyToOutput` (`true` / `false`) in `.nuspec`.
- `Flatten`: sets `flatten` (`true` / `false`) in `.nuspec`.

```xml
<ItemGroup>
  <Content Include="HowTo.txt"
           TargetFramework="any"
           CodeLanguage="any"
           BuildAction="None"
           CopyToOutput="true"
           Flatten="true" />
</ItemGroup>
```

Do not put `contentFiles\` in `TargetPath` yourself — NuGetizer validates this and reports `NG0013`, instructing you to use `CodeLanguage` and `TargetFramework` metadata instead.

### Source-only packages

Because `<Compile>` items already default to `PackFolder="content"`, `BuildAction="Compile"`, and `CodeLanguage="$(DefaultLanguageSourceExtension)"` (while excluding intermediate generated files under `obj/`), creating a source-only package takes two properties:

```xml
<PropertyGroup>
  <TargetFrameworks>netstandard2.0;net8.0</TargetFrameworks>
  <PackageId>MySourceLibrary</PackageId>
  <PackBuildOutput>false</PackBuildOutput>
  <PackCompile>true</PackCompile>
</PropertyGroup>
```

Your project continues to compile normally and can be referenced by test projects, while the `.nupkg` ships the C# source files under `contentFiles/cs/<tfm>/`.

## Reference assemblies, symbols, and satellite assemblies

- **Reference assemblies (`PackRefAssembly`)**: when `<ProduceReferenceAssembly>true</ProduceReferenceAssembly>` is enabled and `PackBuildOutput=true`, NuGetizer automatically packs `$(TargetRefPath)` into `ref/<tfm>/` alongside the implementation assembly in `lib/<tfm>/`. Opt out individually with `<PackRefAssembly>false</PackRefAssembly>`.
- **Portable symbols (`PackSymbols`)**: NuGetizer includes PDBs in `$(PackFolder)/<tfm>/` by default (`PackSymbols=true`) so portable PDBs (standalone or embedded with `<DebugType>embedded</DebugType>`) combined with SourceLink give consumers out-of-the-box debugging. Set `<PackSymbols>false</PackSymbols>` to omit PDBs.
- **Satellite resources (`PackSatelliteDlls`)**: `.resources.dll` files from the project and from `PrivateAssets="all"` package dependencies are packed into `$(PackFolder)/<tfm>/<culture>/` automatically.

## Duplicate handling

When multiple items resolve to the exact same `PackagePath` — common when multi-targeting or aggregating shared assets across project references — `CreatePackage` resolves duplicates safely:

1. Identical `Filename`, `Extension`, last-write timestamp, and file length are collapsed to a single entry.
2. Files with different timestamps are hashed (MD5); identical content is collapsed cleanly.
3. Files with the same `PackagePath` but **distinct content** fail the pack with error `NG0012` instead of silently overwriting one file with another.
