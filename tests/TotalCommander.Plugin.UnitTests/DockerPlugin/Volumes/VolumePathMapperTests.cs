using System;
using FluentAssertions;
using TotalCommander.DockerPlugin.Volumes;
using Xunit;

namespace TotalCommander.Plugin.UnitTests.DockerPlugin.Volumes;

public class VolumePathMapperTests
{
    [Fact]
    public void ToWindowsPath_ShouldMapMountpointUnderDockerDataRoot()
    {
        // Act
        var result = VolumePathMapper.ToWindowsPath("/var/lib/docker/volumes/app/_data");

        // Assert
        result.Should().Be(@"\\wsl.localhost\docker-desktop\mnt\docker-desktop-disk\data\docker\volumes\app\_data");
    }

    [Fact]
    public void ToWindowsPath_ShouldThrow_WhenMountpointOutsideDockerRoot()
    {
        // Act
        var act = () => VolumePathMapper.ToWindowsPath("/home/user/data");

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
