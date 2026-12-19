---
title: Home
layout: simple
og_type: website
---

<section class="nugetizer-hero">
  <div>
    <p class="nugetizer-eyebrow">MSBuild NuGet packaging</p>
    <h1>Predictable NuGet packages without writing a .nuspec.</h1>
    <p class="lead">
      NuGetizer is a drop-in replacement for the .NET SDK built-in Pack. It turns every file,
      dependency, framework reference and manifest entry into uniform <code>PackageFile</code> items
      collected across projects via <code>GetPackageContents</code> — giving you clean defaults,
      complete MSBuild control, and instant package previews with <code>dotnet-nugetize</code>.
    </p>
    <div class="d-flex gap-3 mt-4 flex-wrap">
      <a href="{{site.basepath}}/guide/" class="btn btn-primary btn-lg"><i class="bi bi-compass" aria-hidden="true"></i> Get started</a>
      <a href="{{site.basepath}}/sdk-pack/" class="btn btn-outline-secondary btn-lg"><i class="bi bi-arrow-left-right" aria-hidden="true"></i> Compare with SDK Pack</a>
    </div>
  </div>
  <div class="nugetizer-run" aria-label="A nugetized project, the nugetize command, and the resulting package layout">
    <div class="nugetizer-run-program"><span class="nugetizer-run-label">Project</span><pre>&lt;Project Sdk="Microsoft.NET.Sdk"&gt;
  &lt;PropertyGroup&gt;
    &lt;TargetFramework&gt;net8.0&lt;/TargetFramework&gt;
    &lt;PackageId&gt;Quickstart&lt;/PackageId&gt;
  &lt;/PropertyGroup&gt;
  &lt;ItemGroup&gt;
    &lt;PackageReference Include="NuGetizer" Version="*" /&gt;
    &lt;ProjectReference Include="..\Core\Core.csproj" /&gt;
  &lt;/ItemGroup&gt;
&lt;/Project&gt;</pre></div>
    <div><span class="nugetizer-run-label">Preview</span><pre>dotnet tool install -g dotnet-nugetize
nugetize</pre></div>
    <div><span class="nugetizer-run-label">Package</span><pre>Quickstart.1.0.0.nupkg
├── readme.md              (auto-discovered + includes)
├── skills/quickstart/     (auto-discovered + validated)
└── lib/net8.0/
    ├── Quickstart.dll / .pdb / .xml
    └── Core.dll / .pdb    (non-packable reference bundled)</pre></div>
  </div>
</section>

<h2 class="nugetizer-section-title">Why NuGetizer</h2>
<p class="nugetizer-section-lead">
  Designed around consistent MSBuild conventions rather than ad-hoc target hooks, so simple libraries
  pack automatically and complex multi-project packages need zero <code>.nuspec</code> boilerplate.
</p>
<div class="nugetizer-cards">
  <a class="nugetizer-card" href="{{site.basepath}}/guide/inference/">
    <span class="nugetizer-card-title"><i class="bi bi-box-seam" aria-hidden="true"></i><span><code>PackageFile</code> &amp; inference</span></span>
    <span class="nugetizer-card-note">Everything in a package is a <code>PackageFile</code>. Keep full heuristics or set <code>EnablePackInference=false</code> for total manual control.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/guide/project-references/">
    <span class="nugetizer-card-title"><i class="bi bi-diagram-2" aria-hidden="true"></i>Smart project references</span>
    <span class="nugetizer-card-note">Non-packable references bundle into your package; packable references become dependencies. Safe for parallel builds.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/guide/packaging-projects/">
    <span class="nugetizer-card-title"><i class="bi bi-layers" aria-hidden="true"></i>Packaging projects</span>
    <span class="nugetizer-card-note">Combine multi-targeted libraries, Roslyn analyzers, MSBuild targets and CLI tools from one <code>NoTargets</code> <code>.msbuildproj</code>.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/guide/skills/">
    <span class="nugetizer-card-title"><i class="bi bi-stars" aria-hidden="true"></i>Agent skills &amp; readmes</span>
    <span class="nugetizer-card-note">Discover and validate <code>skills/&lt;name&gt;/SKILL.md</code> bundles, expand markdown includes, and apply replacement tokens.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/guide/cli-and-devloop/">
    <span class="nugetizer-card-title"><i class="bi bi-terminal" aria-hidden="true"></i><span><code>dotnet-nugetize</code> &amp; devloop</span></span>
    <span class="nugetizer-card-note">Preview package metadata, dependencies and contents in seconds without compiling, plus automatic local cache cleanup on pack.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/sdk-pack/">
    <span class="nugetizer-card-title"><i class="bi bi-arrow-left-right" aria-hidden="true"></i>SDK Pack compatible</span>
    <span class="nugetizer-card-note">Supports standard SDK Pack metadata and compatibility properties while eliminating <code>TargetsForTfmSpecificBuildOutput</code> hacks.</span>
  </a>
</div>

<h2 class="nugetizer-section-title">Common scenarios</h2>
<p class="nugetizer-section-lead">
  A few lines of standard MSBuild XML cover everything from a single library to multi-component smart packages.
