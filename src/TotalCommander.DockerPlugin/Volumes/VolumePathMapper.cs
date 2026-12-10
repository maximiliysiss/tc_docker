using System;

namespace TotalCommander.DockerPlugin.Volumes;

public static class VolumePathMapper
{
    public const string DockerDataRoot = @"\\wsl.localhost\docker-desktop\mnt\docker-desktop-disk\data\docker";

    private const string MountpointPrefix = "/var/lib/docker";

    public static string ToWindowsPath(string mountpoint)
    {
        if (!mountpoint.StartsWith(MountpointPrefix, StringComparison.Ordinal))
            throw new ArgumentException($"Mountpoint '{mountpoint}' is outside '{MountpointPrefix}'.", nameof(mountpoint));

        var relative = mountpoint[MountpointPrefix.Length..].Replace('/', '\\');

        return DockerDataRoot + relative;
    }
}
