using SBuild.Compilation;
using SBuild.Manifests;
using Xunit;

namespace SBuild.Tests;

public class ManifestParserTests
{
    [Fact]
    public void LangVersion_Parses()
    {
        const string xml = """
                           <Project Name="TestApp" TargetType="Library">
                             <TargetFramework>net10.0</TargetFramework>
                             <ImplicitUsings>true</ImplicitUsings>
                             <Nullable>true</Nullable>
                             <LangVersion>latest</LangVersion>
                           </Project>
                           """;

        var project = XmlParser.ParseProject(xml);
        Assert.Equal("latest", project.LangVersion);
    }

    [Fact]
    public void Manifest_WithLangVersion_ParsesAndCompiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "sbuild_manifest_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var projFile = Path.Combine(tempDir, "TestApp.sbproj");
            const string xml = """
                               <Project Name="TestApp" TargetType="Library">
                                 <TargetFramework>net10.0</TargetFramework>
                                 <ImplicitUsings>true</ImplicitUsings>
                                 <Nullable>true</Nullable>
                                 <LangVersion>CSharp10</LangVersion>
                               </Project>
                               """;
            File.WriteAllText(projFile, xml);
            File.WriteAllText(Path.Combine(tempDir, "Point.cs"), "public record struct Point(int X, int Y);");

            var builder = new ProjectBuilder();
            var summary = builder.BuildProject(projFile);

            Assert.True(summary.Success);
            var result = Assert.Single(summary.Results);
            Assert.True(File.Exists(result.OutputPath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try
                {
                    Directory.Delete(tempDir, recursive: true);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }
}