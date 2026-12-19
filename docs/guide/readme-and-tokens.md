---
title: "Readmes, icons & tokens"
---

# Readmes, icons & tokens

NuGetizer automates package documentation and visual assets — discovering `readme.md` and `PackageIcon` files automatically, integrating with the [Readme](https://www.nuget.org/packages/Readme) package for markdown includes and GitHub URL expansion, replacing `$token$` placeholders, and cleaning up multi-line XML text metadata.

## Package Readme inference

If a `readme.md` file exists next to your project (or you set `<PackageReadmeFile>docs/readme.txt</PackageReadmeFile>`), NuGetizer automatically:

1. Includes the file at the package root (`readme.md` or the filename/extension of `$(PackageReadmeFile)`), whether it appears in `<None>`, `<Content>`, or only on disk.
2. Sets the `.nuspec` `<readme>` element automatically.

You do not need `<None Update="readme.md" Pack="true" PackagePath="/" />`.

To opt out of readme packing, set `<PackReadme>false</PackReadme>`. When `PackReadme=false`, NuGetizer also removes the readme item from `None`/`Content` so `PackNone=true` in packaging projects does not accidentally pack it anyway.

### Markdown includes & GitHub relative URLs (`Readme` package)

NuGetizer depends on and ships with the [Readme](https://www.nuget.org/packages/Readme) package (`devlooped/readme`), so pack-time readme processing works out of the box when you install `NuGetizer`:

- **Section and file includes**: reuse sections from your repository root `readme.md` or shared partials without duplicating text:

```markdown
This is the package readme.

<!-- include ../../../readme.md#usage -->

<!-- include ../../../footer.md -->
```

In the source file, wrap reusable sections with matching markers:

```markdown
<!-- #usage -->
## Usage
...
<!-- #usage -->
```

Nested includes and remote URL includes (`<!-- include https://... -->`) are resolved automatically during pack. If an include target is missing, pack logs a warning and preserves the marker without failing the build.

- **Relative link and image expansion**: when `RepositoryUrl` and `RepositoryCommit` are populated (for example via SourceLink), relative markdown links (`[license](license.txt)`) and images (`![logo](img/logo.png)`) in your package readme are automatically expanded to commit-pinned raw/blob URLs so they render properly on nuget.org.
- **Replacement tokens inside readmes**: `$id$`, `$version$`, `$product$`, and other tokens are resolved by the `Readme` package on the packed `readme.md`.

## Package Icon inference

Set `<PackageIcon>icon.png</PackageIcon>` (or a relative subpath such as `<PackageIcon>assets\icon.png</PackageIcon>`):

- NuGetizer automatically locates the matching file in `<None>`, `<Content>`, linked items (`Link="assets\icon.png"`), or on disk and packs it at the matching `PackagePath`.
- If the icon was declared as `<Content>`, NuGetizer automatically rewrites its metadata (`PackFolder="None"`, `BuildAction="None"`) so the icon is packed at the root/relative icon path and never leaks into `contentFiles/`.

## Replacement tokens (`PackageReplacementToken`)

NuGetizer supports all standard [NuGet replacement tokens](https://learn.microsoft.com/en-us/nuget/reference/nuspec#replacement-tokens) plus custom MSBuild `@(PackageReplacementToken)` items.

Built-in tokens populated automatically by the `Pack` target:

| Token | Value |
| --- | --- |
| `$id$` | `$(PackageId)` |
| `$version$` | `$(PackageVersion)` |
| `$authors$` | `$(Authors)` (when non-empty) |
| `$title$` | `$(Title)` (when non-empty) |
| `$description$` | `$(Description)` (when non-empty) |
| `$copyright$` | `$(Copyright)` (when non-empty) |
| `$configuration$` | `$(Configuration)` |
| `$product$` | `$(Product)` (when non-empty) |

Tokens are matched case-insensitively across `Title`, `Description`, `Summary`, `Copyright`, `PackageReleaseNotes`, and any file specified via `PackageLicenseFile` (for example `OSMFEULA.txt` or `license.txt` containing `$product$` or `$id$`).

Define additional custom tokens using `<PackageReplacementToken>`:

```xml
<ItemGroup>
  <PackageReplacementToken Include="Company" Value="$(Company)" />
  <PackageReplacementToken Include="DocsUrl" Value="https://www.devlooped.com/$(PackageId)" />
</ItemGroup>
```

## Multi-line XML whitespace cleanup

Writing readable multi-line metadata in `.csproj` files normally introduces unwanted leading indentation into `.nuspec` and nuget.org:

```xml
<Description>
  First paragraph that wraps across
  two lines in the project file.

  Second paragraph preserved.
</Description>
```

`CreatePackage` automatically applies `TrimIndent()` to `Title`, `Description`, `Summary`, and `PackageReleaseNotes`: it strips common leading indentation, joins single line wraps within a paragraph with spaces, and preserves blank-line paragraph breaks.
