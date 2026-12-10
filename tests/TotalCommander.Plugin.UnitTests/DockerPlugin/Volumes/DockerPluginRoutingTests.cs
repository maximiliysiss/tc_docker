using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using TotalCommander.DockerPlugin.Commander.Docker;
using TotalCommander.DockerPlugin.Plugin.Models;
using TotalCommander.DockerPlugin.Volumes;
using TotalCommander.Plugin.FileSystem.Interface.Extensions;
using TotalCommander.Plugin.FileSystem.Interface.Extensions.Models;
using TotalCommander.Plugin.FileSystem.Native.Bridge.Models;
using Xunit;
using DockerPathType = TotalCommander.DockerPlugin.Infrastructure.Path.Path;
using DockerPluginType = TotalCommander.DockerPlugin.Plugin.DockerPlugin;
using ModelDirectory = TotalCommander.Plugin.FileSystem.Models.Directory;
using ModelEntry = TotalCommander.Plugin.FileSystem.Models.Entry;

namespace TotalCommander.Plugin.UnitTests.DockerPlugin.Volumes;

public class DockerPluginRoutingTests : IDisposable
{
    private readonly string _volumeData = Path.Combine(Path.GetTempPath(), "tc-routing-tests", Guid.NewGuid().ToString("N"));

    private readonly FakeExecutor _executor = new();

    private readonly FakeCatalog _catalog;

    private readonly DockerPluginType _plugin;

    public DockerPluginRoutingTests()
    {
        Directory.CreateDirectory(_volumeData);
        _catalog = new FakeCatalog([new VolumeLocation("app", _volumeData)]);
        _plugin = new DockerPluginType(_executor, _catalog, new VolumeFileSystem());
    }

    public void Dispose()
    {
        if (Directory.Exists(_volumeData))
            Directory.Delete(_volumeData, recursive: true);
    }

    [Fact]
    public void EnumerateEntries_ShouldListContainersAndVolumesFolder_AtRoot()
    {
        // Act
        var names = _plugin.EnumerateEntries(@"\").Select(e => e.Name).ToList();

        // Assert
        names.Should().Contain("nginx");
        names.Should().Contain("volumes");
    }

    [Fact]
    public void EnumerateEntries_ShouldListVolumeNames_UnderVolumesFolder()
    {
        // Act
        var entries = _plugin.EnumerateEntries(@"\volumes").ToList();

        // Assert
        entries.Should().ContainSingle().Which.Should().BeOfType<ModelDirectory>().Which.Name.Should().Be("app");
    }

    [Fact]
    public void EnumerateEntries_ShouldListVolumeFiles_InsideVolume()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_volumeData, "data.txt"), "x");

        // Act
        var names = _plugin.EnumerateEntries(@"\volumes\app").Select(e => e.Name).ToList();

        // Assert
        names.Should().ContainSingle().Which.Should().Be("data.txt");
    }

    [Fact]
    public void EnumerateEntries_ShouldUseContainerExecutor_ForContainerPath()
    {
        // Act
        _plugin.EnumerateEntries(@"\nginx\etc");

        // Assert
        _executor.EnumeratedContainers.Should().ContainSingle().Which.Should().Be("nginx");
        _catalog.ListCalls.Should().Be(0);
    }

    [Fact]
    public void IFileHub_Create_ShouldCreateFile_InsideVolume()
    {
        // Act
        ((IFileHub)_plugin).Create(@"\volumes\app\new.txt");

        // Assert
        File.Exists(Path.Combine(_volumeData, "new.txt")).Should().BeTrue();
    }

    [Fact]
    public void IFileHub_Delete_ShouldNotRemoveVolumeFile()
    {
        // Arrange
        var file = Path.Combine(_volumeData, "data.txt");
        File.WriteAllText(file, "precious");

        // Act
        ((IFileHub)_plugin).Delete(@"\volumes\app\data.txt");

        // Assert
        File.ReadAllText(file).Should().Be("precious");
    }

    [Fact]
    public void IDirectoryHub_Delete_ShouldNotRemoveVolumeDirectoryContent()
    {
        // Arrange
        var dir = Path.Combine(_volumeData, "dir");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "data.txt"), "precious");

        // Act
        ((IDirectoryHub)_plugin).Delete(@"\volumes\app\dir");

        // Assert
        File.ReadAllText(Path.Combine(dir, "data.txt")).Should().Be("precious");
    }

    [Fact]
    public void Move_FromVolume_ShouldCopyAndKeepSource()
    {
        // Arrange
        var source = Path.Combine(_volumeData, "m.txt");
        File.WriteAllText(source, "moved-payload");
        var local = Path.Combine(Path.GetTempPath(), "tc-routing-move-" + Guid.NewGuid().ToString("N") + ".txt");

        try
        {
            // Act
            var result = _plugin.Move(@"\volumes\app\m.txt", local, overwrite: true, Direction.Out);

            // Assert
            result.Should().Be(CopyResult.Success);
            File.ReadAllText(local).Should().Be("moved-payload");
            File.Exists(source).Should().BeTrue();
        }
        finally
        {
            File.Delete(local);
        }
    }

    [Fact]
    public void Execute_ShouldReturnError_ForVolumePath()
    {
        // Act
        var result = _plugin.Execute(@"\volumes\app", "ls");

        // Assert
        result.Should().Be(ExecuteResult.Error);
    }

    [Fact]
    public void Copy_ShouldCopyLocalFile_IntoVolume_WhenDirectionIn()
    {
        // Arrange
        var local = Path.Combine(Path.GetTempPath(), "tc-routing-src-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(local, "payload");

        try
        {
            // Act
            var result = _plugin.Copy(local, @"\volumes\app\copied.txt", overwrite: true, Direction.In);

            // Assert
            result.Should().Be(CopyResult.Success);
            File.ReadAllText(Path.Combine(_volumeData, "copied.txt")).Should().Be("payload");
        }
        finally
        {
            File.Delete(local);
        }
    }

    private sealed class FakeCatalog(IEnumerable<VolumeLocation> volumes) : IVolumeCatalog
    {
        public int ListCalls { get; private set; }

        public IEnumerable<VolumeLocation> List()
        {
            ListCalls++;
            return volumes;
        }
    }

    private sealed class FakeExecutor : IDockerExecutor
    {
        public List<string> EnumeratedContainers { get; } = [];

        public IEnumerable<Container> EnumerateContainers() => [new Container("nginx")];

        public IEnumerable<ModelEntry> EnumerateContainer(DockerPathType path)
        {
            EnumeratedContainers.Add(path.Container!.Name);
            return [];
        }

        public void CreateFile(DockerPathType path) { }
        public void DeleteFile(DockerPathType path) { }
        public void DeleteDirectory(DockerPathType path) { }
        public void CreateDirectory(DockerPathType path) { }
        public ExecuteResult Execute(DockerPathType path, string command) => ExecuteResult.Success;
        public CopyResult Copy(DockerPathType source, DockerPathType destination, bool overwrite, Direction direction) => CopyResult.Success;
        public CopyResult Move(DockerPathType source, DockerPathType destination, bool overwrite, Direction direction) => CopyResult.Success;
        public CopyResult Rename(DockerPathType source, DockerPathType destination, bool overwrite) => CopyResult.Success;
    }
}
