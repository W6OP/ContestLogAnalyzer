using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

// Writes "HQP 2026 compared with the official run.docx" from the markdown file of
// the same name. Usage: MakeComparison <out.docx> <in.md>. Build and run with
// MakeDocs.ps1. Reads the markdown that file uses: # title, ## and ### headings,
// paragraphs, "- " bullets (two levels, lines continued by indenting), tables,
// and **bold** and `code` inside text.
static class MakeComparison
{
    static Body body;
    static Numbering numbering;

    static int Main(string[] args)
    {
        string path = args[0];
        string[] lines = File.ReadAllLines(args[1], Encoding.UTF8);

        using (WordprocessingDocument doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = doc.AddMainDocumentPart();
            main.Document = new Document(body = new Body());
            AddStyles(main);
            AddNumbering(main);
            Content(lines);
            body.Append(new SectionProperties(
                new PageSize { Width = 12240, Height = 15840 },
                new PageMargin { Top = 1080, Bottom = 1080, Left = 1080, Right = 1080, Header = 720, Footer = 720, Gutter = 0 }));
            main.Document.Save();
        }

        using (WordprocessingDocument doc = WordprocessingDocument.Open(path, false))
        {
            var errors = new OpenXmlValidator(FileFormatVersions.Office2016).Validate(doc).ToList();
            foreach (var e in errors.Take(10)) Console.WriteLine("VALIDATION: " + e.Description + " at " + e.Path?.XPath);
            Console.WriteLine(errors.Count == 0 ? "valid" : errors.Count + " validation errors");
            return errors.Count == 0 ? 0 : 1;
        }
    }

    // ---------------------------------------------------------------- markdown

    static void Content(string[] lines)
    {
        StringBuilder text = null;   // the paragraph or list item being read
        int level = -1;              // -1 a paragraph, 0 or 1 a list item
        List<string> table = new List<string>();

        void Flush()
        {
            if (text != null)
            {
                if (level < 0) Para(text.ToString()); else Bullet(text.ToString(), level);
                text = null;
            }
            if (table.Count > 0)
            {
                MarkdownTable(table);
                table.Clear();
            }
        }

        foreach (string raw in lines)
        {
            string line = raw.TrimEnd();

            if (line.StartsWith("|"))
            {
                if (text != null) Flush();
                table.Add(line);
                continue;
            }
            if (table.Count > 0) Flush();

            if (line.Length == 0) { Flush(); continue; }

            if (line.StartsWith("# ")) { Flush(); Title(line.Substring(2)); continue; }
            if (line.StartsWith("## ")) { Flush(); H1(line.Substring(3)); continue; }
            if (line.StartsWith("### ")) { Flush(); H2(line.Substring(4)); continue; }

            Match item = Regex.Match(line, @"^( *)- (.*)$");
            if (item.Success)
            {
                Flush();
                level = item.Groups[1].Value.Length >= 2 ? 1 : 0;
                text = new StringBuilder(item.Groups[2].Value);
                continue;
            }

            if (text != null)
            {
                // a continued paragraph or list item
                text.Append(' ').Append(line.Trim());
            }
            else
            {
                level = -1;
                text = new StringBuilder(line.Trim());
            }
        }

        Flush();
    }

    static void MarkdownTable(List<string> rows)
    {
        List<string[]> cells = rows
            .Select(r => r.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray())
            .ToList();

        // the separator row says which columns are right-aligned
        bool[] right = new bool[cells[0].Length];
        if (cells.Count > 1 && cells[1].All(c => Regex.IsMatch(c, @"^:?-+:?$")))
        {
            for (int i = 0; i < right.Length && i < cells[1].Length; i++) right[i] = cells[1][i].EndsWith(":");
            cells.RemoveAt(1);
        }

        int total = 10080;
        int[] widths = Enumerable.Repeat(total / right.Length, right.Length).ToArray();
        if (right.Length == 5) widths = new[] { 1900, 1700, 2160, 2160, 2160 };

        Table(widths, right, cells[0], cells.Skip(1).ToArray());
    }

    // ---------------------------------------------------------------- writing

    static void Title(string text) => body.Append(P("Title", text));
    static void H1(string text) => body.Append(P("Heading1", text));
    static void H2(string text) => body.Append(P("Heading2", text));
    static void Para(string text) => body.Append(P(null, text));

