---
title: "Migrating from SDK Pack"
---

# Migrating from SDK Pack

Migrating an existing solution from built-in .NET SDK Pack to NuGetizer typically deletes custom MSBuild targets and `.nuspec` workarounds rather than adding complexity.

## Migration checklist

1. **Add `NuGetizer` to every packed and referenced project** (or once in a shared `Directory.Build.props` for `src/`):

```xml
<ItemGroup>
  <PackageReference Include="NuGetizer" Version="*" />
</ItemGroup>
```

   Do not add `NuGetizer` to unit test projects unless you pack them; if a packable project somehow references a test/helper project that does not use NuGetizer, either install `NuGetizer` on it or mark `<ProjectReference ... Pack="false" />`.

2. **Verify `PackageId` / `IsPackable` on every project you publish**:
   Remember that NuGetizer sets `IsPackable=false` when neither `PackageId` nor `IsPackable=true` is specified. If a library previously relied on SDK Pack's implicit `IsPackable=true` (packing under `$(AssemblyName)` without declaring `<PackageId>`), add either `<PackageId>` or `<IsPackable>true</IsPackable>`.
3. **Remove manual `Pack="true" PackagePath="/"` boilerplate for readmes and icons**:
   Setting `<PackageIcon>icon.png</PackageIcon>` or keeping `readme.md` (or `<PackageReadmeFile>`) alongside the project is all NuGetizer needs.
4. **Replace custom `TargetsForTfmSpecificBuildOutput` / `BuildOutputInPackage` hacks**:
   Delete custom copy-local targets used to bundle `PrivateAssets="all"` dependencies or internal project references — NuGetizer handles both natively.
5. **Preview with `nugetize`**:

```shell-session
dotnet tool install -g dotnet-nugetize
dotnet restore
nugetize
```

   Compare the printed metadata, dependency groups, and file paths against your existing `.nupkg` before running `dotnet pack`.

## Before & after examples

### Bundling an internal project reference

In SDK Pack, bundling `Core.csproj` inside `PublicApi.csproj` requires setting `PrivateAssets="all"` and wiring a custom `TargetsForTfmSpecificBuildOutput` target to gather its `.dll`, `.pdb`, and `.xml`:

```xml
<!-- Before: SDK Pack -->
<PropertyGroup>
  <TargetsForTfmSpecificBuildOutput>$(TargetsForTfmSpecificBuildOutput);CopyProjectReferencesToPackage</TargetsForTfmSpecificBuildOutput>
</PropertyGroup>
<ItemGroup>
  <ProjectReference Include="..\Core\Core.csproj" PrivateAssets="all" />
</ItemGroup>
<Target Name="CopyProjectReferencesToPackage" DependsOnTargets="BuildOnlySettings;ResolveReferences">
  <ItemGroup>
    <BuildOutputInPackage Include="@(ReferenceCopyLocalPaths-&gt;WithMetadataValue('ReferenceSourceTarget', 'ProjectReference')-&gt;WithMetadataValue('PrivateAssets', 'All'))" />
  </ItemGroup>
</Target>
```

With NuGetizer, omit `<PackageId>` on `Core.csproj`, install `NuGetizer` on both projects, and reference `Core.csproj` normally:

```xml
<!-- After: NuGetizer -->
<ItemGroup>
  <ProjectReference Include="..\Core\Core.csproj" />
</ItemGroup>
```

`Core.dll`, `Core.pdb`, `Core.xml`, satellite DLLs, and `Core`'s NuGet dependencies are packed into `PublicApi`'s target frameworks automatically.

### Bundling a `PrivateAssets="all"` NuGet dependency

In SDK Pack, bundling a dependency (such as `Scriban` in an analyzer or source generator) requires `CopyLocalLockFileAssemblies`, manually enumerating `RuntimeCopyLocalItems` or `Pkg*` path properties, and manually handling transitive dependencies:

```xml
<!-- Before: SDK Pack -->
<PropertyGroup>
  <GetTargetPathDependsOn>$(GetTargetPathDependsOn);GetDependencyTargetPaths</GetTargetPathDependsOn>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Scriban" Version="5.12.0" PrivateAssets="all" GeneratePathProperty="true" />
</ItemGroup>
<Target Name="GetDependencyTargetPaths">
  <ItemGroup>
    <TargetPathWithTargetPlatformMoniker Include="$(PKGScriban)\lib\netstandard2.0\Scriban.dll" IncludeRuntimeDependency="false" />
    <None Include="$(PKGScriban)\lib\netstandard2.0\Scriban.dll" Pack="true" PackagePath="analyzers/dotnet/cs" Visible="false" />
  </ItemGroup>
</Target>
```

With NuGetizer:

```xml
<!-- After: NuGetizer -->
<PropertyGroup>
  <PackFolder>analyzers/dotnet/cs</PackFolder>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Scriban" Version="5.12.0" PrivateAssets="all" />
</ItemGroup>
```

NuGetizer places your analyzer DLL and `Scriban.dll` (plus any non-development transitive dependencies) in `analyzers/dotnet/cs/`.

### Dynamic package files (`BeforeTargets="GetPackageContents"`)

If you previously used `TargetsForTfmSpecificContentInPackage` and `TfmSpecificPackageFile` to inject generated files per TFM, switch to a target running before `GetPackageContents` that adds `<PackageFile>` items:

```xml
<!-- Before: SDK Pack -->
<PropertyGroup>
  <TargetsForTfmSpecificContentInPackage>$(TargetsForTfmSpecificContentInPackage);AddDocs</TargetsForTfmSpecificContentInPackage>
</PropertyGroup>
<Target Name="AddDocs">
  <ItemGroup>
    <TfmSpecificPackageFile Include="..\docs\**\*.md" PackagePath="docs\%(RecursiveDir)%(Filename)%(Extension)" />
  </ItemGroup>
</Target>
```

```xml
<!-- After: NuGetizer -->
<Target Name="AddDocs" BeforeTargets="GetPackageContents">
  <ItemGroup>
    <PackageFile Include="..\docs\**\*.md" PackagePath="docs/" />
  </ItemGroup>
</Target>
```

The trailing `/` on `PackagePath="docs/"` automatically preserves `%(RecursiveDir)%(Filename)%(Extension)`.
