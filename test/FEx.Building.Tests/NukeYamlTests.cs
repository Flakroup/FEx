using Nuke.Common.IO;
using Nuke.Utilities.Text.Yaml;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Xunit;
using YamlDotNet.Serialization;

namespace FEx.Building.Tests;

/// <summary>
/// <c>FEx.Building</c> pins YamlDotNet above the vulnerable version Nuke was compiled against (FEx#370). A member
/// lost between those majors only surfaces when Nuke calls it, so the YAML helpers of Nuke are executed here
/// against the YamlDotNet the package really brings.
/// </summary>
public sealed class NukeYamlTests : IDisposable
{
    private readonly AbsolutePath _directory = Directory.CreateTempSubdirectory("fex-yaml-").FullName;

    public void Dispose() => Directory.Delete(_directory, true);

    [Fact]
    public void YamlDotNet_IsAPatchedVersion()
    {
        // The assembly version stays at "<major>.0.0.0", so only the file version tells 18.1.2 from 18.0.0.
        var assembly = typeof(SerializerBuilder).Assembly.Location;
        var version = Version.Parse(FileVersionInfo.GetVersionInfo(assembly).FileVersion!);

        // GHSA-r5w3-c3gf-w53h is patched in 18.1.2.
        version.ShouldBeGreaterThanOrEqualTo(new Version(18, 1, 2));
    }

    [Fact]
    public void WriteUpdateAndReadYaml_RoundTripThroughNuke()
    {
        var path = _directory / "settings.yml";

        path.WriteYaml(new Settings { ProjectName = "FEx", Targets = ["Compile"] });
        path.UpdateYaml<Settings>(x => x.Targets.Add("Test"));

        File.ReadAllText(path).ShouldContain("projectName: FEx");
        var settings = path.ReadYaml<Settings>();
        settings.ProjectName.ShouldBe("FEx");
        settings.Targets.ShouldBe(["Compile", "Test"]);
    }

    [Fact]
    public void ReadYaml_ReadsTheUnityVersionFileAsNukeCommonDoes()
    {
        var path = _directory / "ProjectVersion.txt";
        File.WriteAllText(path,
            "m_EditorVersion: 2022.3.10f1\nm_EditorVersionWithRevision: 2022.3.10f1 (ff3792e53c62)\n");

        // The one YAML read in Nuke.Common itself (UnityTasks).
        var properties = path.ReadYaml<Dictionary<string, string>>();

        properties["m_EditorVersion"].ShouldBe("2022.3.10f1");
    }

    private sealed class Settings
    {
        public string ProjectName { get; set; } = string.Empty;

        public List<string> Targets { get; set; } = [];
    }
}
