---
title: "dotnet-nugetize & devloop"
---

# `dotnet-nugetize` & inner devloop

Creating complex NuGet packages shouldn't require full compiles, zipping `.nupkg` archives, and inspecting zip entries on every tweak. NuGetizer pairs the `dotnet-nugetize` CLI tool with automatic local cache cleanup for a tight edit-inspect-test loop.

## Installing and running `nugetize`

Install the global tool once:

```shell-session
dotnet tool install -g dotnet-nugetize
```

Run `nugetize` from a directory containing a `.csproj`, `.msbuildproj`, `.sln`, or `.slnx` file (or pass the path explicitly):

```shell-session
nugetize
nugetize src/MyPackage.msbuildproj -p:Configuration=Release
nugetize MySolution.slnx -r
```

`nugetize` prints the package filename, a clickable link to the emitted `.nuspec`, resolved metadata, per-target-framework dependencies, and the complete package file tree (including `buildAction`, `copyToOutput`, and `flatten` attributes where set).

![nugetize output for multi-targeting and cross-project references](../img/dotnet-nugetize.png)

If you run `nugetize` on a non-packable project (or a solution whose projects are all non-packable), it automatically switches to content-inspection mode and prints the contributed package contents and dependencies that referencing projects will receive.

### How `nugetize` stays fast

Instead of building binaries and zipping a `.nupkg`, `nugetize` runs MSBuild with design-time build optimizations:

- `SkipCompilerExecution=true`, `DesignTimeBuild=true`, `DesignTimeSilentResolution=true`, `ResolveAssemblyReferencesSilent=true`
- `EmitPackage=false` and `EmitNuspec=true` (so you can inspect the generated `.nuspec` immediately)
- `EnablePackCleanup=false` and `EnablePackageValidation=false` (so previewing never deletes your built `.nupkg` or fails validation on a skipped build)
- `EnableSourceLink=true` and `EnableSourceControlManagerQueries=true` (so SourceLink metadata renders accurately)
- For solutions (`.sln` / `.slnx`), automatically injects `after.<name>.sln.targets` temporarily so non-nugetized projects (like test projects) are skipped cleanly

### Command-line options

| Option | Description |
| --- | --- |
| `-?`, `-h`, `--help` | Display usage and MSBuild examples |
| `-b`, `--bl`, `--binlog` | Generate `msbuild.binlog` (`ProjectImports=None`) and open it on completion |
| `-v`, `--verbose` | Render raw MSBuild output |
| `-i`, `--items:<path>` | Save the full `@(PackageMetadata)` and `@(PackageContent)` XML items to `<path>` |
| `--version` | Display tool version, commit SHA, and copyright |
| `[msbuild args]` | Any extra MSBuild arguments (`-r` to restore, `-p:Configuration=Release`, `-v:m`, etc.) |

## Inner devloop & automatic cache cleanup

Testing a local NuGet package inside a sample or consumer project usually hits NuGet's local caches when rebuilding the same version number (such as `42.42.42` or `1.0.0-dev`).

Outside CI environments (`$(CI) != 'true'`), whenever `Pack` runs with `EnablePackCleanup=true` (the default), `NuGetizer.Cleanup.targets` automatically performs three cleanups:

1. **`CleanPackageOutput`** (before `Pack`): deletes previous `$(PackageId).x.y.z*.nupkg` files in `$(PackageOutputPath)`.
2. **`CleanCachedPackageId`** (after `Pack`): deletes `%userprofile%\.nuget\packages\<packageid>` (`$(NuGetCache)`).
3. **`CleanHttpNuGetCache`** (after `Pack`, when `CleanHttpNuGetCacheOnPack=true`): clears NuGet's v3 HTTP cache (`$(LocalAppData)\NuGet\v3-cache`).

Combined with `Clean` (`IncrementalCleanPackageOutput`), testing local changes takes two steps:

1. Run `dotnet pack` on your library or packaging project.
2. Run `dotnet restore` / `dotnet build` on your consumer sample project.

To disable cleanup (for example when packing multiple packages that a test project in the same build restores simultaneously), set `<EnablePackCleanup>false</EnablePackCleanup>`, or keep package cache cleanup while disabling HTTP cache cleanup with `<CleanHttpNuGetCacheOnPack>false</CleanHttpNuGetCacheOnPack>`.

### Recommended local repo layout (`Directory.Build.props`)

Route all packed `.nupkg` outputs into one shared `bin/` folder and add it conditionally as a restore source for your samples/tests:

```xml
<!-- src/Directory.Build.props -->
<Project>
  <PropertyGroup>
    <PackageOutputPath Condition="'$(PackageOutputPath)' == ''">$(MSBuildThisFileDirectory)..\bin</PackageOutputPath>
  </PropertyGroup>
</Project>
```

```xml
<!-- samples/Directory.Build.props -->
<Project>
  <PropertyGroup>
    <RestoreSources>https://api.nuget.org/v3/index.json;$(RestoreSources)</RestoreSources>
    <RestoreSources Condition="Exists('$(MSBuildThisFileDirectory)..\bin\')">
      $([System.IO.Path]::GetFullPath('$(MSBuildThisFileDirectory)..\bin'));$(RestoreSources)
    </RestoreSources>
  </PropertyGroup>
</Project>
```

## SourceLink, short SHAs, and CI workflows

- **SourceLink integration**: with `PublishRepositoryUrl=true` and SourceLink enabled, NuGetizer populates `RepositoryType`, `RepositoryUrl`, `RepositoryCommit`, and automatically defaults `PackageProjectUrl` to `RepositoryUrl` when unset.
- **Short commit hashes**: `UseShortSourceRevisionId` defaults to `true`, shortening `$(SourceRevisionId)` to 9 characters (`RepositorySha`) for both `RepositoryCommit` in `.nuspec` and the `+sha` suffix of `AssemblyInformationalVersion`. Set `<UseShortSourceRevisionId>false</UseShortSourceRevisionId>` to keep the full 40-character SHA.
- **Automatic CI branch detection**: when `RepositoryBranch` is unset, `NuGetizer.PackageMetadata.targets` infers branch and pull-request names (`pr123`) automatically from GitHub Actions (`GITHUB_REF`), Azure DevOps (`BUILD_SOURCEBRANCH`), AppVeyor, TeamCity, TravisCI, CircleCI, GitLab, and Buddy.
- **Package validation**: for multi-targeted projects (`$(TargetFrameworks) != ''`) built in `Release`, NuGetizer enables `<EnablePackageValidation>true</EnablePackageValidation>` by default so API mismatches across target frameworks are caught automatically.
- **Skip rebuilds in CI (`BuildOnPack=false` / `--no-build`)**: if you build first and pack in a separate step, pass `--no-build` (`NoBuild=true`) or set `<BuildOnPack>false</BuildOnPack>`. NuGetizer preserves transitive project outputs without re-triggering builds.
