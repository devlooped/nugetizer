---
title: "Project references"
---

# Project references

Built-in SDK Pack treats every `<ProjectReference>` as a separate NuGet package dependency by default. NuGetizer replaces that assumption with an explicit MSBuild contract: the **`GetPackageContents`** target.

## Non-packable vs. packable references

When packing a project with `<ProjectReference>` items (unless `PackProjectReferences=false` or the reference has `Pack="false"`):

1. NuGetizer checks whether each referenced project has NuGetizer installed (`IsNuGetized=true`). If not, packing stops with error `NG0011`.
2. It calls `GetPackageContents` on each nugetized reference.
3. What happens next depends on whether the referenced project builds its own package:

```mermaid
flowchart TD
  R["ProjectReference item"] --> P{"Is referenced project<br>packable?<br>(PackageId or IsPackable=true)"}
  P -- "No (helper library, tasks, analyzer)" --> B["Bundle its files and lift its NuGet<br>dependencies into this package"]
  P -- "Yes (own package)" --> A{"Has PrivateAssets=all?"}
  A -- "No" --> D["Add as NuGet dependency<br>(ID + PackageVersion)"]
  A -- "Yes" --> B2["Force _PackAsPrivateAssets=true;<br>bundle its assets and transitive refs<br>into caller PackFolder"]
```

- **Non-packable reference (no `PackageId`, `IsPackable=false`)**: its build outputs, XML docs, PDB symbols, satellite DLLs, content files, and NuGet dependencies flow directly into the referencing package. The day you add `<PackageId>` to that library, it seamlessly flips to a NuGet dependency instead.
- **Packable reference (`PackageId` or `IsPackable=true`)**: its files are **not** bundled; instead it becomes a NuGet dependency group entry using its `PackageId` and `PackageVersion`.

## Multi-targeting & framework resolution

NuGetizer adjusts target frameworks depending on who is doing the packing:

- **Library or framework-specific packaging project**: if a `net6.0;net8.0` library references a `netstandard2.0` non-packable helper library, NuGetizer retargets the helper's outputs into **both** `lib/net6.0/` and `lib/net8.0/`, and lifts the helper's NuGet dependencies into the `net6.0` and `net8.0` dependency groups.
- **Non-framework-specific packaging project (`NoTargets` / `.msbuildproj`)**: NuGetizer preserves each referenced project's **original** target frameworks (for example keeping `lib/net8.0/`, `lib/net8.0-windows7.0/`, and `lib/netstandard2.0/` intact in one multi-targeted package).

## Per-reference overrides

You can override how any `<ProjectReference>` contributes directly on the reference element:

```xml
<ItemGroup>
  <!-- Place a non-packable reference into a specific folder -->
  <ProjectReference Include="..\Analyzers\MyAnalyzers.csproj"
                    PackFolder="analyzers/dotnet/cs"
                    ReferenceOutputAssembly="false" />

  <!-- Bundle a packable project privately (including its own references!) -->
  <ProjectReference Include="..\SharedCore\SharedCore.csproj"
                    PrivateAssets="all" />

  <!-- Make a packable project dependency framework-independent -->
  <ProjectReference Include="..\BuildTasks\BuildTasks.csproj"
                    FrameworkSpecific="false" />

  <!-- Exclude a reference from packing altogether -->
  <ProjectReference Include="..\TestHelpers\TestHelpers.csproj"
                    Pack="false" />
</ItemGroup>
```

Setting `PrivateAssets="all"` on a `<ProjectReference>` passes `_PackAsPrivateAssets=true` to `GetPackageContents`, which turns the reference (and any nugetized references it in turn depends on) non-packable for content collection and defaults its `PackFolder`/`PackFrameworkSpecific` to the referencing project's values unless overridden on the reference.

## Parallel build safety

In MSBuild, calling a referenced project with any extra global property creates a separate project configuration instance. If that configuration runs `Build`, it compiles in parallel into the **same `obj/` directory** as the normal build, causing `CS2012` file-in-use races.

NuGetizer avoids double compilation by design:

1. `_GetReferencedPackageContents` invokes `GetPackageContents` using the exact `SetConfiguration`, `SetPlatform`, and `SetTargetFramework` properties a normal `Build` uses, so `GetPackageContents` reuses the already-built project instance.
2. Only `PackFolder` / `PackFrameworkSpecific` (for a `PackFolder` override or `PrivateAssets="all"`) and `_PackAsPrivateAssets` (for `PrivateAssets="all"`) are passed — and only to `GetPackageContents`.
3. `NuGetizer.Shared.targets` adds those three properties to `_GlobalPropertiesToRemoveFromProjectReferences`, so MSBuild strips them before `ResolveProjectReferences` ever builds transitive projects.

As a result, every project in a multi-project solution compiles **at most once**, even under parallel builds (`-m`) or combined `Build,Pack` runs.
