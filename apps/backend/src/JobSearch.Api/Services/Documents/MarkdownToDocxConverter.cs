using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace JobSearch.Api.Services.Documents;

public class MarkdownToDocxConverter : IMarkdownToDocxConverter
{
    private static readonly Regex ControlCharsRegex = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F]", RegexOptions.Compiled);

    public byte[] Convert(string markdown)
    {
        using var memoryStream = new MemoryStream();
        using (var wordDocument = WordprocessingDocument.Create(memoryStream, WordprocessingDocumentType.Document, true))
        {
            var mainPart = wordDocument.AddMainDocumentPart();
            mainPart.Document = new Document();
            var body = new Body();
            mainPart.Document.AppendChild(body);

            AddStyles(mainPart);

            var lines = markdown.Replace("\r\n", "\n").Split('\n');
            foreach (var rawLine in lines)
            {
                var line = rawLine.TrimEnd();

                if (string.IsNullOrWhiteSpace(line))
                {
                    body.AppendChild(new Paragraph());
                    continue;
                }

                if (line.StartsWith("### "))
                {
                    body.AppendChild(CreateHeading(line[4..].Trim(), "Heading3"));
                }
                else if (line.StartsWith("## "))
                {
                    body.AppendChild(CreateHeading(line[3..].Trim(), "Heading2"));
                }
                else if (line.StartsWith("# "))
                {
                    body.AppendChild(CreateHeading(line[2..].Trim(), "Heading1"));
                }
                else if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    body.AppendChild(CreateBulletParagraph(line[2..].Trim()));
                }
                else if (Regex.IsMatch(line, @"^\d+\.\s"))
                {
                    var match = Regex.Match(line, @"^\d+\.\s(.*)$");
                    body.AppendChild(CreateBulletParagraph(match.Groups[1].Value.Trim()));
                }
                else
                {
                    body.AppendChild(CreateParagraph(line));
                }
            }

            mainPart.Document.Save();
        }

        return memoryStream.ToArray();
    }

    private static void AddStyles(MainDocumentPart mainPart)
    {
        var stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();
        var styles = new Styles();

        styles.Append(CreateHeadingStyle("Heading1", "Heading 1", "2E74B5", 32));
        styles.Append(CreateHeadingStyle("Heading2", "Heading 2", "2E74B5", 26));
        styles.Append(CreateHeadingStyle("Heading3", "Heading 3", "1F4E79", 22));

        styles.Save(stylesPart);
    }

    private static Style CreateHeadingStyle(string styleId, string styleName, string color, int sizeHalfPoints)
    {
        return new Style(
            new StyleName { Val = styleName },
            new BasedOn { Val = "Normal" },
            new NextParagraphStyle { Val = "Normal" },
            new StyleParagraphProperties(
                new SpacingBetweenLines { Before = "240", After = "120" }
            ),
            new StyleRunProperties(
                new Bold(),
                new Color { Val = color },
                new RunFonts { Ascii = "Calibri" },
                new FontSize { Val = sizeHalfPoints.ToString() }
            )
        )
        {
            Type = StyleValues.Paragraph,
            StyleId = styleId,
            CustomStyle = true
        };
    }

    private static Paragraph CreateHeading(string text, string styleId)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(new ParagraphStyleId { Val = styleId })
        );

        AppendFormattedRuns(paragraph, text);
        return paragraph;
    }

    private static Paragraph CreateParagraph(string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { After = "120" }
            )
        );

        AppendFormattedRuns(paragraph, text);
        return paragraph;
    }

    private static Paragraph CreateBulletParagraph(string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new ParagraphStyleId { Val = "ListParagraph" },
                new Indentation { Left = "360", Hanging = "180" },
                new SpacingBetweenLines { After = "80" }
            )
        );

        var bulletRun = new Run(new Text("• ") { Space = SpaceProcessingModeValues.Preserve });
        paragraph.AppendChild(bulletRun);

        AppendFormattedRuns(paragraph, text);
        return paragraph;
    }

    private static void AppendFormattedRuns(Paragraph paragraph, string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        foreach (var (segText, bold, italic) in ParseInline(text))
        {
            if (string.IsNullOrEmpty(segText))
                continue;

            var clean = SanitizeForXml(segText);
            var run = new Run();
            if (bold || italic)
            {
                var runProps = new RunProperties();
                if (bold) runProps.Append(new Bold());
                if (italic) runProps.Append(new Italic());
                run.AppendChild(runProps);
            }
            run.AppendChild(new Text(clean) { Space = SpaceProcessingModeValues.Preserve });
            paragraph.AppendChild(run);
        }
    }

    private static IEnumerable<(string Text, bool Bold, bool Italic)> ParseInline(string input)
    {
        var segments = new List<(string, bool, bool)>();
        var buffer = new System.Text.StringBuilder();
        var i = 0;
        var n = input.Length;

        void Flush(bool bold, bool italic)
        {
            if (buffer.Length == 0) return;
            segments.Add((buffer.ToString(), bold, italic));
            buffer.Clear();
        }

        while (i < n)
        {
            if (i + 1 < n && input[i] == '*' && input[i + 1] == '*')
            {
                var end = input.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    Flush(false, false);
                    segments.Add((input.Substring(i + 2, end - (i + 2)), true, false));
                    i = end + 2;
                    continue;
                }
            }
            else if (input[i] == '*' && (i == 0 || input[i - 1] != '*'))
            {
                var end = i + 1;
                while (end < n && input[end] != '*') end++;
                if (end < n && end > i + 1 && (end + 1 >= n || input[end + 1] != '*'))
                {
                    Flush(false, false);
                    segments.Add((input.Substring(i + 1, end - (i + 1)), false, true));
                    i = end + 1;
                    continue;
                }
            }

            buffer.Append(input[i]);
            i++;
        }

        Flush(false, false);
        return segments;
    }

    private static string SanitizeForXml(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        return ControlCharsRegex.Replace(text, string.Empty);
    }
}
