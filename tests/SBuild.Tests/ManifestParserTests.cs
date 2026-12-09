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
}