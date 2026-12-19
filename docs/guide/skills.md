---
title: "Agent skills"
---

# Agent skills

NuGetizer includes first-class support for packing [agent skills inside NuGet packages](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/) under `skills/<name>/SKILL.md`, with automatic manifest validation and duplicate protection.

## Convention-based discovery

Place one or more skill folders in a `skills/` directory alongside your project file (controlled by `$(PackageSkillsDirectory)`, which defaults to `skills`):

```text
MyLibrary/
├── MyLibrary.csproj
└── skills/
    └── my-library/
        ├── SKILL.md
        ├── references/
        │   └── api-patterns.md
        └── scripts/
            └── migrate.ps1
```

Start `SKILL.md` with YAML front matter containing `name` and `description`:

```markdown
---
name: my-library
description: Use when configuring MyLibrary for an ASP.NET Core project.
---

Call `AddMyLibrary()` on the service collection before building the app.
```

Run `dotnet pack` (or `nugetize`) and NuGetizer automatically places every supporting file under `skills/my-library/` at the package root — **framework-independent**, even in multi-targeted projects.

## Discovery rules & exclusions

`CollectPackageSkills` enforces clean skill bundles automatically:

- **Immediate subdirectories with `SKILL.md`**: only subdirectories containing a `SKILL.md` manifest are packed; loose files or folders in `skills/` without `SKILL.md` are ignored.
- **Hidden files, symlinks, and build artifacts skipped**: dotfiles (`.env`), dot directories (`.git`), symbolic links/reparse points inside a skill, and `bin`/`obj` subdirectories are never packed.
- **Per-file exclusions respected**: mark any file inside a skill directory with `Pack="false"` to exclude it (for example `<None Update="skills/my-library/draft.md" Pack="false" />`).
- **No duplicate copies**: NuGetizer removes matched skill files from inference candidates before evaluating `PackNone` and `Content` inference, so enabling `<PackNone>true</PackNone>` never packs a second copy under `skills/` or the original root directory.

## Custom root or explicit `<PackageSkill>` items

To discover skills from another folder, set `PackageSkillsDirectory`:

```xml
<PropertyGroup>
  <PackageSkillsDirectory>shared-skills</PackageSkillsDirectory>
</PropertyGroup>
```

To publish selected skills explicitly (for example from a shared `.github/skills/` folder in your repository) without auto-discovering `skills/`, set `<PackSkills>false</PackSkills>` and declare `<PackageSkill>` items pointing to either `SKILL.md` or its directory:

```xml
<PropertyGroup>
  <PackSkills>false</PackSkills>
</PropertyGroup>

<ItemGroup>
  <PackageSkill Include="../../.github/skills/my-library/SKILL.md" />
  <PackageSkill Include="../../shared/skills/my-library-testing" />
</ItemGroup>
```

Even with `<PackSkills>false</PackSkills>`, explicit `<PackageSkill>` items still run through full validation and packaging.

## Validation errors

NuGetizer validates every discovered or explicit skill manifest during build/pack using an internalized YAML parser:

| Code | Meaning | Fix |
| --- | --- | --- |
| `NG0015` | `PackageSkill` path is missing, does not point to `SKILL.md` (or a directory containing it), or uses a symbolic link | Point `PackageSkill` to an existing `SKILL.md` or its directory using regular files/directories |
| `NG0016` | Two skill sources resolve to the same `skills/<name>/` target | Rename one directory or exclude the duplicate source |
| `NG0017` | Missing, malformed, or incomplete YAML front matter (`---` header with non-empty `name` and `description`) | Add valid YAML front matter with both `name` and `description` |
| `NG0018` | YAML `name` field does not match the skill directory name | Ensure `name:` in `SKILL.md` matches its parent directory name exactly |

NuGetizer uses this feature itself: the `NuGetizer` NuGet package bundles its own [nugetizer skill](https://github.com/devlooped/nugetizer/blob/main/src/NuGetizer.Tasks/skills/nugetizer/SKILL.md) under `skills/nugetizer/SKILL.md`.
