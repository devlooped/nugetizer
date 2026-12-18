using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace NuGetizer;

public class given_package_skills(ITestOutputHelper output)
{
    const string Manifest = "---\nname: 'demo'\ndescription: >-\n  A sample\n  skill.\n---\nInstructions";

    Builder.TargetResult Build(string settings, params (string name, string contents)[] files) =>
        Builder.BuildProject($"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <PackageId>Library</PackageId>
                <TargetFramework>netstandard2.0</TargetFramework>
                <PackBuildOutput>false</PackBuildOutput>
              </PropertyGroup>
              {settings}
            </Project>
            """, "GetPackageContents", output, null, files);

    [Fact]
    public void discovers_only_skills_and_preserves_their_supporting_files()
    {
        var result = Build("""<ItemGroup><None Include="skills/demo/secret.txt" Pack="false" /></ItemGroup>""",
            ("skills/demo/SKILL.md", Manifest),
            ("skills/demo/references/sample.md", "Example"),
            ("skills/demo/secret.txt", "Private"),
            ("skills/demo/.env", "Private"),
            ("skills/other/unrelated.md", "Unrelated"),
            (".github/skills/demo/SKILL.md", Manifest));

        result.AssertSuccess(output);
        var paths = result.Items.Select(i => i.GetMetadata("PackagePath")).Where(p => p.StartsWith("skills/"));
        Assert.Equal(new[] { "skills/demo/references/sample.md", "skills/demo/SKILL.md" }, paths.OrderBy(p => p, System.StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void custom_root_and_explicit_directory_pack_once_even_with_packnone()
    {
        var result = Build("""
            <PropertyGroup>
              <PackageSkillsDirectory>shared</PackageSkillsDirectory>
              <PackNone>true</PackNone>
            </PropertyGroup>
            <ItemGroup>
              <None Include="shared/**/*" />
              <PackageSkill Include="shared/demo" />
            </ItemGroup>
            """, ("shared/demo/SKILL.md", Manifest), ("shared/demo/scripts/run.sh", "echo demo"));

        result.AssertSuccess(output);
        Assert.Single(result.Items, i => i.GetMetadata("PackagePath") == "skills/demo/SKILL.md");
        Assert.Single(result.Items, i => i.GetMetadata("PackagePath") == "skills/demo/scripts/run.sh");
        Assert.DoesNotContain(result.Items, i => i.GetMetadata("PackagePath").StartsWith("shared/"));
    }

    [Fact]
    public void explicit_manifest_works_with_discovery_disabled()
    {
        var result = Build("""
            <PropertyGroup>
              <PackSkills>false</PackSkills>
              <PackNone>true</PackNone>
            </PropertyGroup>
            <ItemGroup>
              <None Include="skills/**/*" />
              <PackageSkill Include=".github/skills/demo/SKILL.md" />
            </ItemGroup>
            """, ("skills/private/SKILL.md", "Unpublished"), ("skills/private/details.md", "Private"), (".github/skills/demo/SKILL.md", Manifest));

        result.AssertSuccess(output);
        Assert.Contains(result.Items, i => i.GetMetadata("PackagePath") == "skills/demo/SKILL.md");
        Assert.DoesNotContain(result.Items, i => i.GetMetadata("PackagePath").Contains("private"));
    }

    [Theory]
    [InlineData("No header", "NG0017")]
    [InlineData("---\nname: demo\n---", "NG0017")]
    [InlineData("---\nname: [\n---", "NG0017")]
    [InlineData("---\nname: other\ndescription: Test\n---", "NG0018")]
    public void reports_invalid_front_matter(string contents, string code)
    {
        var result = Build("", ("skills/demo/SKILL.md", contents));
        Assert.Contains(result.Logger.Errors, error => error.Code == code);
    }

    [Fact]
    public void reports_missing_manifest()
    {
        var result = Build("""<ItemGroup><PackageSkill Include="missing" /></ItemGroup>""", ("missing/example.md", "Example"));
        Assert.Contains(result.Logger.Errors, error => error.Code == "NG0015");
    }

    [Fact]
    public void reports_conflicting_sources_even_when_manifests_are_identical()
    {
        var result = Build("""<ItemGroup><PackageSkill Include="shared/demo" /></ItemGroup>""",
            ("skills/demo/SKILL.md", Manifest), ("shared/demo/SKILL.md", Manifest));
        Assert.Contains(result.Logger.Errors, error => error.Code == "NG0016");
    }
}
