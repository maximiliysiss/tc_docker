using System.Linq;
using FluentAssertions;
using TotalCommander.DockerPlugin.Volumes;
using Xunit;

namespace TotalCommander.Plugin.UnitTests.DockerPlugin.Volumes;

public class DockerVolumeCatalogTests
{
    [Fact]
    public void Parse_ShouldReturnEmpty_WhenInspectOutputIsNull()
    {
        // Act
        var result = DockerVolumeCatalogParser.Parse(null);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Parse_ShouldMapNameToWindowsPath_FromInspectOutput()
    {
        // Arrange
        var inspect = "app|/var/lib/docker/volumes/app/_data\ndb|/var/lib/docker/volumes/db/_data";

        // Act
        var result = DockerVolumeCatalogParser.Parse(inspect).ToList();

        // Assert
        result.Should().HaveCount(2);
        result[0].Name.Should().Be("app");
        result[0].WindowsPath.Should().EndWith(@"volumes\app\_data");
        result[1].Name.Should().Be("db");
    }

    [Fact]
    public void Parse_ShouldSkipLine_WhenMountpointIsOutsideDockerRoot()
    {
        // Arrange
        var inspect = "odd|/home/user/odd\napp|/var/lib/docker/volumes/app/_data";

        // Act
        var result = DockerVolumeCatalogParser.Parse(inspect).ToList();

        // Assert
        result.Should().ContainSingle().Which.Name.Should().Be("app");
    }
}
