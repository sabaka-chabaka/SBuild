using SBuild.Compilation;
using SBuild.Manifests;
using SBuild.Manifests.Abstractions;
using SBuild.Manifests.Enums;
using SBuild.ProjectGeneration;
using Xunit;

namespace SBuild.Tests;

public sealed class BuildConfigurationTests : IDisposable
{
    private readonly string _tempDir;

    public BuildConfigurationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "sbuild_config_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    [Fact]
    public void BuildProject_DebugConfiguration_DefinesDebugAndTraceAndOutputsToDebugFolder()
    {
        var projFile = ProjectGenerator.GenerateProject(_tempDir, "App", TargetType.Executable);
        var projDir = Path.GetDirectoryName(projFile)!;
        File.WriteAllText(Path.Combine(projDir, "Program.cs"), """
            #if !DEBUG
            #error DEBUG should be defined in Debug build
            #endif
            #if !TRACE
            #error TRACE should be defined in Debug build
            #endif
            System.Console.WriteLine("Debug OK");
            """);

        var builder = new ProjectBuilder { Configuration = BuildConfiguration.Debug };
        var summary = builder.BuildProject(projFile);

        Assert.True(summary.Success);
        var result = Assert.Single(summary.Results);
        var expectedDir = Path.Combine("bin", "Debug", SProject.DefaultTargetFramework);
        Assert.Contains(expectedDir, result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
        Assert.True(File.Exists(Path.ChangeExtension(result.OutputPath, ".pdb")));
        Assert.True(File.Exists(Path.ChangeExtension(result.OutputPath, ".runtimeconfig.json")));
    }

    [Fact]
    public void BuildProject_ReleaseConfiguration_DefinesTraceAndNotDebugAndOutputsToReleaseFolder()
    {
        var projFile = ProjectGenerator.GenerateProject(_tempDir, "App", TargetType.Executable);
        var projDir = Path.GetDirectoryName(projFile)!;
        File.WriteAllText(Path.Combine(projDir, "Program.cs"), """
            #if DEBUG
            #error DEBUG should not be defined in Release build
            #endif
            #if !TRACE
            #error TRACE should be defined in Release build
            #endif
            #if !RELEASE
            #error RELEASE should be defined in Release build
            #endif
            System.Console.WriteLine("Release OK");
            """);

        var builder = new ProjectBuilder { Configuration = BuildConfiguration.Release };
        var summary = builder.BuildProject(projFile);

        Assert.True(summary.Success);
        var result = Assert.Single(summary.Results);
        var expectedDir = Path.Combine("bin", "Release", SProject.DefaultTargetFramework);
        Assert.Contains(expectedDir, result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
        Assert.True(File.Exists(Path.ChangeExtension(result.OutputPath, ".pdb")));
        Assert.True(File.Exists(Path.ChangeExtension(result.OutputPath, ".runtimeconfig.json")));
    }

    [Fact]
    public void BuildProject_WithDefineConstants_DefinesCustomSymbolsInBothConfigurations()
    {
        var projFile = ProjectGenerator.GenerateProject(_tempDir, "App", TargetType.Executable);
        var projDir = Path.GetDirectoryName(projFile)!;
        var manifestText = File.ReadAllText(projFile);
        manifestText = manifestText.Replace("<OutputPath>bin</OutputPath>",
            "<OutputPath>bin</OutputPath>\n  <DefineConstants>FEATURE_X;CUSTOM_FLAG</DefineConstants>");
        File.WriteAllText(projFile, manifestText);

        File.WriteAllText(Path.Combine(projDir, "Program.cs"), """
            #if !FEATURE_X || !CUSTOM_FLAG
            #error Custom flags must be defined
            #endif
            System.Console.WriteLine("Custom symbols OK");
            """);

        var debugBuilder = new ProjectBuilder { Configuration = BuildConfiguration.Debug };
        var debugSummary = debugBuilder.BuildProject(projFile);
        Assert.True(debugSummary.Success);

        var releaseBuilder = new ProjectBuilder { Configuration = BuildConfiguration.Release };
        var releaseSummary = releaseBuilder.BuildProject(projFile);
        Assert.True(releaseSummary.Success);
    }

    [Fact]
    public void BuildProject_SwitchingConfigurations_MaintainsIndependentCaches()
    {
        var projFile = ProjectGenerator.GenerateProject(_tempDir, "App", TargetType.Executable);
        var projDir = Path.GetDirectoryName(projFile)!;
        File.WriteAllText(Path.Combine(projDir, "Program.cs"), "System.Console.WriteLine(\"Hello\");");

        // First Debug build: compiles
        var debugBuilder1 = new ProjectBuilder { Configuration = BuildConfiguration.Debug };
        var debugSummary1 = debugBuilder1.BuildProject(projFile);
        Assert.True(debugSummary1.Success);
        Assert.False(debugSummary1.Results[0].IsUpToDate);

        // Second Debug build: up-to-date
        var debugBuilder2 = new ProjectBuilder { Configuration = BuildConfiguration.Debug };
        var debugSummary2 = debugBuilder2.BuildProject(projFile);
        Assert.True(debugSummary2.Success);
        Assert.True(debugSummary2.Results[0].IsUpToDate);

        // First Release build: compiles into separate directory
        var releaseBuilder1 = new ProjectBuilder { Configuration = BuildConfiguration.Release };
        var releaseSummary1 = releaseBuilder1.BuildProject(projFile);
        Assert.True(releaseSummary1.Success);
        Assert.False(releaseSummary1.Results[0].IsUpToDate);

        // Second Release build: up-to-date
        var releaseBuilder2 = new ProjectBuilder { Configuration = BuildConfiguration.Release };
        var releaseSummary2 = releaseBuilder2.BuildProject(projFile);
        Assert.True(releaseSummary2.Success);
        Assert.True(releaseSummary2.Results[0].IsUpToDate);

        // Third Debug build: still up-to-date!
        var debugBuilder3 = new ProjectBuilder { Configuration = BuildConfiguration.Debug };
        var debugSummary3 = debugBuilder3.BuildProject(projFile);
        Assert.True(debugSummary3.Success);
        Assert.True(debugSummary3.Results[0].IsUpToDate);
    }

    [Fact]
    public void Manifest_ParseAndSave_RoundTripsDefineConstants()
    {
        const string xml = """
            <Project Name="TestApp" TargetType="Executable">
              <TargetFramework>net10.0</TargetFramework>
              <ImplicitUsings>true</ImplicitUsings>
              <Nullable>true</Nullable>
              <OutputPath>bin</OutputPath>
              <DefineConstants>FOO;BAR;BAZ</DefineConstants>
            </Project>
            """;

        var project = XmlParser.ParseProject(xml);
        Assert.Equal(["FOO", "BAR", "BAZ"], project.DefineConstants);

        var serialized = project.ToXml();
        Assert.Contains("<DefineConstants>FOO;BAR;BAZ</DefineConstants>", serialized);

        var reparsed = XmlParser.ParseProject(serialized);
        Assert.Equal(["FOO", "BAR", "BAZ"], reparsed.DefineConstants);
    }

    [Fact]
    public void SProject_GetOutputDirectory_ResolvesCorrectPaths()
    {
        var project = new SProject
        {
            RootPath = _tempDir,
            OutputPath = "bin",
            TargetFramework = "net10.0",
            ManifestPath = Path.Combine(_tempDir, "App.sbproj")
        };

        var debugDir = project.GetOutputDirectory(BuildConfiguration.Debug);
        Assert.Equal(Path.Combine(_tempDir, "bin", "Debug", "net10.0"), debugDir);

        var releaseDir = project.GetOutputDirectory(BuildConfiguration.Release);
        Assert.Equal(Path.Combine(_tempDir, "bin", "Release", "net10.0"), releaseDir);
    }
}
