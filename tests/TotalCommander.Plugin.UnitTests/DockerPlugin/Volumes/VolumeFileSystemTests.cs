using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using TotalCommander.DockerPlugin.Volumes;
using TotalCommander.Plugin.FileSystem.Interface.Extensions.Models;
using Xunit;
using ModelDirectory = TotalCommander.Plugin.FileSystem.Models.Directory;
using ModelFile = TotalCommander.Plugin.FileSystem.Models.File;

namespace TotalCommander.Plugin.UnitTests.DockerPlugin.Volumes;

public class VolumeFileSystemTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "tc-volumes-tests", Guid.NewGuid().ToString("N"));

    private readonly VolumeFileSystem _fileSystem = new();

    public VolumeFileSystemTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Enumerate_ShouldReturnFilesAndDirectories()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_root, "a.txt"), "hello");
        Directory.CreateDirectory(Path.Combine(_root, "sub"));

        // Act
        var entries = _fileSystem.Enumerate(_root).ToList();

        // Assert
        entries.Should().HaveCount(2);
        entries.OfType<ModelDirectory>().Should().ContainSingle().Which.Name.Should().Be("sub");
        entries.OfType<ModelFile>().Should().ContainSingle().Which.Name.Should().Be("a.txt");
    }

    [Fact]
    public void CreateFile_ShouldCreateEmptyFile()
    {
        // Arrange
        var path = Path.Combine(_root, "new.txt");

        // Act
        _fileSystem.CreateFile(path);

        // Assert
        File.Exists(path).Should().BeTrue();
    }

    [Fact]
    public void CreateDirectory_ShouldCreateDirectory()
    {
        // Arrange
        var path = Path.Combine(_root, "newdir");

        // Act
        _fileSystem.CreateDirectory(path);

        // Assert
        Directory.Exists(path).Should().BeTrue();
    }

    [Fact]
    public void Copy_ShouldReturnExists_WhenDestinationExistsAndNoOverwrite()
    {
        // Arrange
        var source = Path.Combine(_root, "src.txt");
        var destination = Path.Combine(_root, "dst.txt");
        File.WriteAllText(source, "new");
        File.WriteAllText(destination, "old");

        // Act
        var result = _fileSystem.Copy(source, destination, overwrite: false);

        // Assert
        result.Should().Be(CopyResult.Exists);
        File.ReadAllText(destination).Should().Be("old");
    }

    [Fact]
    public void Copy_ShouldOverwriteFile_WhenOverwriteRequested()
    {
        // Arrange
        var source = Path.Combine(_root, "src.txt");
        var destination = Path.Combine(_root, "dst.txt");
        File.WriteAllText(source, "new");
        File.WriteAllText(destination, "old");

        // Act
        var result = _fileSystem.Copy(source, destination, overwrite: true);

        // Assert
        result.Should().Be(CopyResult.Success);
        File.ReadAllText(destination).Should().Be("new");
    }

    [Fact]
    public void Copy_ShouldReturnError_WhenSourceMissing()
    {
        // Act
        var result = _fileSystem.Copy(Path.Combine(_root, "missing.txt"), Path.Combine(_root, "dst.txt"), overwrite: true);

        // Assert
        result.Should().Be(CopyResult.Error);
    }

    [Fact]
    public void Copy_ShouldCopyDirectoryRecursively()
    {
        // Arrange
        var source = Path.Combine(_root, "srcdir");
        Directory.CreateDirectory(Path.Combine(source, "inner"));
        File.WriteAllText(Path.Combine(source, "inner", "f.txt"), "data");
        var destination = Path.Combine(_root, "dstdir");

        // Act
        var result = _fileSystem.Copy(source, destination, overwrite: true);

        // Assert
        result.Should().Be(CopyResult.Success);
        File.ReadAllText(Path.Combine(destination, "inner", "f.txt")).Should().Be("data");
    }

    [Fact]
    public void Delete_ShouldRemoveDirectoryWithContent()
    {
        // Arrange
        var dir = Path.Combine(_root, "dir");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "f.txt"), "x");

        // Act
        _fileSystem.Delete(dir);

        // Assert
        Directory.Exists(dir).Should().BeFalse();
    }

    [Fact]
    public void Move_ShouldCopyAndRemoveSource()
    {
        // Arrange
        var source = Path.Combine(_root, "src.txt");
        var destination = Path.Combine(_root, "dst.txt");
        File.WriteAllText(source, "moved");

        // Act
        var result = _fileSystem.Move(source, destination, overwrite: true);

        // Assert
        result.Should().Be(CopyResult.Success);
        File.Exists(source).Should().BeFalse();
        File.ReadAllText(destination).Should().Be("moved");
    }

    [Fact]
    public void Rename_ShouldNotDeleteExistingDirectory_WhenOverwriteRequested()
    {
        // Arrange
        var source = Path.Combine(_root, "a");
        var destination = Path.Combine(_root, "b");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        File.WriteAllText(Path.Combine(destination, "keep.txt"), "precious");

        // Act
        var result = _fileSystem.Rename(source, destination, overwrite: true);

        // Assert
        result.Should().Be(CopyResult.Exists);
        File.ReadAllText(Path.Combine(destination, "keep.txt")).Should().Be("precious");
        Directory.Exists(source).Should().BeTrue();
    }

    [Fact]
    public void Rename_ShouldRenameFile()
    {
        // Arrange
        var source = Path.Combine(_root, "old.txt");
        var destination = Path.Combine(_root, "new.txt");
        File.WriteAllText(source, "x");

        // Act
        var result = _fileSystem.Rename(source, destination, overwrite: false);

        // Assert
        result.Should().Be(CopyResult.Success);
        File.Exists(source).Should().BeFalse();
        File.Exists(destination).Should().BeTrue();
    }
}
