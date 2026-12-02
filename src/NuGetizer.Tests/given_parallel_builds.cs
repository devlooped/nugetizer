using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;
using Xunit;
using Xunit.Abstractions;

namespace NuGetizer
{
    /// <summary>
    /// Every distinct set of global properties a project is called with is another configuration of
    /// it, which builds it again into the same obj folder. In a parallel build, two such builds of
    /// the same project race (CS2012). Packing must call references in the configuration a normal
    /// build uses, and pack-only properties must never reach a build.
    /// </summary>
    public class given_parallel_builds
    {
        static readonly string[] PackProperties =
        [
            "BuildingPackage", "DesignTimeBuild", "FromPackagingProject",
            "PackFolder", "PackFrameworkSpecific", "IsPackable", "_PackAsPrivateAssets",
        ];

        readonly ITestOutputHelper output;

        public given_parallel_builds(ITestOutputHelper output) => this.output = output;

        [Fact]
        public void when_packaging_project_packs_references_then_calls_them_with_build_configuration()
        {
            var result = Builder.BuildProjects(
                target: "Build,GetPackageContents",
                output: output,
                files:
                [
                    ("Packer.msbuildproj", @"
<Project Sdk='Microsoft.Build.NoTargets/3.7.0'>
  <PropertyGroup>
    <PackageId>Packer</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include='Library.csproj' />
  </ItemGroup>
</Project>"),
                    ("Library.csproj", @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include='Common.csproj' />
  </ItemGroup>
</Project>"),
                    ("Common.csproj", @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
</Project>"),
                ]);

            result.AssertSuccess(output);
            Assert.Contains(result.Items, item => item.Matches(new { PackagePath = "lib/netstandard2.0/Library.dll" }));
            Assert.Contains(result.Items, item => item.Matches(new { PackagePath = "lib/netstandard2.0/Common.dll" }));

            var started = result.Logger.StartedProjects;
            foreach (var reference in new[] { "Library.csproj", "Common.csproj" })
            {
                var configurations = Configurations(started, reference);
                Assert.All(configurations, properties => Assert.DoesNotContain(properties.Keys, PackProperties.Contains));
                // GetPackageContents ran on the same project instance as Build.
                Assert.Single(configurations);
            }

            AssertBuiltOnce(result);
        }

        [Fact]
        public void when_private_assets_reference_packed_to_pack_folder_then_its_references_build_once()
        {
            var result = Builder.BuildProjects(
                target: "Build,GetPackageContents",
                output: output,
                files:
                [
                    ("Analyzer.csproj", @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <PackageId>Analyzer</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
    <PackFolder>analyzers/dotnet/cs</PackFolder>
    <!-- Otherwise Common is also an implicit (not private) reference, and so a dependency. -->
    <DisableTransitiveProjectReferences>true</DisableTransitiveProjectReferences>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include='Library.csproj' PrivateAssets='all' />
  </ItemGroup>
</Project>"),
                    ("Library.csproj", @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <PackageId>Library</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include='Common.csproj' />
  </ItemGroup>
</Project>"),
                    ("Common.csproj", @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <PackageId>Common</PackageId>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>
</Project>"),
                ]);

            result.AssertSuccess(output);

            // PrivateAssets=all bundles the reference and, transitively, its own references, in the referencing project's PackFolder.
            Assert.Contains(result.Items, item => item.Matches(new { PackagePath = "analyzers/dotnet/cs/Library.dll" }));
            Assert.Contains(result.Items, item => item.Matches(new { PackagePath = "analyzers/dotnet/cs/Common.dll" }));
            Assert.DoesNotContain(result.Items, item => item.Matches(new { Identity = "Library", PackFolder = PackFolderKind.Dependency }));
            Assert.DoesNotContain(result.Items, item => item.Matches(new { Identity = "Common", PackFolder = PackFolderKind.Dependency }));

            var started = result.Logger.StartedProjects;
            // Pack properties reach the references only to get their package contents, never to build them.
            Assert.All(
                started.Where(e => GlobalProperties(e).Keys.Any(PackProperties.Contains)),
                e => Assert.DoesNotContain(Targets(e), target => target is "" or "Build"));

            AssertBuiltOnce(result);
        }

        void AssertBuiltOnce(Builder.TargetResult result)
        {
            var started = result.Logger.StartedProjects.ToDictionary(e => e.BuildEventContext.ProjectContextId);
            var compiled = result.Logger.FinishedTargets
                .Where(e => e.TargetName == "CoreCompile" && started.ContainsKey(e.BuildEventContext.ProjectContextId))
                .Select(e => started[e.BuildEventContext.ProjectContextId])
                .ToList();

            Assert.NotEmpty(compiled);
            Assert.All(compiled, e => Assert.DoesNotContain(GlobalProperties(e).Keys, PackProperties.Contains));

            foreach (var project in compiled.GroupBy(e => e.ProjectFile, StringComparer.OrdinalIgnoreCase))
            {
                var configurations = project.Select(GlobalProperties).Select(Format).Distinct().ToList();
                if (configurations.Count > 1)
                    output.WriteLine($"{Path.GetFileName(project.Key)} compiled in:{Environment.NewLine}{string.Join(Environment.NewLine, configurations)}");

                Assert.Single(configurations);
            }
        }

        List<IDictionary<string, string>> Configurations(IEnumerable<ProjectStartedEventArgs> started, string projectFile)
        {
            var configurations = started
                .Where(e => Path.GetFileName(e.ProjectFile).Equals(projectFile, StringComparison.OrdinalIgnoreCase))
                .Select(GlobalProperties)
                .GroupBy(Format)
                .Select(group => group.First())
                .ToList();

            foreach (var configuration in configurations)
                output.WriteLine($"{projectFile}: {Format(configuration)}");

            return configurations;
        }

        static IDictionary<string, string> GlobalProperties(ProjectStartedEventArgs e)
            => e.GlobalProperties ?? new Dictionary<string, string>();

        static string[] Targets(ProjectStartedEventArgs e)
            => (e.TargetNames ?? "").Split([';'], StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).DefaultIfEmpty("").ToArray();

        // The solution configuration (passed by the test builder) is the same for every project.
        static string Format(IDictionary<string, string> properties) => string.Join(";", properties
            .Where(p => p.Key != "CurrentSolutionConfigurationContents")
            .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .Select(p => $"{p.Key}={p.Value}"));
    }
}
