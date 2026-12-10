using System;
using System.Collections.Generic;
using System.IO;
using TotalCommander.Plugin.FileSystem.Interface.Extensions.Models;
using TotalCommander.Plugin.Shared.Infrastructure.Logger;
using Entry = TotalCommander.Plugin.FileSystem.Models.Entry;
using ModelDirectory = TotalCommander.Plugin.FileSystem.Models.Directory;
using ModelFile = TotalCommander.Plugin.FileSystem.Models.File;

namespace TotalCommander.DockerPlugin.Volumes;

public sealed class VolumeFileSystem
{
    private readonly ILogger _logger = new TraceLogger("volumes.log");

    public IEnumerable<Entry> Enumerate(string absoluteDirectory)
    {
        var result = new List<Entry>();

        try
        {
            foreach (var info in new DirectoryInfo(absoluteDirectory).EnumerateFileSystemInfos())
            {
                if (info is DirectoryInfo)
                {
                    result.Add(new ModelDirectory(info.Name));
                    continue;
                }

                result.Add(new ModelFile(info.Name, SafeSize(info)));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Enumerate: cannot list '{absoluteDirectory}': {ex.Message}");
        }

        return result;
    }

    public void CreateFile(string absolutePath)
    {
        try
        {
            File.Create(absolutePath).Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"CreateFile: '{absolutePath}': {ex.Message}");
        }
    }

    public void CreateDirectory(string absolutePath)
    {
        try
        {
            Directory.CreateDirectory(absolutePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"CreateDirectory: '{absolutePath}': {ex.Message}");
        }
    }

    public void Delete(string absolutePath)
    {
        try
        {
            if (File.Exists(absolutePath))
                File.Delete(absolutePath);
            else if (Directory.Exists(absolutePath))
                Directory.Delete(absolutePath, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Delete: '{absolutePath}': {ex.Message}");
        }
    }

    public CopyResult Copy(string source, string destination, bool overwrite)
    {
        try
        {
            if (File.Exists(source))
            {
                if (!overwrite && (File.Exists(destination) || Directory.Exists(destination)))
                    return CopyResult.Exists;

                File.Copy(source, destination, overwrite);
                return CopyResult.Success;
            }

            if (Directory.Exists(source))
            {
                if (!overwrite && (File.Exists(destination) || Directory.Exists(destination)))
                    return CopyResult.Exists;

                CopyDirectory(source, destination, overwrite);
                return CopyResult.Success;
            }

            _logger.LogError($"Copy: source '{source}' does not exist");
            return CopyResult.Error;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Copy: '{source}' -> '{destination}': {ex.Message}");
            return CopyResult.Error;
        }
    }

    public CopyResult Move(string source, string destination, bool overwrite)
    {
        var result = Copy(source, destination, overwrite);
        if (result is not CopyResult.Success)
            return result;

        Delete(source);

        return CopyResult.Success;
    }

    public CopyResult Rename(string source, string destination, bool overwrite)
    {
        try
        {
            if (!File.Exists(source) && !Directory.Exists(source))
            {
                _logger.LogError($"Rename: source '{source}' does not exist");
                return CopyResult.Error;
            }

            if (!overwrite && (File.Exists(destination) || Directory.Exists(destination)))
                return CopyResult.Exists;

            // Never delete an existing directory to make room for a rename: its contents would be lost.
            if (Directory.Exists(destination))
                return CopyResult.Exists;

            if (File.Exists(source))
            {
                File.Move(source, destination, overwrite);
                return CopyResult.Success;
            }

            Directory.Move(source, destination);
            return CopyResult.Success;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError($"Rename: '{source}' -> '{destination}': {ex.Message}");
            return CopyResult.Error;
        }
    }

    private static void CopyDirectory(string source, string destination, bool overwrite)
    {
        Directory.CreateDirectory(destination);

        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite);

        foreach (var directory in Directory.GetDirectories(source))
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)), overwrite);
    }

    private static ulong SafeSize(FileSystemInfo info)
    {
        try
        {
            return (ulong)((FileInfo)info).Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
