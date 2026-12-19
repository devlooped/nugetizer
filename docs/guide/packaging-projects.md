---
title: "Packaging projects & tools"
---

# Packaging projects & tools

Non-trivial NuGet packages frequently combine multiple projects: a multi-targeted library, Roslyn analyzers or source generators, MSBuild tasks with `.props`/`.targets`, and CLI tools. Trying to pack all of those from one library project makes conditional MSBuild wiring fragile.

NuGetizer gives you two clean patterns: **dedicated packaging projects** (`Microsoft.Build.NoTargets`) and **single-library aggregation** (`samples/LibAnalyzerTasks`).

## Dedicated packaging projects (`NoTargets`)

Any project with extension `.msbuildproj`, `.nuproj`, or `.proj` — or any project with `<IsPackagingProject>true</IsPackagingProject>` — automatically imports `NuGetizer.Authoring.props` and `NuGetizer.Authoring.targets`:

```xml
<Project Sdk="Microsoft.Build.NoTargets/3.7.0">
  <PropertyGroup>
    <PackageId>MySmartPackage</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
  </ItemGroup>
</Project>
```

> [!NOTE]
> `TargetFramework` is required by the underlying .NET SDK targets, even though a `NoTargets` packaging project emits no compiled assembly (`PackBuildOutput=false`, `PackFolder=Ignore`, `PackNone=true`). NuGetizer also restores `GetTargetPathWithTargetPlatformMoniker` (which `NoTargets` normally clears) so packaging projects can reference and be referenced by other projects seamlessly.

### Building a "smart" multi-component package

Reference each component project from the packaging `.msbuildproj`:

1. **Multi-targeted library** (`Lib/MyLib.csproj`) — no `PackageId`, targets `net8.0;net8.0-windows;net8.0-maccatalyst;...` (`PackFolder` defaults to `lib`).
2. **Roslyn analyzer / source generator** (`Analyzer/MyCodeAnalysis.csproj`) — no `PackageId`, sets `<PackFolder>analyzers/dotnet/roslyn4.0</PackFolder>` (or `analyzers/dotnet/cs`), and marks `Microsoft.CodeAnalysis.CSharp` `Pack="false"`.
3. **MSBuild tasks + targets** (`Build/MyTasks.csproj`) — no `PackageId`, sets `<PackFolder>buildTransitive</PackFolder>` (or `build`), includes `MySmartPackage.props` / `.targets` (packed automatically because `PackNone=true` for `build`/`buildTransitive`), and auto-excludes `Microsoft.Build.*` references while bundling `PrivateAssets="all"` runtime helpers like `Scriban` or `SharpYaml`.
4. **CLI tool** (`Tools/MyTool.csproj`) — `<OutputType>Exe</OutputType>` with `<PackFolder>tools</PackFolder>` (`PackAsPublish` bundles publish outputs automatically).

```xml
<Project Sdk="Microsoft.Build.NoTargets/3.7.0">

  <PropertyGroup>
    <PackageId>Quickstart</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PublishRepositoryUrl>true</PublishRepositoryUrl>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <PackageReference Include="Microsoft.SourceLink.GitHub" Version="8.0.0" PrivateAssets="all" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Analyzer\Quickstart.CodeAnalysis.csproj" />
    <ProjectReference Include="..\Build\Quickstart.Tasks.csproj" />
    <ProjectReference Include="..\Lib\Quickstart.csproj" />
    <ProjectReference Include="..\Tools\Quickstart.csproj" />
  </ItemGroup>

</Project>
```

Running `nugetize` on the packaging project produces the complete combined package layout:

![nugetize smart library packaging project](../img/complete.png)

Packaging projects can also reference other packaging projects — packable ones become dependencies, and non-packable ones merge their aggregated contents.

### Framework-specific packaging projects

By default, packaging projects set `PackFrameworkSpecific=false` so referenced projects keep their own target frameworks (`lib/net8.0/`, `lib/netstandard2.0/`). Set `<PackFrameworkSpecific>true</PackFrameworkSpecific>` if you want the packaging project itself to retarget non-packable references and direct `$(PackFolder)` items to its own `$(TargetFramework)`.

## Library + Analyzer + Tasks without `NoTargets`

You do not need a separate `.msbuildproj` if your primary library is already the natural entry point. As shown in [`samples/LibAnalyzerTasks`](https://github.com/devlooped/nugetizer/tree/main/samples/LibAnalyzerTasks), the library `.csproj` itself can reference non-packable analyzer and build task projects with `ReferenceOutputAssembly="false"`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackageId>LibAnalyzerTasks</PackageId>
    <Description>Sample library which includes analyzers, targets and tasks</Description>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <ProjectReference Include="..\Analyzer\Analyzer.csproj"
                      ReferenceOutputAssembly="false"
                      OutputType="Analyzer" />
    <ProjectReference Include="..\Tasks\Tasks.csproj"
                      ReferenceOutputAssembly="false" />
  </ItemGroup>

</Project>
```

With `<PackFolder>analyzers/dotnet/roslyn4.0</PackFolder>` on `Analyzer.csproj` and `<PackFolder>buildTransitive</PackFolder>` on `Tasks.csproj`, NuGetizer places every component into its proper package folder automatically.

## CLI tools (`PackAsTool`) vs. executables (`PackAsPublish`)

NuGetizer separates **.NET global/local tools** from **regular executable payloads** (such as helper tools shipped inside `tools/` of a library package):

| Scenario | Trigger | What gets packed | NuGet dependencies |
| --- | --- | --- | --- |
| **.NET Tool (`dotnet tool`)** | `PackAsTool=true`, `IsTool=true`, or `ToolCommandName` set | Delegates to SDK `PackTool` (`DotnetToolSettings.xml`, `.deps.json`, `.runtimeconfig.json`, localized resources under `tools/<tfm>/any/`) | None (suppressed); `PackageTypes` set to `DotnetTool` |
| **Executable helper (`PackAsPublish`)** | `OutputType=Exe` or `WinExe` (`CrossPlatformExecutable` capability), `IsPublishable=true`, and `PackAsTool != true` | `PublishItemsOutputGroupOutputs` into `$(PackFolder)` (framework-independent by default) | None (dependencies are included in the publish output automatically) |
| **Executable packed as library** | `OutputType=Exe` with `<PackAsPublish>false</PackAsPublish>` | Regular `BuildOutput` + `PrivateAssets="all"` bundling rules | Regular NuGet dependencies |

> [!NOTE]
> `PackAsTool` and `PackAsPublish` are mutually exclusive: setting both to `true` stops the build with error `NG1004`.

Because `PackAsPublish` packs `PublishItemsOutputGroupOutputs`, a helper CLI referenced with `<PackFolder>tools</PackFolder>` automatically bundles its third-party NuGet dependencies (like `System.CommandLine`) without needing `PrivateAssets="all"` on every package reference.