</p>
<div class="nugetizer-samples">
  <ul class="nav nav-tabs" role="tablist">
    <li class="nav-item" role="presentation">
      <button class="nav-link active" id="sample-tab-lib" data-bs-toggle="tab" data-bs-target="#sample-lib" type="button" role="tab" aria-controls="sample-lib" aria-selected="true">Class Library</button>
    </li>
    <li class="nav-item" role="presentation">
      <button class="nav-link" id="sample-tab-build" data-bs-toggle="tab" data-bs-target="#sample-build" type="button" role="tab" aria-controls="sample-build" aria-selected="false">MSBuild Tasks</button>
    </li>
    <li class="nav-item" role="presentation">
      <button class="nav-link" id="sample-tab-smart" data-bs-toggle="tab" data-bs-target="#sample-smart" type="button" role="tab" aria-controls="sample-smart" aria-selected="false">Packaging Project</button>
    </li>
    <li class="nav-item" role="presentation">
      <button class="nav-link" id="sample-tab-skills" data-bs-toggle="tab" data-bs-target="#sample-skills" type="button" role="tab" aria-controls="sample-skills" aria-selected="false">Agent Skills</button>
    </li>
    <li class="nav-item" role="presentation">
      <button class="nav-link" id="sample-tab-source" data-bs-toggle="tab" data-bs-target="#sample-source" type="button" role="tab" aria-controls="sample-source" aria-selected="false">Source-Only</button>
    </li>
  </ul>
  <div class="tab-content">
    <div class="tab-pane show active" id="sample-lib" role="tabpanel" aria-labelledby="sample-tab-lib" tabindex="0">

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net8.0</TargetFrameworks>
    <PackageId>MyLibrary</PackageId>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <ProduceReferenceAssembly>true</ProduceReferenceAssembly>
    <PublishRepositoryUrl>true</PublishRepositoryUrl>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <PackageReference Include="System.Text.Json" Version="8.0.5" />
    <!-- Bundled into lib/<tfm>/ with its transitive graph -->
    <PackageReference Include="PolySharp" Version="1.15.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

</div>
    <div class="tab-pane" id="sample-build" role="tabpanel" aria-labelledby="sample-tab-build" tabindex="0">

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackageId>MyBuildTasks</PackageId>
    <!-- Places DLL/PDB and None items (.props/.targets) under buildTransitive/ -->
    <PackFolder>buildTransitive</PackFolder>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <!-- Microsoft.Build.* dependencies are automatically excluded from .nuspec -->
    <PackageReference Include="Microsoft.Build.Tasks.Core" Version="17.10.46" />
    <PackageReference Include="Scriban" Version="5.12.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

</div>
    <div class="tab-pane" id="sample-smart" role="tabpanel" aria-labelledby="sample-tab-smart" tabindex="0">

```xml
<Project Sdk="Microsoft.Build.NoTargets/3.7.0">
  <PropertyGroup>
    <PackageId>MySmartPackage</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <ProjectReference Include="..\Lib\MyLib.csproj" />
    <ProjectReference Include="..\Analyzer\MyAnalyzers.csproj" PackFolder="analyzers/dotnet/cs" />
    <ProjectReference Include="..\Tasks\MyTasks.csproj" PackFolder="buildTransitive" />
    <ProjectReference Include="..\Tool\MyCli.csproj" PackFolder="tools" />
  </ItemGroup>
</Project>
```

</div>
    <div class="tab-pane" id="sample-skills" role="tabpanel" aria-labelledby="sample-tab-skills" tabindex="0">

```xml
<!-- Place skills/my-library/SKILL.md (+ references/, scripts/) next to the project -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <PackageId>MyLibrary</PackageId>
    <!-- Optional: point to a shared skill outside skills/ -->
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
    <PackageSkill Include="..\..\shared\skills\my-library-testing" />
    <None Update="skills\my-library\draft.md" Pack="false" />
  </ItemGroup>
</Project>
```

</div>
    <div class="tab-pane" id="sample-source" role="tabpanel" aria-labelledby="sample-tab-source" tabindex="0">

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackageId>MySourcePackage</PackageId>
    <PackBuildOutput>false</PackBuildOutput>
    <PackCompile>true</PackCompile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NuGetizer" Version="*" />
  </ItemGroup>
</Project>
```

</div>
  </div>
</div>

<h2 class="nugetizer-section-title">Explore the documentation</h2>
<p class="nugetizer-section-lead">
  Start with the step-by-step guide, check how NuGetizer compares with built-in SDK Pack,
  or look up every property, item metadata and error code in the reference.
</p>
<div class="nugetizer-cards">
  <a class="nugetizer-card" href="{{site.basepath}}/guide/">
    <span class="nugetizer-card-title"><i class="bi bi-compass" aria-hidden="true"></i>Guide</span>
    <span class="nugetizer-card-note">Installation, content inference, project references, packaging projects, skills, readmes and <code>nugetize</code>.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/sdk-pack/">
    <span class="nugetizer-card-title"><i class="bi bi-arrow-left-right" aria-hidden="true"></i>SDK Pack Comparison</span>
    <span class="nugetizer-card-note">Feature-by-feature comparison, compatibility property mapping, intentional differences and migration steps.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/reference/">
    <span class="nugetizer-card-title"><i class="bi bi-sliders" aria-hidden="true"></i>MSBuild Reference</span>
    <span class="nugetizer-card-note">Every property, item type, metadata key, <code>PackFolderKind</code>, target pipeline and <code>NG*</code> diagnostic code.</span>
  </a>
  <a class="nugetizer-card" href="{{site.basepath}}/project/">
    <span class="nugetizer-card-title"><i class="bi bi-diagram-3" aria-hidden="true"></i>The Project</span>
    <span class="nugetizer-card-note">Repository structure, dogfooding CI feed, changelog and licensing.</span>
  </a>
</div>

<p class="nugetizer-section-lead mt-5">
  NuGetizer is open source under the <a href="https://github.com/devlooped/nugetizer/blob/main/license.txt">MIT license</a>.
  Its use is subject to the <a href="https://github.com/devlooped/nugetizer/blob/main/osmfeula.txt">Open Source Maintenance Fee EULA</a>:
  if you use it to generate revenue, <a href="https://github.com/sponsors/devlooped">sponsoring</a> is required.
</p>
