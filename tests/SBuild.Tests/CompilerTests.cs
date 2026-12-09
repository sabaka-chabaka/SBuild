using Microsoft.CodeAnalysis.CSharp;
using SBuild.Compilation;
using SBuild.Manifests;
using Xunit;

namespace SBuild.Tests;

public class CompilerTests
{
    [Fact]
    public void Compiler_LanguageVersion_Compiles()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"CompilerTest_{Guid.NewGuid():N}.dll");
        try
        {
            var request = new CompilationRequest
            {
                OutputPath = tempFile,
                LangVersion = LanguageVersion.CSharp10,
                Sources = [new SourceFile("Test.cs", "record struct Point(int X, int Y);")]
            };

            var result = Compiler.Compile(request);

            Assert.True(result.Success);
            Assert.True(File.Exists(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void ProjectBuilder_CompilesProjectFromXmlManifest()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "sbuild_compiler_xml_test_" + Guid.NewGuid().ToString("N"));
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