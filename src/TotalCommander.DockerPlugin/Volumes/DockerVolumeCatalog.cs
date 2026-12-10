using System;
using System.Collections.Generic;
using System.Linq;
using TotalCommander.Plugin.Shared.Infrastructure.Logger;
using Console = TotalCommander.Plugin.Infrastructure.Console.Console;

namespace TotalCommander.DockerPlugin.Volumes;

public sealed class DockerVolumeCatalog : IVolumeCatalog
{
    private readonly Console _console = new("docker");

    private readonly ILogger _logger = new TraceLogger("volumes.log");

    public IEnumerable<VolumeLocation> List()
    {
        // One call: names and mountpoints together. Passing names back to `inspect` would hit the
        // command-line length limit with many volumes and would race with volumes removed in between.
        string[] commands =
        [
            "volume",
            "ls",
            "--format",
            "{{.Name}}|{{.Mountpoint}}"
        ];

        var output = _console.Execute(commands);

        return DockerVolumeCatalogParser.Parse(output, _logger).ToList();
    }
}

public static class DockerVolumeCatalogParser
{
    private const char Separator = '|';

    public static IEnumerable<VolumeLocation> Parse(string? inspectOutput, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(inspectOutput))
            return [];

        var result = new List<VolumeLocation>();

        foreach (var line in inspectOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(Separator, 2);
            if (parts is not [var name, var mountpoint])
                continue;

            try
            {
                result.Add(new VolumeLocation(name, VolumePathMapper.ToWindowsPath(mountpoint)));
            }
            catch (ArgumentException ex)
            {
                logger?.LogError($"Parse: skipping volume '{name}': {ex.Message}");
            }
        }

        return result;
    }
}
