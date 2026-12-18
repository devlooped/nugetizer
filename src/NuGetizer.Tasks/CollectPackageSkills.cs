using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace NuGetizer.Tasks;

/// <summary>Maps each skill directory to a framework-independent package subtree.</summary>
public class CollectPackageSkills : Task
{
    [Required]
    public ITaskItem[] Skills { get; set; } = [];

    public ITaskItem[] Candidates { get; set; } = [];

    [Output]
    public ITaskItem[] HandledCandidates { get; set; } = [];

    [Output]
    public ITaskItem[] Files { get; set; } = [];

    public override bool Execute()
    {
        var paths = Path.DirectorySeparatorChar == '\\' ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var excluded = new HashSet<string>(Candidates.Where(item => item.TryGetBoolMetadata("Pack", out var pack) && !pack)
            .Select(item => item.GetMetadata("FullPath")), paths);
        var directories = new HashSet<string>(paths);
        var roots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var files = new List<ITaskItem>();
        foreach (var skill in Skills)
        {
            var path = skill.GetMetadata("FullPath");
            var manifest = new FileInfo(Directory.Exists(path) ? Path.Combine(path, "SKILL.md") : path);
            if (manifest.Name == "SKILL.md")
                directories.Add(manifest.DirectoryName!);

            if (excluded.Contains(manifest.FullName) || (skill.TryGetBoolMetadata("Pack", out var pack) && !pack))
                continue;

            if (!manifest.Exists || manifest.Name != "SKILL.md")
            {
                Log.LogErrorCode("NG0015", "PackageSkill '{0}' must point to SKILL.md or a directory containing it.", skill.ItemSpec);
                continue;
            }

            var root = manifest.Directory!;
            if (roots.TryGetValue(root.Name, out var previous))
            {
                if (!paths.Equals(previous, root.FullName))
                    Log.LogErrorCode("NG0016", "Both '{0}' and '{1}' target 'skills/{2}/'. Choose distinct skill names.", previous, root.FullName, root.Name);
                continue;
            }

            roots.Add(root.Name, root.FullName);
            if ((root.Attributes & FileAttributes.ReparsePoint) != 0 || (manifest.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                Log.LogErrorCode("NG0015", "Skill '{0}' must use a regular directory and SKILL.md file, not symbolic links.", root.FullName);
                continue;
            }

            Validate(manifest);
            foreach (var file in EnumerateFiles(root))
            {
                if (excluded.Contains(file.FullName))
                    continue;

                var item = new TaskItem(file.FullName);
                var relative = file.FullName.Substring(root.FullName.Length + 1).Replace('\\', '/');
                item.SetMetadata("PackagePath", $"skills/{root.Name}/{relative}");
                files.Add(item);
            }
        }

        HandledCandidates = Candidates.Where(item => IsSkillFile(item.GetMetadata("FullPath"))).ToArray();
        Files = files.ToArray();
        return !Log.HasLoggedErrors;

        bool IsSkillFile(string path)
        {
            for (var parent = Path.GetDirectoryName(path); !string.IsNullOrEmpty(parent); parent = Path.GetDirectoryName(parent))
                if (directories.Contains(parent))
                    return true;

            return false;
        }
    }

    static IEnumerable<FileInfo> EnumerateFiles(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            if (entry.Name.StartsWith(".", StringComparison.Ordinal) || (entry.Attributes & FileAttributes.ReparsePoint) != 0)
                continue;

            if (entry is FileInfo file)
                yield return file;
            else if (entry is DirectoryInfo child && child.Name is not ("bin" or "obj"))
                foreach (var nested in EnumerateFiles(child))
                    yield return nested;
        }
    }

    void Validate(FileInfo manifest)
    {
        try
        {
            using var reader = manifest.OpenText();
            var fields = ReadHeader(reader);
            var name = Scalar(fields, "name");
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(Scalar(fields, "description")))
                Log.LogErrorCode("NG0017", "'{0}' requires YAML front matter between --- lines with a nonempty name and description.", manifest.FullName);
            else if (name != manifest.Directory!.Name)
                Log.LogErrorCode("NG0018", "Skill name '{0}' must match the directory name '{1}' in '{2}'.", name, manifest.Directory.Name, manifest.FullName);
        }
        catch (YamlException ex)
        {
            Log.LogErrorCode("NG0017", "Invalid YAML front matter in '{0}': {1}", manifest.FullName, ex.Message);
        }

        static string? Scalar(YamlMappingNode? fields, string key) =>
            fields != null && fields.Children.TryGetValue(key, out var value) && value is YamlScalarNode scalar ? scalar.Value : null;
    }

    static YamlMappingNode? ReadHeader(TextReader reader)
    {
        if (reader.ReadLine()?.TrimEnd() != "---")
            return null;

        var header = new StringBuilder();
        while (reader.ReadLine() is string line)
        {
            if (line.TrimEnd() == "---")
            {
                var yaml = new YamlStream();
                yaml.Load(new StringReader(header.ToString()));
                return yaml.Documents.Count == 1 ? yaml.Documents[0].RootNode as YamlMappingNode : null;
            }

            header.AppendLine(line);
        }

        return null;
    }
}
