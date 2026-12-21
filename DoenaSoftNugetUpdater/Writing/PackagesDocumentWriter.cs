using System.Xml.Linq;

namespace DoenaSoft.NugetUpdater.Writing;

/// <summary>
/// Saves an <see cref="XDocument"/> representing a packages.config file in-place,
/// formatted with tab indentation and CRLF line endings, without a UTF-8 BOM.
/// Unlike <see cref="ProjectDocumentWriter"/>, no blank lines are inserted between
/// top-level nodes.
/// </summary>
internal sealed class PackagesDocumentWriter : XmlDocumentWriter
{
    public PackagesDocumentWriter(string filePath)
        : base(filePath)
    {
    }

    public override void Save(XDocument doc)
    {
        var formattedXml = Generate(doc);

        var lines = SplitLines(formattedXml);

        this.Write(lines);
    }
}
