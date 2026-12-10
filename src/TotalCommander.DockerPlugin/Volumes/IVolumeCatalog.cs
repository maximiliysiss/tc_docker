using System.Collections.Generic;

namespace TotalCommander.DockerPlugin.Volumes;

public interface IVolumeCatalog
{
    IEnumerable<VolumeLocation> List();
}
