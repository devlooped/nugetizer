---
name: nugetizer
description: Use when configuring or debugging NuGetizer package contents, file paths, project references, dependencies, or bundled agent skills in MSBuild projects.
---

# Pack with NuGetizer

1. Inspect the project and its Directory.Build.props and Directory.Build.targets.
   Check PackageId, IsPackable, target frameworks, and the NuGetizer reference.
   Referenced projects that contribute contents also need NuGetizer.
2. Preview the package with `nugetize` if installed, or run
   `dotnet msbuild -restore -target:GetPackageContents -getItem:_PackageContent`
   for a single target framework. Inspect PackagePath and the source item.
3. Prefer the smallest change that gives the desired package layout.
   - Start with inference. A library's build output goes under lib per target framework.
     Set PackBuildOutput to false for a package that only distributes files.
   - Use `<None Update="docs/**/*" Pack="true" />` for existing SDK items.
     Use `<PackageFile Include="../docs/**/*" PackagePath="docs/" />`
     for external files. A trailing slash preserves the recursive wildcard path.
   - Use PackFolder for a conventional folder and TargetPath for the relative path.
     Use PackagePath for a complete package path, including any framework segment.
   - For a packaging project, inspect each ProjectReference. A packable project
     normally contributes a dependency. A non-packable project contributes files.
     PrivateAssets="all" can bundle outputs. Check the resulting files before
     changing dependency settings. PackDependencies=false affects all dependencies.
   - Place distributable skills in skills/<name>/SKILL.md alongside the project.
     For a shared skill, use `<PackageSkill Include="../skills/example/SKILL.md" />`.
     Check the YAML name against the directory and provide a description.
4. Run `dotnet pack` on the packaging project. Inspect the .nupkg as a ZIP
   and check the .nuspec dependency groups, framework folders, and file paths.
   For duplicates, identify both source items and exclude the unintended one
   with Pack="false".
