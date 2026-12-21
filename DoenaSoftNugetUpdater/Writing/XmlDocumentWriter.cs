using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DoenaSoft.NugetUpdater.Writing;

/// <summary>
/// Common base class for saving an <see cref="XDocument"/> in-place, preserving the
/// original XML declaration (or its absence), formatting with tab indentation and CRLF
/// line endings, and without adding a UTF-8 BOM. Derived classes control the file-specific
/// layout (e.g. whether blank lines are inserted between top-level nodes).
/// </summary>
internal abstract partial class XmlDocumentWriter
{
    protected const char Tab = '\t';

    protected const string LineFeed = "\n";

    protected const string CarriageReturnLineFeed = "\r\n";

    private readonly string _filePath;

    protected XmlDocumentWriter(string filePath)
    {
        _filePath = filePath;
    }

    public abstract void Save(XDocument doc);

    protected static string Generate(XDocument document)
    {
        // Whitespace-only text nodes are preserved when the document was loaded with
        // LoadOptions.PreserveWhitespace. Left in place, they cause the XmlWriter to replay
        // the original file's indentation instead of applying a consistent tab-per-depth
        // indentation, which breaks downstream formatting logic that counts leading tabs.
        var whitespaceOnlyTextNodes = document.Descendants()
            .Nodes()
            .OfType<XText>()
            .Where(text => string.IsNullOrWhiteSpace(text.Value))
            .ToList();

        foreach (var textNode in whitespaceOnlyTextNodes)
        {
            textNode.Remove();
        }

        var settings = new XmlWriterSettings()
        {
            Indent = true,
            IndentChars = Tab.ToString(),
            OmitXmlDeclaration = document.Declaration is null,
            NewLineChars = CarriageReturnLineFeed,
        };

        string formattedXml;
        using (var stringWriter = new StringWriter())
        {
            // The XmlWriter must be disposed before the StringWriter content can be read.
            using (var xmlWriter = XmlWriter.Create(stringWriter, settings))
            {
                document.Save(xmlWriter);
            }

            formattedXml = stringWriter.ToString();
        }

        // XmlWriter derives the declared encoding from the StringWriter (UTF-16). Since
        // Write() always persists UTF-8 without a BOM, normalize the declaration to match.
        if (document.Declaration is not null)
        {
            formattedXml = EncodingRegex().Replace(formattedXml, "$1\"utf-8\"");
        }

        return formattedXml;
    }

    protected static string[] SplitLines(string formattedXml)
    {
        var lines = formattedXml.Split([CarriageReturnLineFeed, LineFeed], StringSplitOptions.None);

        return lines;
    }

    /// <summary>
    /// Writes the given lines to the file using UTF-8 without a BOM and CRLF line endings.
    /// </summary>
    protected void Write(IReadOnlyList<string> lines)
    {
        using var fs = new FileStream(_filePath, FileMode.Create, FileAccess.Write, FileShare.None);

        using var sw = new StreamWriter(fs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        foreach (var line in lines)
        {
            sw.Write(line);

            sw.Write(CarriageReturnLineFeed);
        }
    }

    [GeneratedRegex(@"^(<\?xml[^>]*\bencoding=)""[^""]*""")]
    private static partial Regex EncodingRegex();
}