    static void Bullet(string text, int level = 0)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = level }, new NumberingId { Val = 1 }));
        body.Append(p);
    }

    // a table with a shaded heading row that repeats on each page; widths in twips
    static void Table(int[] widths, bool[] right, string[] heading, params string[][] rows)
    {
        Table table = new Table();
        table.Append(new TableProperties(
            new TableWidth { Width = widths.Sum().ToString(), Type = TableWidthUnitValues.Dxa },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "A6A6A6" }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(
                new TopMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                new TableCellLeftMargin { Width = 90, Type = TableWidthValues.Dxa },
                new BottomMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                new TableCellRightMargin { Width = 90, Type = TableWidthValues.Dxa })));

        TableGrid grid = new TableGrid();
        foreach (int w in widths) grid.Append(new GridColumn { Width = w.ToString() });
        table.Append(grid);

        table.Append(Row(widths, right, heading, true));
        foreach (string[] row in rows) table.Append(Row(widths, right, row, false));

        body.Append(table);
        body.Append(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = "0", After = "60" })));
    }

    static TableRow Row(int[] widths, bool[] right, string[] cells, bool heading)
    {
        TableRow row = new TableRow();
        if (heading) row.Append(new TableRowProperties(new TableHeader(), new CantSplit()));
        else row.Append(new TableRowProperties(new CantSplit()));

        for (int i = 0; i < widths.Length; i++)
        {
            TableCellProperties props = new TableCellProperties(new TableCellWidth { Width = widths[i].ToString(), Type = TableWidthUnitValues.Dxa });
            if (heading) props.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "D9E2F3" });
            string cell = i < cells.Length ? cells[i] : "";
            Paragraph p = P("TableText", heading ? "**" + cell + "**" : cell);
            if (right[i]) p.ParagraphProperties.Append(new Justification { Val = JustificationValues.Right });
            row.Append(new TableCell(props, p));
        }

        return row;
    }

    // text with **bold** and `code` parts
    static Paragraph P(string style, string text)
    {
        Paragraph p = new Paragraph(new ParagraphProperties());
        if (style != null) p.ParagraphProperties.Append(new ParagraphStyleId { Val = style });

        foreach (string part in Regex.Split(text, @"(\*\*[^*]+\*\*|`[^`]+`)"))
        {
            if (part.Length == 0) continue;
            bool bold = part.StartsWith("**") && part.EndsWith("**") && part.Length > 4;
            bool code = part.StartsWith("`") && part.EndsWith("`") && part.Length > 2;
            string t = bold ? part.Substring(2, part.Length - 4) : code ? part.Substring(1, part.Length - 2) : part;

            // bold text may itself hold `code`
            foreach (string piece in bold ? Regex.Split(t, @"(`[^`]+`)") : new[] { t })
            {
                if (piece.Length == 0) continue;
                bool pieceCode = code || (piece.StartsWith("`") && piece.EndsWith("`") && piece.Length > 2);
                string pt = !code && pieceCode ? piece.Substring(1, piece.Length - 2) : piece;

                Run r = new Run();
                if (bold || pieceCode)
                {
                    RunProperties rp = new RunProperties();
                    if (pieceCode) rp.Append(new RunFonts { Ascii = "Consolas", HighAnsi = "Consolas", ComplexScript = "Consolas" });
                    if (bold) rp.Append(new Bold());
                    if (pieceCode) rp.Append(new Color { Val = "1F3864" }, new FontSize { Val = "20" }, new FontSizeComplexScript { Val = "20" });
                    r.Append(rp);
                }
                r.Append(new Text(pt) { Space = SpaceProcessingModeValues.Preserve });
                p.Append(r);
            }
        }

        return p;
    }

    // ---------------------------------------------------------------- styles

    static void AddStyles(MainDocumentPart main)
    {
        StyleDefinitionsPart part = main.AddNewPart<StyleDefinitionsPart>();
        Styles styles = new Styles(
            new DocDefaults(
                new RunPropertiesDefault(new RunPropertiesBaseStyle(
                    new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri", ComplexScript = "Calibri", EastAsia = "Calibri" },
                    new FontSize { Val = "22" }, new FontSizeComplexScript { Val = "22" },
                    new Languages { Val = "en-US" })),
                new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(
                    new SpacingBetweenLines { After = "120", Line = "264", LineRule = LineSpacingRuleValues.Auto }))));

        styles.Append(Style("Normal", "Normal", null, true));
        styles.Append(Style("Title", "Title", "Normal", false,
            new ParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = "0", After = "80" }),
            new RunProperties(new Bold(), new Color { Val = "1F3864" }, new FontSize { Val = "40" }, new FontSizeComplexScript { Val = "40" })));
        styles.Append(Style("Subtitle", "Subtitle", "Normal", false,
            new ParagraphProperties(
                new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = 6, Space = 8, Color = "8EAADB" }), new SpacingBetweenLines { Before = "0", After = "240" }),
            new RunProperties(new Color { Val = "595959" }, new FontSize { Val = "24" }, new FontSizeComplexScript { Val = "24" })));
        styles.Append(Style("Heading1", "heading 1", "Normal", false,
            new ParagraphProperties(new KeepNext(), new KeepLines(), new SpacingBetweenLines { Before = "320", After = "120" }, new OutlineLevel { Val = 0 }),
            new RunProperties(new Bold(), new Color { Val = "1F3864" }, new FontSize { Val = "28" }, new FontSizeComplexScript { Val = "28" })));
        styles.Append(Style("Heading2", "heading 2", "Normal", false,
            new ParagraphProperties(new KeepNext(), new KeepLines(), new SpacingBetweenLines { Before = "220", After = "80" }, new OutlineLevel { Val = 1 }),
            new RunProperties(new Bold(), new Color { Val = "2F5496" }, new FontSize { Val = "24" }, new FontSizeComplexScript { Val = "24" })));
        styles.Append(Style("ListParagraph", "List Paragraph", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "80" }, new ContextualSpacing())));
        styles.Append(Style("TableText", "Table Text", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { Before = "0", After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto }),
            new RunProperties(new FontSize { Val = "19" }, new FontSizeComplexScript { Val = "19" })));
        part.Styles = styles;
    }

    static Style Style(string id, string name, string basedOn, bool isDefault, ParagraphProperties pp = null, RunProperties rp = null)
    {
        Style s = new Style { Type = StyleValues.Paragraph, StyleId = id, Default = isDefault ? true : (bool?)null };
        s.Append(new StyleName { Val = name });
        if (basedOn != null) s.Append(new BasedOn { Val = basedOn });
        s.Append(new PrimaryStyle());
        if (pp != null) s.Append(new StyleParagraphProperties(pp.ChildElements.Select(c => c.CloneNode(true))));
        if (rp != null) s.Append(new StyleRunProperties(rp.ChildElements.Select(c => c.CloneNode(true))));
        return s;
    }

    // ---------------------------------------------------------------- lists

    static void AddNumbering(MainDocumentPart main)
    {
        NumberingDefinitionsPart part = main.AddNewPart<NumberingDefinitionsPart>();

        AbstractNum bullets = new AbstractNum { AbstractNumberId = 1 };
        bullets.Append(new MultiLevelType { Val = MultiLevelValues.HybridMultilevel });
        bullets.Append(Level(0, NumberFormatValues.Bullet, "•", "Calibri", 360));
        bullets.Append(Level(1, NumberFormatValues.Bullet, "–", "Calibri", 720));

        AbstractNum numbers = new AbstractNum { AbstractNumberId = 2 };
        numbers.Append(new MultiLevelType { Val = MultiLevelValues.HybridMultilevel });
        numbers.Append(Level(0, NumberFormatValues.Decimal, "%1.", null, 360));

        part.Numbering = numbering = new Numbering(bullets, numbers,
            new NumberingInstance(new AbstractNumId { Val = 1 }) { NumberID = 1 },
            new NumberingInstance(new AbstractNumId { Val = 2 }) { NumberID = 2 });
    }

    static Level Level(int level, NumberFormatValues format, string text, string font, int indent)
    {
        Level l = new Level { LevelIndex = level };
        l.Append(new StartNumberingValue { Val = 1 });
        l.Append(new NumberingFormat { Val = format });
        l.Append(new LevelText { Val = text });
        l.Append(new LevelJustification { Val = LevelJustificationValues.Left });
        l.Append(new PreviousParagraphProperties(new Indentation { Left = (indent + 0).ToString(), Hanging = "360" }));
        if (font != null)
        {
            l.Append(new NumberingSymbolRunProperties(new RunFonts { Ascii = font, HighAnsi = font }));
        }
        return l;
    }
}
