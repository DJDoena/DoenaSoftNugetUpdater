using System.Xml.Linq;

namespace DoenaSoft.NugetUpdater.Models;

internal sealed class PackageRef(XElement element)
{
    // Handles both PackageReference (Include/Version) and packages.config (id/version)
    public string PackageId
        => element.Attribute("Include")?.Value ?? element.Attribute("id")?.Value ?? string.Empty;

    public string CurrentVersion
        => element.Attribute("Version")?.Value ?? element.Attribute("version")?.Value ?? string.Empty;

    public void SetVersion(string version)
    {
        if (element.Attribute("Version") != null)
        {
            element.SetAttributeValue("Version", version);
        }
        else
        {
            element.SetAttributeValue("version", version);
        }
    }
}
