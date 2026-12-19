---
title: "Diagnostics"
---

# Diagnostics

NuGetizer emits clear `NG*` error codes whenever project configuration, references, skills, or duplicate paths would produce a broken or ambiguous `.nupkg`.

## MSBuild task & target errors

| Code | Source | Message & Cause | How to fix |
| --- | --- | --- | --- |
| `NG0010` | `AssignPackagePath` | *Package file '{0}' must have either 'PackFolder' or 'PackagePath' metadata.* | Add `PackFolder="..."` or `PackagePath="..."` to the `<PackageFile>` item |
| `NG0011` | `_GetReferencedPackageContents` | *Some project references cannot be properly packaged. Please install the NuGetizer package on the following projects: {0}.* | Install `NuGetizer` on the referenced project(s), or add `Pack="false"` on `<ProjectReference>` if it should not be packed |
| `NG0012` | `CreatePackage` | *Duplicate package source files with distinct content detected. Duplicates are not allowed in the package.* | Remove or exclude (`Pack="false"`) one of the colliding items, or route them to distinct `PackagePath` locations |
| `NG0013` | `AssignPackagePath` | *Content files cannot specify the reserved 'contentFiles' relative directory.* | Remove `contentFiles` from `TargetPath` and use `CodeLanguage` / `TargetFramework` metadata instead |
| `NG0014` | `GetPackageContents` | *In order to reference content from package '{0}', make sure its package reference specifies GeneratePathProperty="true".* | Remove `GeneratePathProperty="false"` (or set `GeneratePathProperty="true"`) on the `<PackageReference>` |
| `NG0015` | `CollectPackageSkills` | *PackageSkill '{0}' must point to SKILL.md or a directory containing it* (or uses symbolic links) | Point `<PackageSkill>` at a real directory containing `SKILL.md` (or the `SKILL.md` file itself) without symbolic links |
| `NG0016` | `CollectPackageSkills` | *Both '{0}' and '{1}' target 'skills/{2}/'. Choose distinct skill names.* | Rename one skill directory or disable duplicate discovery (`<PackSkills>false</PackSkills>` or `Pack="false"`) |
| `NG0017` | `CollectPackageSkills` | *'{0}' requires YAML front matter between --- lines with a nonempty name and description* (or invalid YAML) | Add valid YAML front matter (`---` ... `---`) with non-empty `name` and `description` keys |
| `NG0018` | `CollectPackageSkills` | *Skill name '{0}' must match the directory name '{1}' in '{2}'.* | Change `name:` in `SKILL.md` front matter or rename the skill directory so both match |
| `NG1001` | `GetPackageMetadata` | *The 'PackageId' property cannot be empty when 'IsPackable' is 'true'.* | Set `<PackageId>` or ensure `<AssemblyName>` / `<MSBuildProjectName>` is non-empty |
| `NG1002` | `GetPackageMetadata` / `GetPackageTargetPath` | *The 'PackageVersion' property cannot be empty.* | Set `<Version>` or `<PackageVersion>` |
| `NG1003` | `_CollectPrimaryOutputDependencies` | *Centrally managed package versions is only supported when using the Microsoft.NET.Sdk.* | Set `ManagePackageVersionsCentrally` only on SDK projects (not legacy non-SDK projects) |
| `NG1004` | `InferPackageContents` | *PackAsTool and PackAsPublish are mutually exclusive.* | Set `<PackAsPublish>false</PackAsPublish>` when packing as a `.NET tool`, or remove `<PackAsTool>true</PackAsTool>` |

## Metadata best-practice analyzer (`NuGetizer.CodeAnalysis`)

The `NuGetizer` package bundles `analyzers/dotnet/NuGetizer.CodeAnalysis.dll` and `build/NuGetizer.CodeAnalysis.targets`, which define best-practice diagnostics (`Category = NuGet`) for packable projects (`PackageId` non-empty).

> [!NOTE]
> `NuGetizer.Shared.targets` does not import `NuGetizer.CodeAnalysis.targets` automatically by default; if you want the compiler-visible properties (`CompilerVisibleProperty`) populated so `MetadataAnalyzer` evaluates them during builds, import `$(PkgNuGetizer)\build\NuGetizer.CodeAnalysis.targets` (or declare the `CompilerVisibleProperty` items listed in it) explicitly in your project or `Directory.Build.targets`.

| ID | Default severity | Condition |
| --- | --- | --- |
| `NG0101` | Warning | `Description` equals the SDK default `'Package Description'` |
| `NG0102` | Warning | `Authors` equals `AssemblyName` (default SDK value) |
| `NG0103` | Info | Neither `PackageIcon` nor `PackageIconUrl` is set |
| `NG0104` | Info | `PackageReadmeFile` is empty |
| `NG0105` | Info | No license metadata (`PackageLicenseExpression`, `PackageLicenseFile`, or `PackageLicenseUrl`) is set |
| `NG0106` | Error | More than one of `PackageLicenseExpression`, `PackageLicenseFile`, and `PackageLicenseUrl` is specified |
| `NG0107` | Info | `RepositoryCommit` is missing when packing with source control support |
| `NG0108` | Info | `RepositoryUrl` is missing when packing with source control support |
| `NG0109` | Info | `PackageProjectUrl` is missing or equals `RepositoryUrl` when packing |
| `NG0110` | Info | `EnableSourceLink` is not `true` when packing |
| `NG0111` | Info | SourceLink is enabled when packing, but `EmbedUntrackedSources` is not `true` |
