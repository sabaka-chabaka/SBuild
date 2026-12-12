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

    [Fact]
    public void Compiler_AllowUnsafe_True_CompilesUnsafeCode()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"CompilerTest_{Guid.NewGuid():N}.dll");
        try
        {
            var request = new CompilationRequest
            {
                OutputPath = tempFile,
                AllowUnsafe = true,
                Sources = [new SourceFile("Test.cs", "public class UnsafeClass { public static unsafe void Test() { int x = 1; int* p = &x; } }")]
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
    public void Compiler_AllowUnsafe_False_FailsOnUnsafeCode()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"CompilerTest_{Guid.NewGuid():N}.dll");
        try
        {
            var request = new CompilationRequest
            {
                OutputPath = tempFile,
                AllowUnsafe = false,
                Sources = [new SourceFile("Test.cs", "public class UnsafeClass { public static unsafe void Test() { int x = 1; int* p = &x; } }")]
            };

            var result = Compiler.Compile(request);

            Assert.False(result.Success);
            Assert.False(File.Exists(tempFile));
            Assert.Contains(result.Diagnostics, d => d.Id == "CS0227");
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
    public void ProjectBuilder_WithAllowUnsafe_CompilesUnsafeCode()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "sbuild_compiler_unsafe_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var projFile = Path.Combine(tempDir, "TestApp.sbproj");
            const string xml = """
                               <Project Name="TestApp" TargetType="Library">
                                 <TargetFramework>net10.0</TargetFramework>
                                 <ImplicitUsings>true</ImplicitUsings>
                                 <Nullable>true</Nullable>
                                 <AllowUnsafe>true</AllowUnsafe>
                               </Project>
                               """;
            File.WriteAllText(projFile, xml);
            File.WriteAllText(Path.Combine(tempDir, "UnsafeCode.cs"), "public class UnsafeClass { public static unsafe void Test() { int x = 1; int* p = &x; } }");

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

    [Fact]
    public void ProjectBuilder_WithoutAllowUnsafe_FailsOnUnsafeCode()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "sbuild_compiler_unsafe_fail_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var projFile = Path.Combine(tempDir, "TestApp.sbproj");
            const string xml = """
                               <Project Name="TestApp" TargetType="Library">
                                 <TargetFramework>net10.0</TargetFramework>
                                 <ImplicitUsings>true</ImplicitUsings>
                                 <Nullable>true</Nullable>
                               </Project>
                               """;
            File.WriteAllText(projFile, xml);
            File.WriteAllText(Path.Combine(tempDir, "UnsafeCode.cs"), "public class UnsafeClass { public static unsafe void Test() { int x = 1; int* p = &x; } }");

            var builder = new ProjectBuilder();
            var summary = builder.BuildProject(projFile);

            Assert.False(summary.Success);
            var result = Assert.Single(summary.Results);
            Assert.False(result.Success);
            Assert.Contains(result.Diagnostics, d => d.Id == "CS0227");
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