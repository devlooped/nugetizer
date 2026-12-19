---
title: "The project"
---

# The project

NuGetizer began as an implementation of the [NuGetizer 3000](https://github.com/NuGet/Home/wiki/NuGetizer-3000) MSBuild packaging design and evolved through years of shipping complex multi-targeted libraries, analyzers, MSBuild task packages, and .NET CLI tools.

## Repository layout

| Path | Description |
| --- | --- |
| [`src/NuGetizer.Tasks`](https://github.com/devlooped/nugetizer/tree/main/src/NuGetizer.Tasks) | The MSBuild `.props`, `.targets`, and custom tasks (`AssignPackagePath`, `CreatePackage`, `CollectPackageSkills`, `InferImplicitPackageReference`, `EvaluateWildcards`, `EntryTarget`, `WriteItemsToFile`) packaged as `NuGetizer` |
| [`src/dotnet-nugetize`](https://github.com/devlooped/nugetizer/tree/main/src/dotnet-nugetize) | The `dotnet-nugetize` (`nugetize`) global CLI tool built with Spectre.Console |
| [`src/CodeAnalysis`](https://github.com/devlooped/nugetizer/tree/main/src/CodeAnalysis) | `NuGetizer.CodeAnalysis` metadata best-practice analyzer (`NG0101`–`NG0111`) bundled inside `NuGetizer` |
| [`samples/LibAnalyzerTasks`](https://github.com/devlooped/nugetizer/tree/main/samples/LibAnalyzerTasks) | Working sample combining a library, Roslyn incremental source generator, MSBuild targets, and integration tests |
| [`src/NuGetizer.Tests`](https://github.com/devlooped/nugetizer/tree/main/src/NuGetizer.Tests) | Scenario and inline MSBuild integration test suite covering inference, multi-targeting, parallel builds, skills, readme processing, tools, and package validation |
| [`docs`](https://github.com/devlooped/nugetizer/tree/main/docs) | This Lunet documentation site |

## Dogfooding CI builds

Every commit to `main` and every pull request publishes CI packages to the feed `https://pkg.kzu.app/index.json`:

- **PR builds**: `42.42.[RUN_ID]-pr[NUMBER]` (for example `42.42.1626-pr655`)
- **Branch builds**: `42.42.[RUN_ID]-[BRANCH]` (for example `42.42.1650-main`)

Add the CI feed to `nuget.config` or `<RestoreSources>` to try unreleased fixes or enhancements immediately.

## Building and testing locally

- On **Linux/macOS**: run `dnx --yes retest` from the repository root.
- On **Windows**: restore the Windows test scenarios (`dotnet restore Scenarios/given_a_packaging_project/a.nuproj` and `dotnet workload restore Scenarios/given_multitargeting_libraries/uilibrary.csproj` inside `src/NuGetizer.Tests`), build `src/NuGetizer.Tests` with Visual Studio Desktop MSBuild (`msbuild -r`), and then run `dnx --yes retest -- --no-build`.
- Formatting is validated in CI via `dotnet format whitespace --verify-no-changes -v:diag --exclude ~/.nuget` and `dotnet format style --verify-no-changes -v:diag --exclude ~/.nuget`.

See [`AGENTS.md`](https://github.com/devlooped/nugetizer/blob/main/AGENTS.md) and [`.github/copilot-instructions.md`](https://github.com/devlooped/nugetizer/blob/main/.github/copilot-instructions.md) for architecture notes and build instructions.

## License

NuGetizer is open source under the [MIT license](https://github.com/devlooped/nugetizer/blob/main/license.txt).
Use of the package by organizations generating revenue is subject to the
[Open Source Maintenance Fee EULA](https://github.com/devlooped/nugetizer/blob/main/osmfeula.txt);
[sponsoring Devlooped on GitHub](https://github.com/sponsors/devlooped) covers all Devlooped packages.
