using System.Xml.Linq;

namespace DoenaSoft.NugetUpdater.Writing;

/// <summary>
/// Saves an <see cref="XDocument"/> representing a .csproj/.vbproj file in-place,
/// formatted with tab indentation and CRLF line endings, inserting blank lines between
/// top-level nodes, without a UTF-8 BOM.
/// </summary>
internal sealed class ProjectDocumentWriter : XmlDocumentWriter
{
    public ProjectDocumentWriter(string filePath)
        : base(filePath)
    {
    }

    public override void Save(XDocument doc)
    {
        var formattedXml = Generate(doc);

        var xmlLines = SplitLines(formattedXml);

        var trimmedXmlLines = TrimTrailingEmptyLines(xmlLines);

        var linesToWrite = InsertBlankLinesBetweenTopLevelNodes(trimmedXmlLines);

        this.Write(linesToWrite);
    }

    // Removes trailing empty lines so that the single CRLF the base Write() adds after
    // every line is the only line break following the closing root tag.
    private static IEnumerable<string> TrimTrailingEmptyLines(IEnumerable<string> lines)
    {
        var lineList = lines.ToList();

        var lastNonEmptyIndex = lineList.FindLastIndex(line => line.Length > 0);

        var result = lineList.Take(lastNonEmptyIndex + 1);

        return result;
    }

    // Inserts a blank line before every direct child node of the root <Project> element
    // (lines indented with a single tab that start a new element) and before the closing
    // </Project> tag.
    private static List<string> InsertBlankLinesBetweenTopLevelNodes(IEnumerable<string> lines)
    {
        const char TagOpening = '<';

        const string TagClosing = "</";

        var result = new List<string>();

        var hasEmittedTopLevelChild = false;

        var hasEmittedRootOpeningTag = false;

        foreach (var line in lines)
        {
            var trimmedLine = line.TrimStart(Tab);

            var leadingTabCount = line.Length - trimmedLine.Length;

            var isRootClosingTag = leadingTabCount == 0 && trimmedLine.StartsWith(TagClosing);

            var isRootOpeningTag = leadingTabCount == 0
                && trimmedLine.StartsWith(TagOpening)
                && !trimmedLine.StartsWith(TagClosing);

            var isTopLevelNodeStart = leadingTabCount == 1
                && trimmedLine.StartsWith(TagOpening)
                && !trimmedLine.StartsWith(TagClosing);

            if ((hasEmittedTopLevelChild || hasEmittedRootOpeningTag)
                && (isRootClosingTag || isTopLevelNodeStart)
                && result.Count > 0
                && result[^1].Length > 0)
            {
                result.Add(string.Empty);
            }

            if (isRootOpeningTag)
            {
                hasEmittedRootOpeningTag = true;
            }

            if (isTopLevelNodeStart)
            {
                hasEmittedTopLevelChild = true;
            }

            result.Add(line);
        }

        return result;
    }
}
