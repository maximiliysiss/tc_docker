using FluentAssertions;
using TotalCommander.DockerPlugin.Volumes;
using Xunit;

namespace TotalCommander.Plugin.UnitTests.DockerPlugin.Volumes;

public class VolumePathTests
{
    [Fact]
    public void Parse_ShouldReturnNullVolume_WhenOnlyVolumesRoot()
    {
        // Act
        var path = VolumePath.Parse(@"\volumes");

        // Assert
        path.VolumeName.Should().BeNull();
        path.RelativePath.Should().BeEmpty();
    }

    [Fact]
    public void Parse_ShouldSplitVolumeNameAndRelativePath()
    {
        // Act
        var path = VolumePath.Parse(@"\volumes\app\sub\file.txt");

        // Assert
        path.VolumeName.Should().Be("app");
        path.RelativePath.Should().Be(@"sub\file.txt");
    }

    [Fact]
    public void Parse_ShouldReturnEmptyRelativePath_WhenVolumeRootRequested()
    {
        // Act
        var path = VolumePath.Parse(@"\volumes\app");

        // Assert
        path.VolumeName.Should().Be("app");
        path.RelativePath.Should().BeEmpty();
    }

    [Fact]
    public void Parse_ShouldKeepWhitespace_InVolumeName()
    {
        // Act
        var path = VolumePath.Parse(@"\volumes\ notes \a.txt");

        // Assert
        path.VolumeName.Should().Be(" notes ");
        path.RelativePath.Should().Be("a.txt");
    }

    [Fact]
    public void IsVolumePath_ShouldBeTrue_ForVolumesFolderIgnoringCase()
    {
        VolumePath.IsVolumePath(@"\Volumes\app").Should().BeTrue();
    }

    [Fact]
    public void IsVolumePath_ShouldBeFalse_ForContainerPath()
    {
        VolumePath.IsVolumePath(@"\nginx\etc").Should().BeFalse();
    }
}
