using System;
using System.Linq;

namespace TotalCommander.DockerPlugin.Volumes;

public sealed record VolumePath(string? VolumeName, string RelativePath)
{
    public const string RootSegment = "volumes";

    private const char Separator = '\\';

    private const StringSplitOptions Options = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

    public static bool IsVolumePath(string path)
    {
        var first = path.Split(Separator, Options).FirstOrDefault();

        return string.Equals(first, RootSegment, StringComparison.OrdinalIgnoreCase);
    }

    public static VolumePath Parse(string path)
    {
        var parts = path.Split(Separator, Options);

        if (parts.Length < 2)
            return new VolumePath(null, string.Empty);

        var relative = string.Join(Separator, parts.Skip(2));

        return new VolumePath(parts[1], relative);
    }
}
