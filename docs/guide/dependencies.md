---
title: "Dependencies & PrivateAssets"
---

# Dependencies & PrivateAssets

NuGetizer translates `<PackageReference>` and `<Reference>` items into `PackageFile` items with `PackFolder="Dependency"` and `PackFolder="FrameworkReference"`, giving dependency packing the same uniform rules and `Pack="true|false"` overrides as files.

## Package dependencies by default

Any `<PackageReference>` in a project automatically becomes a NuGet dependency for the project's target framework (unless `PackDependencies="false"` or `SuppressDependenciesWhenPacking="true"`):

- `NuGetizer` itself and `NETStandard.Library` are excluded automatically.
- In projects whose `PackFolder` is `build` or `buildTransitive`, package references starting with `Microsoft.Build` (such as `Microsoft.Build.Tasks.Core` or `Microsoft.Build.Utilities.Core`) default to `Pack="false"` so build-time MSBuild APIs never pollute consuming projects' dependency graphs. Add `Pack="true"` if you explicitly want one as a package dependency.
- If a package is marked `<DevelopmentDependency>true</DevelopmentDependency>` in its own `.nuspec` and referenced with `PrivateAssets="all"` (the default for analyzers and build packages), it will not be packed as a dependency or bundled into your outputs. You can still force a development dependency into `.nuspec` explicitly with `Pack="true"`.

```xml
<ItemGroup>
  <!-- Packed as a NuGet dependency for the project's TFM -->
  <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />

  <!-- Excluded completely from both .nuspec dependencies and bundled DLLs -->
  <PackageReference Include="InternalGenerator" Version="1.2.0" Pack="false" />
</ItemGroup>
```

## Bundling dependencies with `PrivateAssets="all"`

When a `<PackageReference>` specifies `PrivateAssets="all"`, NuGetizer omits it from the `.nuspec` dependencies and **bundles its copy-local runtime assets** into the project's `PackFolder` (when `PackBuildOutput=true` and neither `PackAsTool` nor `PackAsPublish` is active):

```xml
<ItemGroup>
  <PackageReference Include="Scriban" Version="5.12.0" PrivateAssets="all" />
</ItemGroup>
```

NuGetizer handles the hard edge cases automatically:

- **Runtime `lib` over `ref`**: when NuGet resolves a compile-time `ref/<tfm>/*.dll` assembly alongside a runtime `lib/<tfm>/*.dll` assembly, NuGetizer swaps in the `lib/` implementation assembly so consumers get runnable binaries instead of reference-only stubs.
- **Transitive closure**: using `InferImplicitPackageReference`, NuGetizer walks `PackageDependencies` from `project.assets.json` and bundles the transitive dependency tree of `PrivateAssets="all"` packages too.
- **Development dependencies skipped**: NuGetizer inspects `PackageDefinitions` `.nuspec` manifests and skips any dependency (and its transitive subtree) flagged as `DevelopmentDependency`.
- **Satellite resource assemblies**: localized `.resources.dll` files (`ResourceCopyLocalItems`) belonging to `PrivateAssets="all"` dependencies are packed alongside the bundled assemblies.
- **Opt out of transitive bundling**: set `PackTransitive="false"` on a `<PackageReference>` to bundle only its direct assets (or `Pack="false"` to exclude it completely).

### Partial `PrivateAssets`

If `PrivateAssets` specifies a specific asset folder rather than `all` (for example `PrivateAssets="lib"`), NuGetizer keeps the package reference as a NuGet dependency while also bundling the matching private asset files (`*/lib/*`) into `$(PackFolder)`.

## `PackInclude` and `PackExclude`

NuGet supports `include` and `exclude` asset-flow attributes on each `<dependency>` element in `.nuspec`. By default, NuGetizer maps `IncludeAssets` and `ExcludeAssets` from your `<PackageReference>` to those attributes.

If you want your package's consumers to receive different `include`/`exclude` asset flow than your own project used to build, set `PackInclude` and `PackExclude` on `<PackageReference>`:

```xml
<ItemGroup>
  <PackageReference Include="MyCodeGenerator"
                    Version="2.0.0"
                    IncludeAssets="analyzers;build"
                    PackInclude="all"
                    PackExclude="buildTransitive" />
</ItemGroup>
```

When multiple items or transitive paths contribute the same dependency ID for a target framework, `CreatePackage` merges their version constraints (tightest lower and upper bounds) and unions their include/exclude lists.

## Framework assembly references

On .NET Framework targets (`net472`, `net48`, etc.), `<Reference>` items resolved from `{TargetFrameworkDirectory}` are automatically emitted as `<frameworkAssembly>` references in `.nuspec` whenever `PackFrameworkReferences` is `true` (default when `PackFolder=lib` and `PackDependencies != false`):

```xml
<ItemGroup>
  <Reference Include="PresentationFramework" />
  <!-- Exclude a specific framework reference from .nuspec -->
  <Reference Include="System.Web" Pack="false" />
</ItemGroup>
```

## Central Package Management (CPM)

NuGetizer natively supports MSBuild Central Package Management (`ManagePackageVersionsCentrally=true` and `Directory.Packages.props`), as well as floating wildcard versions such as `Version="4.0.*"`:

```xml
<!-- Directory.Packages.props -->
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
    <PackageVersion Include="Castle.Core" Version="5.1.1" />
  </ItemGroup>
</Project>
```

```xml
<!-- Library.csproj -->
<ItemGroup>
  <!-- Resolves to 5.1.1 from Directory.Packages.props -->
  <PackageReference Include="Castle.Core" />
  <!-- Honors VersionOverride per project -->
  <PackageReference Include="Newtonsoft.Json" VersionOverride="13.0.1" />
</ItemGroup>
```

`_UpdatePackageReferenceVersions` and `InferImplicitPackageReference` resolve the exact version from `VersionOverride` first, then from the restored `PackageDependencies` graph in `project.assets.json`. Using CPM without `Microsoft.NET.Sdk` produces error `NG1003`.
