![Icon](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/nugetizer-32.png) nugetizer
============

Simple, flexible, intuitive and powerful NuGet packaging.

Read the full documentation at [www.devlooped.com/nugetizer](https://www.devlooped.com/nugetizer/).

[![Version](https://img.shields.io/nuget/vpre/NuGetizer.svg?color=royalblue)](https://www.nuget.org/packages/NuGetizer) 
[![Downloads](https://img.shields.io/nuget/dt/NuGetizer?color=darkmagenta)](https://www.nuget.org/packages/NuGetizer) 
[![EULA](https://img.shields.io/badge/EULA-OSMF-blue?labelColor=black&color=C9FF30)](osmfeula.txt)
[![OSS](https://img.shields.io/github/license/devlooped/oss.svg?color=blue)](license.txt) 

# Why

The .NET SDK has built-in support for packing. The design of its targets, property 
and item names it not very consistent, however. When packing non-trivial solutions 
with multiple projects, it's quite hard to actually get it to pack exactly the 
way you want it to.

An [alternative clean and clear design](https://github.com/NuGet/Home/wiki/NuGetizer-3000) 
was proposed and I got to implement the initial spec, but it never got traction 
with the NuGet team.

# How

You *must* install the [NuGetizer](https://nuget.org/packages/nugetizer) package on all 
projects that are directly or indirectly being packed, since NuGetizer relies heavily on 
MSBuild to provide discovery of contributed package content from projects and their 
project references.

Package Manager:
```
Install-Package NuGetizer
```

CLI:
```
dotnet add package NuGetizer
```

MSBuild:
```
<PackageReference Include="NuGetizer" Version="..." />
```

You don't need to set `PrivateAssets=all` for NuGetizer: it will automatically 
exclude itself from your packed dependencies. 

# What

With the learnings from years of building and shipping packages of different 
levels of complexity, as well as significant use of the SDK Pack functionality 
and its various extension points, NuGetizer takes a fresh look and exposes a 
clean set of primitives so that you never have to create `.nuspec` files again.

All the [built-in properties](https://docs.microsoft.com/en-us/nuget/reference/msbuild-targets#pack-target) 
are supported.

A key difference is that adding arbitrary content to the package is supported 
with the first-class `PackageFile` item for absolute control of the package 
contents.

```xml
<ItemGroup>
    <PackageFile Include=".." PackagePath="..." />
</ItemGroup>
```

Another key design choice is that any package content inference should be trivial 
to turn off wholesale in case the heuristics don't do exactly what you need. Just set 
`EnablePackInference=false` and you will only get explicit `PackageFile` items 
in your package. This gives you ultimate control without having to understand any of the inference rules explained below. 

All [inference rules are laid out in a single .targets](src/NuGetizer.Tasks/NuGetizer.Inference.targets) file that's easy to inspect them to learn more, and the file is not imported at all when `EnablePackInference=false`.

<!-- include https://github.com/devlooped/.github/raw/main/osmf.md -->
## Open Source Maintenance Fee

To ensure the long-term sustainability of this project, users of this package who generate 
revenue must pay an [Open Source Maintenance Fee](https://opensourcemaintenancefee.org). 
While the source code is freely available under the terms of the [License](license.txt), 
this package and other aspects of the project require [adherence to the Maintenance Fee](osmfeula.txt).

To pay the Maintenance Fee, [become a Sponsor](https://github.com/sponsors/devlooped) at the proper 
OSMF tier. A single fee covers all of [Devlooped packages](https://www.nuget.org/profiles/Devlooped).

<!-- https://github.com/devlooped/.github/raw/main/osmf.md -->

## Package Readme

Since the introduction of [package readme on nuget.org](https://docs.microsoft.com/en-us/nuget/nuget-org/package-readme-on-nuget-org), 
more and more packages are leveraging this feature to make a package more discoverable and user friendly. One common 
need that arises is reusing existing documentation content that exists elsewhere in the project repository, such as 
on the root readme for the project (which typically contains additional information beyond user facing documentation, 
such as how to clone, build and contribute to the repository). In order to maximize reuse for these documentation files, 
NuGetizer supports includes in the package readme, such as:

```exclude
This is the package readme.
<!-- include ../../../readme.md#usage -->

<!-- include ../../../footer.md -->
```

This readme includes a specific section of the repository root readme (via `#usage`), which is defined as follows:

```
# Project Foo
This is a general section on cloning, contributing, CI badges, etc.

<!-- #usage -->
# Usage
Here we explain our awesome API...
<!-- #usage -->
...
```

By defining both starting and closing `#usage` markup, the package readme can include a specific section. 
The footer, by contrast, is included wholesale. 

When the `.nupkg` is created, these includes are resolved automatically so you keep content duplication to a 
minimum. Nested includes are also supported (i.e. `footer.md` might in turn include a `sponsors.md` file or 
a fragment of it).

## Agent skills

Place `skills/my-library/SKILL.md` next to your project file and run `dotnet pack`.
NuGetizer includes the [agent skill](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/)
under `skills/my-library/` at the package root, alongside its scripts, references and other supporting files.
Start the file with YAML front matter like this.

```markdown
---
name: my-library
description: Use when configuring MyLibrary for an ASP.NET Core project.
---

Call AddMyLibrary on the service collection before building the app.
```

Only immediate subdirectories containing `SKILL.md` qualify. The name must match the directory
and the description must be nonempty. Review the directory before publishing. NuGetizer skips
dotfiles, dot directories, symbolic links within a skill and `bin` and `obj` subdirectories.
Use `<None Update="skills/my-library/draft.md" Pack="false" />` to exclude a project file.

Set `PackageSkillsDirectory` to discover skills under another root. To publish only selected
skills, disable discovery and point each `PackageSkill` at a manifest or its directory.

```xml
<PropertyGroup>
  <PackSkills>false</PackSkills>
</PropertyGroup>
<ItemGroup>
  <PackageSkill Include="../../.github/skills/my-library/SKILL.md" />
  <PackageSkill Include="../../shared/skills/my-library-testing" />
</ItemGroup>
```

## Replacement Tokens

NuGetizer supports all the [replacement tokens](https://learn.microsoft.com/en-us/nuget/reference/nuspec#replacement-tokens) 
provided by NuGet, such as `$id$`, `$version$`, `$author$` and so on. Replacements are applied to license 
file, readme file (post-inclusions, if any) and string-based properties such as description, title and summary. 

Morever, this replacement mechanism is extensible via MSBuild items `@(PackageReplacementToken)`, for example:

```xml
<ItemGroup>
  <PackageReplacementToken Include="Company" Value="$(Company)" />
</ItemGroup>
```

The newly added token can be used (case-insensitively) in your license file or readme file as `$company$`.

## dotnet-nugetize

Carefully tweaking your packages until they look exactly the way you want them should not be a tedious and slow process. Even requiring your project to be built between changes can be costly and reduce the speed at which you can iterate on the packaging aspects of the project. Also, generating the final `.nupkg`, opening it in a tool and inspecting its content, is also not ideal for rapid iteration.

For this reason, NuGetizer provides a dotnet global tool to make this process straightforward and quick. Installation is just like for any other dotnet tool:

```
> dotnet tool install -g dotnet-nugetize
```

After installation, you can just run `nugetize` from the project directory to quickly get a report of the package that would be generated. This is done in the fastest possible way without compromising your customizations to the build process. They way this is achieved is by a combination of a simulated [design-time build](https://github.com/dotnet/project-system/blob/master/docs/design-time-builds.md) that skips the compiler invocation and avoids the output file copying entirely, and built-in support in NuGetizer to emit the entire contents of the package as MSBuild items with full metadata, that the tool can use to render an accurate report that contains exactly the same information that would be used to emit the final `.nupkg` without actually generating it.

Here's a sample output screenshot:

![nugetize screenshot](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/dotnet-nugetize.png)

## Inner Devloop

Authoring, testing and iterating on your nuget packages should be easy and straightforward. NuGetizer makes it trivial to consume your locally-built packages from a sample test project to exercise its features, by automatically performing the following cleanups whenever you build a new version of a package:

   a. Clean previous versions of the same package in the package output path
   b. Clean NuGet cache folder for the package id (i.e. *%userprofile%\.nuget\packages\mypackage*)
   c. Clean the NuGet HTTP cache: this avoids a subsequent restore from a consuming project from getting a cached older version, in case you build locally the same version number that was previously restored.

This means that to iterate quickly, these are the only needed steps:

  1. Build/Pack a new version
  2. Run Restore/Build on the sample project


To make the process smoother, consider the following tweaks:

  * Use single `PackageOutputPath`: if you create multiple packages, it's helpful to place them all in a single output directory. This can be achieved easily by adding the property to a `Directory.Build.props` file and place it at your repository root (or your `src` folder).:

    ```xml
    <PackageOutputPath Condition="'$(PackageOutputPath)' == ''">$(MSBuildThisFileDirectory)..\bin</PackageOutputPath>
    ```

  * Use `<RestoreSources>` in your consuming/test projects: this allows you to point to that common folder and even do it selectively only if the folder exists (i.e. use local packages if you just built them, use regular feed otherwise). You can place this too in a `Directory.Build.props` for all your consuming sample/test projects to use:

    ```xml
    <RestoreSources>https://api.nuget.org/v3/index.json;$(RestoreSources)</RestoreSources>
    <RestoreSources Condition="Exists('$(MSBuildThisFileDirectory)..\..\bin\')">
      $([System.IO.Path]::GetFullPath('$(MSBuildThisFileDirectory)..\..\bin'));$(RestoreSources)
    </RestoreSources>
    ```

## Package Contents Inference

Package content inference provides some built-in heuristics for common scenarios so you 
don't have to customize the project much and can instead let the rules build up the contents 
of your package by interpreting your existing project elements. It works by transforming various built-in 
items into corresponding `PackageFile` items, much as if you had added them by hand.

For example, if you create a `readme.md` file alongside the project, it will (by default) be 
automatically included in the package and set as the `Readme` metadata. Likewise, if you provide 
the `$(PackageReadmeFile)` property pointing to a different filename (say, `readme.txt`), it will 
also be automatically added to the package, without you having to add an explicit `PackageFile` or 
update the item with `<None Update='readme.txt' Pack='true' />` so it packs properly. 

> NOTE: package readme inference can be turned off with the `PackReadme=false` project property.

Inference can be turned off for specific items by just adding `Pack="false"` 
item metadata. It can also be turned off by default for all items of a given type with an item definition group:

```xml
<ItemDefinitionGroup>
  <PackageReference>
    <Pack>false</Pack>
  </PackageReference>
</ItemDefinitionGroup>
```

The basic item metadata that drive pack inference are:

1. **Pack**: *true*/*false*, determines whether inference applies to the item at all.
2. **PackagePath**: final path within the package. Can be a directory path ending in `\` and in that case the item's *RelativeDir*, *Filename* and *Extension* will be appended automatically. Linked files are also supported automatically.

If the item does **not** provide a *PackagePath*, and *Pack* is not *false*, the inference targets wil try to determine the right value, based on the following additional metadata:

  * **PackFolder**: typically one of the [built-in package folders](https://github.com/NuGet/NuGet.Client/blob/dev/src/NuGet.Core/NuGet.Packaging/PackagingConstants.cs#L19), such as *build*, *lib*, etc.
  * **FrameworkSpecific**: *true*/*false*, determines whether the project's target framework is used when building the final *PackagePath*.
  * **TargetPath**: optional PackFolder-relative path for the item. If not provided, the relative path of the item in the project (or its *Link* metadata) is used.


When an item specifies *FrameworkSpecific=true*, the project's target framework is added to the final package path, such as `lib\netstandard2.0\My.dll`. Since the package folder itself typically determines whether it contains framework-specific files or not, the *FrameworkSpecific* value has sensible defaults so you don't have to specify it unless you want to override it. The [default values from NuGetizer.props](src/NuGetizer.Tasks/NuGetizer.props) are:

| PackFolder       | FrameworkSpecific |
|------------------|-------------------|
| content (*)      | true              |
| lib              | true              |
| ref              | true              |
| dependency (**)  | true              |
| frameworkReference (**) | true       |
| build            | false             |
| all others (***) | false             |

\* Since the plain *content* folder [is deprecated as of NuGet v3+](https://docs.nuget.org/ndocs/schema/nuspec#using-the-contentfiles-element-for-content-files), we use *content* to mean *contentFiles* throughout the docs, targets and implementation. They are interchangeable in NuGetizer and always mean the latter.

\** *dependency* and *frameworkReference* are pseudo folders containing the package references and framework (`<Reference ...`) references.

\*** tool(s), native, runtime(s), analyzer(s), source/src, any custom folder.

The `PackFolder` property (at the project level) determines the *PackFolder* metadata value for the build outputs of the project (and its xml docs, pdb and other related files like satellite assemblies). It defaults to `lib`.

For files that end up mapping to *content*, you can also specify *BuildAction*, *CopyToOutput* and *Flatten* item metadata, [as supported by NuGet v4+](https://docs.nuget.org/ndocs/schema/nuspec#using-the-contentfiles-element-for-content-files). In addition to those, NuGetizer also supports *CodeLanguage* and *TargetFramework* to [control the subfolders](https://docs.microsoft.com/en-us/nuget/reference/nuspec#package-folder-structure) too.

Since it wouldn't be much fun having to annotate everything with either *PackFolder* or *PackagePath* (and also the additional *content* file metadata as needed), most common item types have sensible defaults too, defined in [NuGetizer.Inference.targets](src/NuGetizer.Tasks/NuGetizer.Inference.targets). 

| ItemType        | Default Metadata  |
|------------------|-------------------|
| Content<br/>EmbeddedResource<br/>ApplicationDefinition<br/>Page<br/>Resource<br/>SplashScreen<br/>DesignData<br/>DesignDataWithDesignTimeCreatableTypes<br/>CodeAnalysisDictionary<br/>AndroidAsset<br/>AndroidResource<br/>BundleResource | PackFolder="content" <br/>BuildAction="[*ItemType*]" |
| None             | PackFolder="" <br/>BuildAction="None"         |
| Compile          | PackFolder="content" <br/>BuildAction="Compile"<br/>CodeLanguage="$(DefaultLanguageSourceExtension)"                |

`None` is sort of special in that the package folder is root of the package by default.

Whether items are packed by default or not is controlled by properties named after the item type (such as `PackEmbeddedResource`, `PackNone` and so on). Except for the ones below, they all default to *false* (or more precisely, empty, so, not *true*).

| Property        | Default Value |
|-----------------|---------------|
| PackBuildOutput | true |
| PackReadme      | true |
| PackSkills      | true |
| PackSymbols     | true if PackBuildOutput=true (*) |
| PackSatelliteDlls | true if PackBuildOutput=true (**) |
| PackRefAssembly | true if PackBuildOutput=true and ProduceReferenceAssembly=true (***) |
| PackDependencies| empty (****) |
| PackFrameworkReferences | true if PackFolder=lib, false if PackDependencies=false |
| PackProjectReferences | true |



\* Back in the day, PDBs were Windows-only and fat files. Nowadays, portable PDBs 
   (the new default) are lightweight and can even be embedded. Combined with [SourceLink](https://github.com/dotnet/sourcelink), including them in the package (either standalone or embeded) provides the best experience for your users, so it's the default.

\** Satellite resources can come from the main project or from dependencies, if those PackageReferences 
    have `PrivateAssets=all`.

\*** When [ProduceReferenceAssembly](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/output#producereferenceassembly) is enabled, the reference assembly is automatically included in the `ref/[tfm]` folder alongside the implementation in `lib/[tfm]`.

\**** In some scenarios, you might want to turn off packing behavior for all PackageReference and FrameworkReferences alike. Setting PackDependencies=false achieves that.


The various supported item inference are surfaced as `<PackInference Include="Compile;Content;None;..." />` items, which are ultimately evaluated together with the metadata for the individual items. These make the package inference candidates. You can also provide an exclude expression for that evaluation so that certain items are excluded by default, even if every other item of the same type is included. For example, to pack all `Content` items, except those in the `docs` folder, you can simply update the inference item like so:

```xml
<ItemGroup>
  <PackInference Update="Content" PackExclude="docs/**/*.*" />
</ItemGroup>
```

Of course you could have achieved a similar effect by updating the Content items themselves too instead:

```xml
<ItemGroup>
  <Content Update="docs/**/*.*" Pack="false" />
</ItemGroup>
```

By default (see [NuGetizer.Inference.props](src/NuGetizer.Tasks/NuGetizer.Inference.props)), `Compile` has the following exclude expression, so generated intermediate compile files aren't packed:

```xml
<ItemGroup>
  <PackInference Include="Compile"
                 PackExclude="$(IntermediateOutputPath)/**/*$(DefaultLanguageSourceExtension)" />
</ItemGroup>
```


### CopyToOutputDirectory

There is a common metadata item that's used quite frequently: *CopyToOutputDirectory*, which is typically set to *PreserveNewest* to change it from its default behavior (when empty or set to *Never*).

> NOTE: if you're using *Always*, you're likely ruining your build performance for no reason.

When copying items to the output directory, you're implicitly saying that those items are needed in order to run/execute the built output. For example, if you have build targets/props in a build-only project (i.e. the one that builds the tasks), then those files are needed alongside the built output when packaging.

Given this common scenario, NuGetizer changes the default `PackFolder` metadata for packable items (i.e. those with explicit `Pack=true` metadata or defaulted to *true*, such as `Content` items) to match the `PackFolder` property defined for the project's built output, whenever `CopyToOutputDirectory` is not empty or *Never*.

Like other default inference behaviors, you can always opt out of it by specifying an explicit `PackFolder` item metadata.

In addition, the resulting `PackageFile` items for these items point to the location in the project's output folder, rather than the source location. This makes it easier to have custom behavior that might modify the item after copying to the output directory.

### PackageReference

Package references are turned into package dependencies by default (essentially converting `<PackageReference>` to `<PackageFile ... PackFolder="Dependency">`), unless `PackDependencies` property is `false`. If the package reference specifies `PrivateAssets="all"`, however, it's not added as a dependency. Instead, in that case, all the files contributed to the compilation (more precisely: all copy-local runtime dependencies) are placed in the same `PackFolder` as the project's build output (if packable, depending on `PackBuildOutput` property).

Build-only dependencies that don't contribute assemblies to the output (i.e. analyzers or things like [GitInfo](https://github.com/devlooped/GitInfo) or [ThisAssembly](https://github.com/devlooped/ThisAssembly) won't cause any extra items.

This even works transitively, so if you use *PrivateAssets=all* on package reference *A*, which in turn has a package dependency on *B* and *B* in turn depends on *C*, all of *A*, *B* and *C* assets will be packed. You can opt out of the transitive packing with `PackTransitive=false` metadata on the `PackageReference`. Packages marked as [development dependencies](https://learn.microsoft.com/en-us/nuget/reference/nuspec#developmentdependency) (such as analyzers and source generators) are always excluded from transitive packing, along with their own dependencies.

As usual, you can change this default behavior by using `Pack=false` metadata.

You can also control precisely what assets are surfaced from your dependencies, by 
using `PackInclude` and `PackExclude` metadata on the `PackageReference`. This will 
result in the corresponding `include`/`exclude` attributes as documented in the 
[nuspec reference](https://learn.microsoft.com/en-us/nuget/reference/nuspec#dependencies-element). If not defined, both are defaulted to the package 
reference `IncludeAssets` and `ExcludeAssets` metadata.

### ProjectReference

Unlike SDK Pack that [considers project references as package references by default](https://docs.microsoft.com/en-us/nuget/reference/msbuild-targets#project-to-project-references), NuGetizer has an explicit contract between projects: the `GetPackageContents` target. This target is invoked when packing project references, and it returns whatever the referenced project exposes as package contents (including the inference rules above). If the project is *packable* (that is, it produces a package, denoted by the presence of a `PackageId` property or `IsPackable=true`, for compatibility with SDK Pack), it will be packed as a dependency/package reference instead.

This means that by default, things Just Work: if you reference a library with no `PackageId`, it becomes part of whatever output your main project produces (analyzer, tools, plain lib). The moment you decide you want to make it a package on its own, you add the required metadata properties to that project and it automatically becomes a dependency instead.

This works flawlessly even when multi-targeting: if the main (packable) project multitargets `net472;netcoreapp3.1`, say, and it references a `netstandard2.0` (non-packable) library, the package contents will be:

```
  /lib/
    net472/
      library.dll
      library.pdb
      sample.dll
      sample.pdb
    netcoreapp3.1/
      library.dll
      library.pdb
      sample.dll
      sample.pdb
```

If the packaging metadata is added to the library, it automatically turns to:

```
Package: Sample.1.0.0.nupkg
         ...\Sample.nuspec
    Authors                 : sample
    Description             : Sample
    Version                 : 1.0.0
  Dependencies:
    net472
      Library, 1.0.0
    netcoreapp3.1
      Library, 1.0.0
  Contents:
    /lib/
      net472/
        sample.dll
        sample.pdb
      netcoreapp3.1/
        sample.dll
        sample.pdb
```

If you need to tweak target folder of a referenced project, you can also do so 
via the `PackFolder` attribute on the `ProjectReference` itself:

```xml
   <ProjectReference Include="..\MyDesktopLibrary\MyDesktopLibrary.csproj" 
                     PackFolder="lib\net6.0\SpecificFolder" />
```

> NOTE: this is a convenience shortcut since you can already pass additional project 
> properties for project references using the built-in 
> [`AdditionalProperties` attribute](https://docs.microsoft.com/en-us/visualstudio/msbuild/msbuild-task?view=vs-2019#pass-properties-to-projects).

Finally, you can focedly turn a project reference build output into a private asset even if it defines a `PackageId` by adding `PrivateAssets=all`. This is very useful for build and analyzer packages, which typically reference the main library project too, but need its output as private, since neither can use dependencies at run-time.

Getting the package contents of a referenced project reuses the project instance a normal build built, 
since NuGetizer calls it with the same global properties (`Configuration`, `Platform` and `TargetFramework`). 
Only a `PackFolder` override or `PrivateAssets=all` adds properties, and only to get the contents: they never 
reach the build of the reference's own references, so a parallel build never compiles a project twice.

## Packaging Projects

Typically, when creating a package involves more than one project (i.e. main library, some 
build tasks + targets, some other runtime tools), you will want to create a separate packaging 
project that is *not* a typical class library. For that purpose, you can create an `.msbuildproj` 
which has built-in support in Visual Studio. It can use the `Microsoft.Build.NoTargets` SDK as follows:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Project Sdk="Microsoft.Build.NoTargets/3.7.0">
  <PropertyGroup>
    <PackageId>MyPackage</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
</Project>
```

> NOTE: the requirement of a `TargetFramework` comes from the underlying SDK and the .NET SDK 
targets themselves, but this kind of project will not build any output. Running the `nugetize` 
on this project (after a `dotnet restore`) would render:

![nugetize authoring screenshot](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/nugetize-authoring-1.png)

If you add a project reference to a build tasks project like the following:

```xml
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackFolder>buildTransitive</PackFolder>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include='Microsoft.Build.Tasks.Core' Version='16.6.0' />
  </ItemGroup>
</Project>
```

> NOTE: this project would contain MSBuild tasks, and likely a [PackageId].targets alongside so that 
it's automatically imported in consuming projects. 

The packaging project would now look as follows:

```xml
<Project Sdk='Microsoft.Build.NoTargets/3.7.0'>
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackageId>MyPackage</PackageId>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include='..\Tasks\Tasks.csproj' />
  </ItemGroup>
</Project>
```

And `nugetize` would show the following package structure:

![nugetize authoring screenshot](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/nugetize-authoring-2.png)

Note that the targets file was automatically added to the package as expected. Packaging projects 
can reference other packaging projects in turn for complex packing scenarios too.

If the packaging project references both a build-targeting project (such as the one above) and 
also a regular library project, the package contents becomes the aggregation of the contents 
contributed by each referenced project automatically. For example, if you add a project reference 
from the packaging project to the following class library project:

```xml
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net6.0</TargetFrameworks>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include='System.Text.Json' Version='6.0.0' />
  </ItemGroup>
</Project>
```

The content would now be:

![nugetize authoring screenshot](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/nugetize-authoring-3.png)

You can also add a reference to a CLI *tools* program like the following:

```xml

<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFramework>net6.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <PackFolder>tools</PackFolder>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include='System.CommandLine' Version='2.0.0-beta3.22114.1' />
  </ItemGroup>
</Project>
```

![nugetize authoring screenshot](https://raw.githubusercontent.com/devlooped/nugetizer/main/img/nugetize-authoring-4.png)

As you can see, it's quite trivial to build fairly complex packages using very intuitive defaults and 
content inference. 

## Advanced Features

This section contains miscellaneous useful features that are typically used in advanced scenarios and 
are not necessarily mainstream.

### PackAsPublish for CLI tools

When a project's output type is `Exe` and it's not set to `PackAsTool=true` (used specifically for .NET tools), 
it will default to be use the `Publish` output for packing. This is typically what you want for a CLI 
project, since dependencies are included in the publish directory automatically without having to annotate 
any references with `PrivateAssets=all`.

This can be turned off by setting `PackAsPublish=false` on the project, which will cause the project 
to be packed as a regular class library, with the dependencies inference rules applied (such as 
`PrivateAssets=all` for package reference and `CopyLocal=true` for references).

When packing as publish, the output won't be framework-specific by default, and will just contribute 
the published contents to the specified `PackFolder`.

### Dynamically Extending Package Contents

If you need to calculate additional items to inject into the package dynamically, you can run a target 
before `GetPackageContents`, which is the target NuGetizer uses before packing to determine what needs 
to be included. At this point you can add arbitrary `<PackageFile ... PackagePath=... />` items laying 
out precisely what it is you want to inject into the .nupkg. For example:
    
```xml
<Target Name="AddPackageContents" BeforeTargets="GetPackageContents">
    <ItemGroup>
        <PackageFile Include="$(MSBuildProjectDirectory)\..\docs\**\*.md" PackagePath="docs\%(RelativeDir)%(Filename)%(Extension)" />
    </ItemGroup>
</Target>
```
    
This example will add all markdown files in a `docs` folder one level above the current project, and 
place them all under the `docs` folder in the `.nupkg`, preserving their original folder structure.
    
### Packing arbitrary files from referenced packages

If you want to pack files from referenced packages, you can simply add `PackageReference` attribute 
to `PackageFile`. Say we want to reuse the awesome icon from the 
[ThisAssembly](https://nuget.org/packages/ThisAssembly) package, we can just bring it in with:

```xml
<ItemGroup>
  <PackageFile Include="icon-128.png" PackagePath="icon.png" PackageReference="ThisAssembly" />
</ItemGroup>
```

The project will need to reference that package too, of course:

```xml
<ItemGroup>
  <PackageReference Include="ThisAssembly" Version="1.0.0" GeneratePathProperty="true" Pack="false" />
</ItemGroup>
```

Note that we had to add the `GeneratePathProperty` to the reference, so that the package-relative 
path `icon-128.png` can be properly resolved to the package install location. You can also set that 
metadata for all your `PackageReference`s automatically by adding the following to your `Directory.Build.props` 
(or .targets): 

```xml
  <ItemDefinitionGroup>
    <PackageReference>
      <!-- This enables referencing arbitrary files from any package by adding PackageReference="" to any packable item -->
      <GeneratePathProperty>true</GeneratePathProperty>
    </PackageReference>
```

Also note that in the scenario shown before, we don't want to pack the reference as a dependency (it's a build-only or development 
dependency package). That is, this feature does not require a package *dependency* for the referenced package content 
we're bringing in.

It even works for inferred content item types, such as `None`:

```xml
<ItemGroup>
  <None Include="icon-128.png" PackageReference="ThisAssembly" />
</ItemGroup>
```

### Skip Build during Pack

If you are building explicitly prior to running `Pack` (and you're not using 
`PackOnBuild=true`), you might want to optimize the process by skipping the 
automatic `Build` run that happens by default when you run `Pack` by setting 
`BuildOnPack=false`. Not building before `Pack` with `BuildOnPack=false` 
can cause the target run to fail since output files expected by the packaging 
might be missing (i.e. the primary output, content files, etc.).

This option is useful in combination with `BuildProjectReferences=false` when 
packing on CI, since at that point all that's run are the P2P protocol involving 
`GetPackageContents`.

### Package Validation

[Package validation](https://learn.microsoft.com/en-us/dotnet/fundamentals/package-validation/overview) 
is a new feature in .NET 6 that allows you to validate that your multi-targeting 
library packages offer consistent APIs across all targets. Since it's quite 
important to validate that your packages are consistent across all targets, 
NuGetizer turns this feature on by default for `Release` builds in multi-targeting 
projects (unlike the default which is strictly opt-in).

You can turn this off by setting the following property at the project level:

```xml
<PropertyGroup>
  <EnablePackageValidation>false</EnablePackageValidation>
</PropertyGroup>
```

### MSBuild Properties Reference

NuGetizer provides many MSBuild properties to control how packages are created. Here's a comprehensive reference:

#### Core Packing Control

| Property | Default | Description |
|----------|---------|-------------|
| **EnablePackInference** | `true` | Controls whether to automatically infer package contents from project items. Set to `false` to only include explicit `PackageFile` items. |
| **EnablePackCleanup** | `true` | Controls whether to cleanup package output folder and NuGet caches on pack. Only active outside of CI environments. |
| **PackProjectReferences** | `true` | Whether to include referenced projects' contents in the package. |
| **EmitPackage** | `true` | Whether to emit the final `.nupkg` file for packable projects. |
| **EmitNuspec** | `false` | Whether to emit the `.nuspec` file that's used to create the final package. |
| **PackageOutputPath** | `$(BaseOutputPath)` | Directory where the `.nupkg` will be saved. |

#### Build & Pack Workflow

| Property | Default | Description |
|----------|---------|-------------|
| **PackOnBuild** | `false` | Whether to automatically pack after building. Defaults to `true` for `Release` configuration builds. |
| **BuildOnPack** | `true` | Whether to build before packing. Set to `false` to skip building if you've already built separately. |

#### Content Selection

| Property | Default | Description |
|----------|---------|-------------|
| **PackBuildOutput** | `true` | Include build output (assemblies) in package. Set to `false` for packages that don't contain libraries (e.g., tools-only or build-only packages). |
| **PackReadme** | `true` | Automatically include and pack the readme file (`readme.md` by default, or the file specified by `PackageReadmeFile`). |
| **PackSkills** | `true` | Discover [agent skills](#agent-skills) automatically. Explicit `PackageSkill` items still apply when false. |
| **PackageSkillsDirectory** | `skills` | Directory containing one subdirectory per distributable skill. |
| **PackSymbols** | `true` | Include debug symbols (PDB files) in package when `PackBuildOutput=true`. |
| **PackSatelliteDlls** | `true` | Include satellite resource assemblies in package when `PackBuildOutput=true`. |
| **PackDependencies** | `true` | Include NuGet package dependencies in the package metadata. Set to `false` to exclude all dependencies. |
| **PackFrameworkReferences** | `true` | Include framework (`<Reference>`) references in package metadata. Defaults based on `PackFolder` setting. |

#### Source Control & Versioning

| Property | Default | Description |
|----------|---------|-------------|
| **UseShortSourceRevisionId** | `true` | Use 9-character short SHA instead of the full 40-character commit hash for the `SourceRevisionId`. When `true`, automatically shortens `$(SourceRevisionId)` to `$(SourceRevisionId.Substring(0, 9))` for the package's repository commit metadata and `AssemblyInformationalVersion` attribute. Set to `false` to use the full commit hash. |

#### Advanced Scenarios

| Property | Default | Description |
|----------|---------|-------------|
| **PackAsTool** | Auto-detected | Pack as a .NET CLI tool. Automatically set to `true` when `ToolCommandName` is specified. |
| **PackAsPublish** | Auto-detected | For `Exe` projects, pack the published output instead of build output. Automatically enabled for executables unless `PackAsTool=true`. Set to `false` to pack as a regular library. |

#### Item-Specific Packing

You can control packing for specific item types by setting `Pack[ItemType]` properties:

| Property | Default | Description |
|----------|---------|-------------|
| `PackNone` | `false` | Pack `<None>` items. |
| `PackContent` | `false` | Pack `<Content>` items (items with `CopyToOutputDirectory` are packed by default). |
| `PackCompile` | `false` | Pack `<Compile>` source files. |

All item types respect the `Pack="true"` or `Pack="false"` metadata to override the defaults.

#### SDK Pack Compatibility

For compatibility with the built-in SDK Pack, NuGetizer also recognizes these properties:

| NuGetizer Property | SDK Pack Equivalent |
|-------------------|---------------------|
| `PackBuildOutput` | `IncludeBuildOutput` |
| `PackSymbols` | `IncludeSymbols` |
| `PackContent` | `IncludeContentInPack` |
| `PackCompile` | `IncludeSource` |

## Dogfooding

[![CI Version](https://img.shields.io/endpoint?url=https://shields.kzu.app/vpre/nugetizer/main&label=nuget.ci&color=brightgreen)](https://pkg.kzu.app/index.json) 
[![CI Status](https://github.com/devlooped/nugetizer/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/devlooped/nugetizer/actions?query=branch%3Amain+workflow%3Abuild+)

We also produce CI packages from branches and pull requests so you can dogfood builds as quickly as they are produced. 

The CI feed is `https://pkg.kzu.app/index.json`. 

The versioning scheme for packages is:

- PR builds: *42.42.*`[RUN_ID]`*-pr*`[NUMBER]` (i.e. *42.42.1626-pr655*)
- Branch builds: *42.42.*`[RUN_ID]`*-*`[BRANCH]` (i.e. *42.42.1650-main*)

<!-- include https://github.com/devlooped/sponsors/raw/main/footer.md -->
# Sponsors 

<!-- sponsors.md -->
[![Clarius Org](https://avatars.githubusercontent.com/u/71888636?v=4&s=39 "Clarius Org")](https://github.com/clarius)
[![MFB Technologies, Inc.](https://avatars.githubusercontent.com/u/87181630?v=4&s=39 "MFB Technologies, Inc.")](https://github.com/MFB-Technologies-Inc)
[![SandRock](https://avatars.githubusercontent.com/u/321868?u=99e50a714276c43ae820632f1da88cb71632ec97&v=4&s=39 "SandRock")](https://github.com/sandrock)
[![DRIVE.NET, Inc.](https://avatars.githubusercontent.com/u/15047123?v=4&s=39 "DRIVE.NET, Inc.")](https://github.com/drivenet)
[![Keith Pickford](https://avatars.githubusercontent.com/u/16598898?u=64416b80caf7092a885f60bb31612270bffc9598&v=4&s=39 "Keith Pickford")](https://github.com/Keflon)
[![Thomas Bolon](https://avatars.githubusercontent.com/u/127185?u=7f50babfc888675e37feb80851a4e9708f573386&v=4&s=39 "Thomas Bolon")](https://github.com/tbolon)
[![Jacob Foshee](https://avatars.githubusercontent.com/u/480334?v=4&s=39 "Jacob Foshee")](https://github.com/jfoshee)
[![](https://avatars.githubusercontent.com/u/33566379?u=bf62e2b46435a267fa246a64537870fd2449410f&v=4&s=39 "")](https://github.com/Mrxx99)
[![Eric Johnson](https://avatars.githubusercontent.com/u/26369281?u=41b560c2bc493149b32d384b960e0948c78767ab&v=4&s=39 "Eric Johnson")](https://github.com/eajhnsn1)
[![Jonathan ](https://avatars.githubusercontent.com/u/5510103?u=98dcfbef3f32de629d30f1f418a095bf09e14891&v=4&s=39 "Jonathan ")](https://github.com/Jonathan-Hickey)
[![Ken Bonny](https://avatars.githubusercontent.com/u/6417376?u=569af445b6f387917029ffb5129e9cf9f6f68421&v=4&s=39 "Ken Bonny")](https://github.com/KenBonny)
[![Simon Cropp](https://avatars.githubusercontent.com/u/122666?v=4&s=39 "Simon Cropp")](https://github.com/SimonCropp)
[![agileworks-eu](https://avatars.githubusercontent.com/u/5989304?v=4&s=39 "agileworks-eu")](https://github.com/agileworks-eu)
[![Zheyu Shen](https://avatars.githubusercontent.com/u/4067473?v=4&s=39 "Zheyu Shen")](https://github.com/arsdragonfly)
[![Vezel](https://avatars.githubusercontent.com/u/87844133?v=4&s=39 "Vezel")](https://github.com/vezel-dev)
[![ChilliCream](https://avatars.githubusercontent.com/u/16239022?v=4&s=39 "ChilliCream")](https://github.com/ChilliCream)
[![4OTC](https://avatars.githubusercontent.com/u/68428092?v=4&s=39 "4OTC")](https://github.com/4OTC)
[![domischell](https://avatars.githubusercontent.com/u/66068846?u=0a5c5e2e7d90f15ea657bc660f175605935c5bea&v=4&s=39 "domischell")](https://github.com/DominicSchell)
[![Adrian Alonso](https://avatars.githubusercontent.com/u/2027083?u=129cf516d99f5cb2fd0f4a0787a069f3446b7522&v=4&s=39 "Adrian Alonso")](https://github.com/adalon)
[![torutek](https://avatars.githubusercontent.com/u/33917059?v=4&s=39 "torutek")](https://github.com/torutek)
[![Ryan McCaffery](https://avatars.githubusercontent.com/u/16667079?u=c0daa64bb5c1b572130e05ae2b6f609ecc912d4d&v=4&s=39 "Ryan McCaffery")](https://github.com/mccaffers)
[![Seika Logiciel](https://avatars.githubusercontent.com/u/2564602?v=4&s=39 "Seika Logiciel")](https://github.com/SeikaLogiciel)
[![Andrew Grant](https://avatars.githubusercontent.com/devlooped-user?s=39 "Andrew Grant")](https://github.com/wizardness)
[![eska-gmbh](https://avatars.githubusercontent.com/devlooped-team?s=39 "eska-gmbh")](https://github.com/eska-gmbh)
[![Geodata AS](https://avatars.githubusercontent.com/u/5946299?v=4&s=39 "Geodata AS")](https://github.com/geodata-no)
[![Schüco](https://avatars.githubusercontent.com/u/125355474?v=4&s=39 "Schüco")](https://github.com/schueco)
[![Vertica Open Source Fund](https://avatars.githubusercontent.com/u/359072813?v=4&s=39 "Vertica Open Source Fund")](https://github.com/Vertica-Open-Source-Fund)
[![codefortynine](https://avatars.githubusercontent.com/devlooped-team?s=39 "codefortynine")](https://github.com/codefortynine)


<!-- sponsors.md -->
[![Sponsor this project](https://avatars.githubusercontent.com/devlooped-sponsor?s=118 "Sponsor this project")](https://github.com/sponsors/devlooped)

[Learn more about GitHub Sponsors](https://github.com/sponsors)

<!-- https://github.com/devlooped/sponsors/raw/main/footer.md -->
