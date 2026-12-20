using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

// Writes "User manual.docx". Usage: MakeUserManual <out.docx> <images folder>. The screenshots are in Docs\Images. Build and run with MakeDocs.ps1.
static class MakeUserManual
{
    const string Version = "3.0.19";

    static Body body;
    static Numbering numbering;
    static int nextNumberId = 3;
    static int section;
    static List<string> headings = new List<string>();
    static MainDocumentPart mainPart;
    static string imageFolder;
    static uint pictureId;

    static int Main(string[] args)
    {
        string path = args[0];
        imageFolder = args[1];

        // first pass: collect the section headings for the contents list
        body = new Body();
        numbering = new Numbering();
        Content(false);
        section = 0;

        using (WordprocessingDocument doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = mainPart = doc.AddMainDocumentPart();
            main.Document = new Document(body = new Body());
            AddStyles(main);
            AddNumbering(main);
            Content(true);
            body.Append(new SectionProperties(
                new FooterReference { Type = HeaderFooterValues.Default, Id = AddFooter(main) },
                new PageSize { Width = 12240, Height = 15840 },
                new PageMargin { Top = 1440, Bottom = 1440, Left = 1440, Right = 1440, Header = 720, Footer = 720, Gutter = 0 }));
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

    // ---------------------------------------------------------------- content

    static void Content(bool contents)
    {
        Title("Contest Log Analyzer user manual");
        Subtitle("How to check and score Hawaii QSO Party and CW Open logs with the W6OP Contest Log Analyzer " + Version + ". December 2026.");

        if (contents)
        {
            Para("**Contents**");
            for (int i = 0; i < headings.Count; i++) Contents((i + 1) + ". " + headings[i]);
        }

        // 1 --------------------------------------------------------------
        H1("What the analyzer does");
        Para("The Contest Log Analyzer checks and scores the logs sent in for a contest. It supports two contests: the **Hawaii QSO Party** (HQP) and the **CW Open** (each of its three sessions is scored on its own).");
        Para("Give it a folder of Cabrillo logs and it:");
        Bullet("works out the contest, the year and the CW Open session from the logs;");
        Bullet("checks each log's header and QSO lines, and shows which logs need attention;");
        Bullet("matches every QSO against the other station's log, when there is one, and rejects the QSOs that fail (busted calls, not in the other log, wrong exchange, dupes and so on);");
        Bullet("scores every log and writes a score sheet (CSV and PDF) and a report for each log listing its rejected QSOs and why.");
        Para("It never changes the logs it is given. Corrections are made to copies, and every result goes into an output folder you choose.");

        // 2 --------------------------------------------------------------
        H1("Installing");
        Steps(
            "Download **ContestLogAnalyzerSetup.msi** from the Releases page: github.com/W6OP/ContestLogAnalyzer/releases (the newest release is at the top, marked Latest).",
            "Run it and follow the installer. It replaces any earlier version, 2.x or 3.0, and keeps your settings, such as the output folders.",
            "Start **Contest Log Analyzer** from the Start menu.");
        Para("The title bar shows the version, for example W6OP Contest Log Analyzer (" + Version + ".0). Only one copy runs at a time: starting it again brings the open window to the front.");

        // 3 --------------------------------------------------------------
        H1("What you need before you start");
        Bullet("**A folder of logs.** Put all the Cabrillo logs for the contest (.log files) in one folder. For the CW Open, one folder can hold every session's logs or one session's; the session is worked out from the QSO times.");
        Bullet("**For the HQP, a Hawaii call list.** A file named like **2026_HiCalls.csv** in the log folder, with one Hawai'i station per line and its district, for example AB7RT,PRL. The HQP logs can't be loaded without it; if the folder has none, the analyzer asks you to choose the file.");
        Bullet("**A bad call list, if you have one.** A file named like **2026BadGood.csv** in the log folder, with one busted call per line followed by the right call, for example AH6T,AH6V. A QSO with a busted call on the list is rejected. If the folder has none, the analyzer asks once whether you want to choose one; choose No to go on without it.");
        Bullet("**For the HQP, a QRZ.com logon.** The analyzer looks calls up on QRZ.com, for example to find the state or province of a station that sent a grid square. It asks for the logon when you open HQP logs and can save it in Windows Credential Manager so you aren't asked again. The CW Open doesn't need it.");
        Note("Keep the original logs somewhere safe and work from that folder or a copy. The analyzer only reads them, but a copy protects you from anything else.");

        // 4 --------------------------------------------------------------
        H1("Quick start");
        Steps(
            "**Load the logs:** drag the log folder onto the window, or click the drop area or **Load logs** and choose the folder.",
            "**Choose the output folder** the first time you load a contest's logs. The results go in a folder for the year inside it, such as HQP_2026.",
            "For the HQP, **log on to QRZ.com** if asked, and choose the Hawaii call list if it isn't in the log folder.",
            "**Check Log status.** Logs in amber or red need attention: double-click one to correct it, or clear its **Include** check box to leave it out.",
            "Click **Start log analysis**. The Analysis tab shows each log as it is checked.",
            "Click **Score contest logs**. The Scoring tab lists every log with its score.",
            "**Open the output folder** in File Explorer (Contest details shows where it is) to find the score sheets in Score and each log's report in Report.");

        // 5 --------------------------------------------------------------
        H1("The main window");
        Picture("Main window.png", "The main window when it opens: the drop area, Contest details, the three steps, Tools (QRZ.com logon, Calls as logged and Call lookup) and the tabs.");
        H2("Contest details");
        Para("The panel at the top right shows what the analyzer found in the logs: the **Contest**, **Session** (CW Open), **Year**, **Log folder**, **Output folder**, the number of **Logs** and **QSOs**, and the **Status**. Click **Output folder** to choose another one.");
        H2("The three steps");
        Para("**1 Load logs**, **2 Start log analysis** and **3 Score contest logs** run in order. A step is enabled only when it can run, and the current step is highlighted. The circular arrow next to Load logs (**Reload logs**) loads the same folder again, for example after you add a log to it.");
        H2("Tools");
        Bullet("**QRZ.com logon…** logs on to QRZ.com or changes the logon. Once QRZ.com accepts the logon the button turns green with a check mark and the call, for example ✓ QRZ.com: W6OP; hold the pointer over it to see which account.");
        Bullet("**Call lookup…** opens a small window for looking up one call on QRZ.com: type the call and press Enter. It shows the grid, the DXCC number and country, the location and the QRZ.com county, and for the HQP the district in the Hawaii call list once HQP logs are open. Press Esc to close it.");
        Picture("Call lookup.png", "Call lookup for KH6TU with the 2026 HQP logs open: what QRZ.com has for it, and its district in the Hawaii call list.", 3.6);
        Bullet("**Calls as logged** lists every call in the logs and what the other stations logged for it (see Calls as logged below).");
        H2("The tabs");
        Table(new[] { 2200, 7160 },
            new[] { "Tab", "What it shows" },
            new[] { "Log status", "Every log in the folder, whether it is included, and any problem found when it was read." },
            new[] { "Analysis", "Each log as it is analyzed, with its total and valid QSOs." },
            new[] { "Scoring", "Every log's call, operator, station, QSOs, multipliers, claimed score and actual score." },
            new[] { "Compare logs", "The QSOs between two stations, as each of their logs has them." },
            new[] { "Log search", "Every QSO, in every log, with a call you enter." },
            new[] { "Calls as logged", "Appears when you click the Calls as logged button." });
        Para("Click a column heading to sort by it; click again to reverse the order. The line at the bottom of the window says what the analyzer is doing, or what is needed next.");

        // 6 --------------------------------------------------------------
        H1("Loading logs");
        Para("When a folder is loaded, the analyzer reads every log, works out the contest, year and session, copies the logs to the output folder and lists them on **Log status**.");
        H2("What Log status shows");
        Bullet("**Include:** a check box for each log. Clear it to leave the log out of the analysis and scoring.");
        Bullet("**Status:** what was found. A log with no problem says so. A log in **amber** has something to note or review; a log in **red** has a problem that must be corrected, or the log left out, before analysis can start.");
        Bullet("A log that **can't be read** at all is left out automatically. It is copied to the Inspect folder with a .txt file saying why.");
        Bullet("A **check log** (CATEGORY-OPERATOR: CHECKLOG) is used to check the other logs but isn't scored.");
        Picture("Ready to analyze.png", "Log status for the 2026 HQP logs. KE8FT was corrected in the editor, so it loads from the Corrected folder; KN6BAZ-KH6 is amber because its header has no NAME: line, which in the HQP is only noted. Start log analysis is ready.");
        H2("Why Start log analysis stays disabled");
        Para("A yellow banner above the steps, and the line at the bottom of the window, give the reason. Usually a log that needs review is still included: correct it or clear its Include box. If most logs aren't for the HQP or the CW Open, or no contest or session is clear from the logs, correct the CONTEST: lines or the logs and reload.");
        Picture("Logs loaded, analysis blocked.png", "After loading: one log needs review, so the banner says analysis can't start yet and step 2 is blocked.");
        H2("Changing the output folder");
        Para("Click **Output folder** in Contest details. Each contest remembers its own folder. Changing it loads the logs again, so analysis and scoring must be run again.");

        // 7 --------------------------------------------------------------
        H1("Correcting a log");
        Para("You can correct a log in the analyzer instead of editing the file in another program.");
        Steps(
            "On **Log status**, double-click the log, or right-click it and choose **Edit log…**.",
            "The editor shows what is wrong above the text and selects the line to fix, such as a bad header line or the first QSO that needs review.",
            "Correct the text. **Find** searches the log; Previous and Next step through the matches, for example 3 of 12.",
            "Click **Save and check**. The log is checked again straight away and its line on Log status is updated.");
        Bullet("**The original log is never changed.** The corrected copy is saved in the **Corrected** folder of the output folder and is used every time the logs are loaded.");
        Bullet("To go back to the original, delete the corrected copy from the Corrected folder and click Reload logs.");
        Bullet("**Cancel** leaves the log as it was. Closing the editor with unsaved changes asks whether to save them.");
        Bullet("Correcting a log after analysis has started loads all the logs again, so analysis must be run again.");

        // 8 --------------------------------------------------------------
        H1("Analyzing the logs");
        Para("Click **Start log analysis**. Analysis takes a second or two; the Analysis tab lists each log with its total and valid QSOs.");
        Para("Every QSO is checked. A QSO that fails a check is **rejected**: it stays in the log but earns nothing, and the report for that log says why. The main checks are:");
        Bullet("**Time and band:** the QSO is inside the contest period and on a contest band (CW Open: CW only, in its session).");
        Bullet("**The other log:** when the other station sent a log, the QSO must be in it, with the same band and mode and within 10 minutes. If it isn't, it is rejected as **not in log** (a check log, which may hold only part of the operating, is the exception).");
        Bullet("**Busted call:** the call logged must be the call the other station sent, including any part after a /. Calls on the bad call list are rejected.");
        Bullet("**Exchange:** HQP: the location (district, state, province or DX) logged for the other station must be the one it sent. CW Open: the serial number and name must match.");
        Bullet("**Dupes:** a station worked again is a dupe and earns nothing. HQP: once per band and mode; CW Open: once per band in each session.");
        Bullet("**No log to check against:** when the other station sent no log, the location (HQP) or name (CW Open) is checked against what the other logs recorded for that station.");
        Para("The full rules are in **HQP log checking.docx** and **CW Open log checking.docx**.");

        // 9 --------------------------------------------------------------
        H1("Scoring");
        Para("Click **Score contest logs**. The Scoring tab lists every log with its score, and the score sheets and reports are written to the output folder. Check logs aren't scored.");
        Picture("Scoring.png", "The Scoring tab after scoring: each log's QSOs, multipliers, claimed score and actual score.");
        Table(new[] { 2200, 3580, 3580 },
            new[] { "", "Hawaii QSO Party", "CW Open" },
            new[] { "Points", "3 for each CW or digital QSO, 2 for each phone QSO", "1 for each QSO" },
            new[] { "Multipliers", "Hawai'i station: each different Hawai'i district, state, province and DX country worked, once for the contest (Hawai'i itself isn't one). Other stations: each Hawai'i district once per band, at most 84", "Each different call once in the session" },
            new[] { "Score", "Points × multipliers", "QSOs × multipliers" });
        Para("Only valid QSOs count. An **X-QSO** (marked X-QSO: in the log) earns nothing for the log that marked it, but still counts for the other station.");

        // 10 -------------------------------------------------------------
        H1("The results");
        Para("Everything goes in a folder for the contest and year inside the output folder, such as **HQP_2026**, or **CW_OPEN_2026** with a folder for each session.");
        Table(new[] { 2400, 6960 },
            new[] { "Folder or file", "What it holds" },
            new[] { "Score", "The score sheets: a CSV file to open in Excel and a PDF to publish, such as 2026 Hawaii QSO Party .pdf." },
            new[] { "Report", "One report for each log (AH7RF.rpt, for example): every rejected QSO with the reason and the other station's line, and the multipliers. Also Calls as logged workbooks you export." },
            new[] { "Review", "Logs that need review and the lines to look at, and Review.rpt: QSOs that count but are worth a look." },
            new[] { "Inspect", "Logs that couldn't be read, each with a .txt file saying why." },
            new[] { "Corrected", "Logs you corrected in the editor. These are used instead of the originals." },
            new[] { "Run info.txt", "Which version scored the logs and when, which logs were used, left out or corrected, and which call lists. The PDF score sheet also shows the version and time at the foot of each page." });
        H2("Reading a report");
        Para("Each rejected QSO is listed under its reason, for example:");
        Code("Not in log: the other station sent a log and this QSO is not in it",
             "QSO:  14044 CW 2026-08-23 0024 AH7RF 599 KOH WA6OUD 599 CA");
        Para("Dupes show the QSO that counted (First match) and the one ignored (Duplicate match).");

        // 11 -------------------------------------------------------------
        H1("Looking into a problem");
        H2("Compare logs");
        Para("Enter two call signs and click **Compare** to see the QSOs between them: first those in the first log, then those in the second, so a QSO missing from one log stands out. The logs must be analyzed first. **Open logs** opens the two logs read only, side by side, with the first QSO between them selected; with one call entered, just its log opens. Open logs needs the logs loaded, not analyzed.");
        Picture("Compare logs.png", "Compare logs for AH7RF and K6GHA: K6GHA logged a 40 m QSO at 0704 that isn't in AH7RF's log.");
        H2("Log search");
        Para("Enter a call sign in **Find QSOs with call sign** and click **Search** (or press Enter) to list every QSO with that call in every log: who logged it, the band, mode, time and the QSO line.");
        Picture("Log search.png", "Log search for AH6WP: every QSO with it, and the district each station logged.");
        H2("Calls as logged");
        Para("Click **Calls as logged** in Tools, before or after analysis. A Calls as logged tab opens with one row for each call in the logs:");
        Bullet("**Total:** how many QSOs have the call.");
        Bullet("**Locations** (CW Open: **Names**): each value the other stations logged, with how many times, for example KON (14), HI (5).");
        Bullet("**Logs:** which logs logged each value. Hover over a cut-off cell to read it all.");
        Para("Use it to spot problems by eye: a call worked once or twice may be busted, and a value logged once when everyone else logged another is probably a copying error.");
        Bullet("**Search calls or values** narrows the list as you type.");
        Bullet("**Only calls with more than one location** (CW Open: name) is the **location variation report**: it lists only the calls logged with more than one value, such as a station that moved, was miscopied or shares its call with another station. In the 2026 HQP that was 22 of 1,861 calls.");
        Bullet("**Export spreadsheet** saves the calls listed as an Excel workbook, in the Report folder unless you choose another place.");
        Picture("Calls as logged.png", "Calls as logged with Only calls with more than one location ticked: 22 of the 1,861 calls in the 2026 HQP logs, such as AH6WP.");
        Para("Clicking Calls as logged again refreshes the list; loading the logs again closes the tab.");

        // 12 -------------------------------------------------------------
        H1("Problems and answers");
        Table(new[] { 3400, 5960 },
            new[] { "Problem", "What to do" },
            new[] { "Start log analysis stays disabled", "Read the line at the bottom of the window. Correct the logs in red (double-click one) or clear their Include boxes." },
            new[] { "A log isn't listed, or says it couldn't be read", "Look in the Inspect folder: the .txt file next to the log says why. Correct the log, put it back in the log folder and click Reload logs." },
            new[] { "A CW Open log needs review: Sent name not in NAME:, or No operator name (NAME:)", "Every QSO must send the header NAME: or one word of it. Double-click the log and correct the NAME: line or the QSOs, or clear its Include box. The .txt file in the Review folder lists the QSOs." },
            new[] { "The HQP logs won't load", "Choose the Hawaii call list when asked (a file like 2026_HiCalls.csv), and log on to QRZ.com." },
            new[] { "QRZ.com lookups failed", "Check the internet connection and the logon: the QRZ.com button in Tools is green when logged on. Then run the analysis again. Run info.txt lists the failed lookups." },
            new[] { "A station's grid, country or county is in doubt", "Click Call lookup… in Tools, type the call and press Enter to see what QRZ.com has for it." },
            new[] { "A corrected log arrives after scoring", "Copy it into the log folder (or correct the log in the editor), click Reload logs, then analyze and score again." },
            new[] { "A score looks wrong", "Open the log's report in the Report folder to see every rejected QSO and why. Use Compare logs or Open logs to look at both sides of a QSO." },
            new[] { "Nothing happens when the analyzer is started", "It is already running: look for its window. Only one copy runs at a time." });

        // 13 -------------------------------------------------------------
        H1("Words used in this manual");
        Table(new[] { 2400, 6960 },
            new[] { "Word", "Meaning" },
            new[] { "Busted call", "A call logged wrongly, so it isn't the call the other station sent." },
            new[] { "Cabrillo", "The standard text format for contest logs: header lines such as CALLSIGN:, then one QSO: line for each contact." },
            new[] { "Check log", "A log sent to help check the others (CATEGORY-OPERATOR: CHECKLOG). It isn't scored." },
            new[] { "District", "One of the Hawai'i areas on the HQP Mult Map, such as KON or HIL." },
            new[] { "Dupe", "The same station worked again when it can't count again." },
            new[] { "Multiplier", "A state, province, country, district (HQP) or call (CW Open) that multiplies the points." },
            new[] { "Not in log", "The other station sent a log, but this QSO isn't in it." },
            new[] { "Rejected QSO", "A QSO that failed a check. It earns nothing and is listed in the log's report." },
            new[] { "X-QSO", "A QSO the operator marked as not to be counted (X-QSO: instead of QSO:)." });

        // 14 -------------------------------------------------------------
        H1("More information");
        Bullet("**HQP log checking.docx** and **CW Open log checking.docx** explain every check the analyzer makes for each contest.");
        Bullet("**What's new in 3.0.docx** lists what changed from the previous version.");
        Bullet("**Program flow.docx** is for programmers.");
        Para("All of them, and the newest installer, are on the Releases page: github.com/W6OP/ContestLogAnalyzer/releases.");
    }

    // ---------------------------------------------------------------- writing

    static void Title(string text) => body.Append(P("Title", text));
    static void Subtitle(string text) => body.Append(P("Subtitle", text));
    static void Para(string text) => body.Append(P(null, text));
    static void H2(string text) => body.Append(P("Heading2", text));
    static void Contents(string text) => body.Append(P("Contents", text));

    static void H1(string text)
    {
        section++;
        if (section > headings.Count) headings.Add(text);
        body.Append(P("Heading1", section + ". " + text));
    }

    static void Bullet(string text, int level = 0)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = level }, new NumberingId { Val = 1 }));
        body.Append(p);
    }

    // a numbered procedure, starting again at 1
    static void Steps(params string[] steps)
    {
        int id = nextNumberId++;
        numbering.Append(new NumberingInstance(new AbstractNumId { Val = 2 },
            new LevelOverride(new StartOverrideNumberingValue { Val = 1 }) { LevelIndex = 0 }) { NumberID = id });

        foreach (string step in steps)
        {
            Paragraph p = P("ListParagraph", step);
            p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = 0 }, new NumberingId { Val = id }));
            body.Append(p);
        }
    }

    static void Note(string text)
    {
        body.Append(P("Note", "**Tip:** " + text));
    }

    static void Code(params string[] lines)
    {
        foreach (string line in lines) body.Append(P("Code", line));
    }

    static void Table(int[] widths, string[] header, params string[][] rows)
    {
        Table table = new Table();
        table.Append(new TableProperties(
            new TableWidth { Width = widths.Sum().ToString(), Type = TableWidthUnitValues.Dxa },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(
                new TopMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                new TableCellLeftMargin { Width = 100, Type = TableWidthValues.Dxa },
                new BottomMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                new TableCellRightMargin { Width = 100, Type = TableWidthValues.Dxa })));

        TableGrid grid = new TableGrid();
        foreach (int w in widths) grid.Append(new GridColumn { Width = w.ToString() });
        table.Append(grid);

        table.Append(Row(widths, header, true));
        foreach (string[] row in rows) table.Append(Row(widths, row, false));

        body.Append(table);
        body.Append(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "0" })));
    }

    static TableRow Row(int[] widths, string[] cells, bool header)
    {
        TableRow tr = new TableRow();
        if (header) tr.Append(new TableRowProperties(new TableHeader(), new CantSplit()));
        else tr.Append(new TableRowProperties(new CantSplit()));

        for (int i = 0; i < cells.Length; i++)
        {
            TableCellProperties tcp = new TableCellProperties(new TableCellWidth { Width = widths[i].ToString(), Type = TableWidthUnitValues.Dxa });
            if (header) tcp.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DEEAF6" });
            Paragraph p = P("TableText", header ? "**" + cells[i] + "**" : cells[i]);
            tr.Append(new TableCell(tcp, p));
        }

        return tr;
    }

    // a screenshot from Docs\Images, the width of the text, with a caption under it
    static void Picture(string file, string caption, double inches = 6.5)
    {
        if (mainPart == null)
        {
            return; // the first pass only collects headings
        }

        string path = System.IO.Path.Combine(imageFolder, file);
        byte[] png = System.IO.File.ReadAllBytes(path);
        int pixelWidth = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
        int pixelHeight = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];

        ImagePart imagePart = mainPart.AddImagePart(ImagePartType.Png);
        using (var stream = new System.IO.MemoryStream(png)) imagePart.FeedData(stream);
        string relationshipId = mainPart.GetIdOfPart(imagePart);

        long width = (long)(inches * 914400); // EMUs: 914,400 an inch; the text is 6.5 inches wide
        long height = width * pixelHeight / pixelWidth;
        uint id = ++pictureId;

        Drawing drawing = new Drawing(
            new DW.Inline(
                new DW.Extent { Cx = width, Cy = height },
                new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                new DW.DocProperties { Id = id, Name = "Picture " + id, Description = caption },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(new A.GraphicData(
                    new PIC.Picture(
                        new PIC.NonVisualPictureProperties(
                            new PIC.NonVisualDrawingProperties { Id = id, Name = file },
                            new PIC.NonVisualPictureDrawingProperties()),
                        new PIC.BlipFill(
                            new A.Blip { Embed = relationshipId },
                            new A.Stretch(new A.FillRectangle())),
                        new PIC.ShapeProperties(
                            new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = width, Cy = height }),
                            new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle },
                            new A.Outline(new A.SolidFill(new A.RgbColorModelHex { Val = "BFBFBF" })) { Width = 9525 })))
                { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
            { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });

        body.Append(new Paragraph(new ParagraphProperties(new ParagraphStyleId { Val = "Picture" }), new Run(drawing)));
        body.Append(P("Caption", caption));
    }

    // text with **bold** parts
    static Paragraph P(string style, string text)
    {
        Paragraph p = new Paragraph(new ParagraphProperties());
        if (style != null) p.ParagraphProperties.Append(new ParagraphStyleId { Val = style });

        foreach (string part in Regex.Split(text, @"(\*\*[^*]+\*\*)"))
        {
            if (part.Length == 0) continue;
            bool bold = part.StartsWith("**") && part.EndsWith("**");
            string t = bold ? part.Substring(2, part.Length - 4) : part;
            Run r = new Run();
            if (bold) r.Append(new RunProperties(new Bold()));
            r.Append(new Text(t) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r);
        }

        return p;
    }

    // page numbers at the foot of each page
    static string AddFooter(MainDocumentPart main)
    {
        FooterPart part = main.AddNewPart<FooterPart>();
        part.Footer = new Footer(new Paragraph(
            new ParagraphProperties(new ParagraphStyleId { Val = "Footer" }),
            new Run(new Text("Contest Log Analyzer " + Version + " user manual, page ") { Space = SpaceProcessingModeValues.Preserve }),
            new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
            new Run(new FieldCode(" PAGE ") { Space = SpaceProcessingModeValues.Preserve }),
            new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
            new Run(new Text("1")),
            new Run(new FieldChar { FieldCharType = FieldCharValues.End })));
        return main.GetIdOfPart(part);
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
            new ParagraphProperties(new KeepNext(), new KeepLines(), new SpacingBetweenLines { Before = "360", After = "120" }, new OutlineLevel { Val = 0 }),
            new RunProperties(new Bold(), new Color { Val = "1F3864" }, new FontSize { Val = "28" }, new FontSizeComplexScript { Val = "28" })));
        styles.Append(Style("Heading2", "heading 2", "Normal", false,
            new ParagraphProperties(new KeepNext(), new KeepLines(), new SpacingBetweenLines { Before = "200", After = "80" }, new OutlineLevel { Val = 1 }),
            new RunProperties(new Bold(), new Color { Val = "2F5496" }, new FontSize { Val = "24" }, new FontSizeComplexScript { Val = "24" })));
        styles.Append(Style("ListParagraph", "List Paragraph", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "80" }, new ContextualSpacing())));
        styles.Append(Style("Contents", "Contents line", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "20" }, new Indentation { Left = "360" })));
        styles.Append(Style("TableText", "Table text", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto }),
            new RunProperties(new FontSize { Val = "20" }, new FontSizeComplexScript { Val = "20" })));
        styles.Append(Style("Note", "Note", "Normal", false,
            new ParagraphProperties(
                new ParagraphBorders(new LeftBorder { Val = BorderValues.Single, Size = 18, Space = 8, Color = "8EAADB" }),
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "EEF4FB" },
                new SpacingBetweenLines { Before = "120", After = "160" },
                new Indentation { Left = "200", Right = "200" })));
        styles.Append(Style("Code", "Code", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "0" }, new Indentation { Left = "360" }),
            new RunProperties(new RunFonts { Ascii = "Consolas", HighAnsi = "Consolas", ComplexScript = "Consolas" }, new FontSize { Val = "18" }, new FontSizeComplexScript { Val = "18" })));
        styles.Append(Style("Picture", "Picture", "Normal", false,
            new ParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = "120", After = "60" }, new Justification { Val = JustificationValues.Center })));
        styles.Append(Style("Caption", "caption", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "200" }, new Justification { Val = JustificationValues.Center }),
            new RunProperties(new Italic(), new Color { Val = "595959" }, new FontSize { Val = "19" }, new FontSizeComplexScript { Val = "19" })));
        styles.Append(Style("Footer", "footer", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "0" }, new Justification { Val = JustificationValues.Center }),
            new RunProperties(new Color { Val = "7F7F7F" }, new FontSize { Val = "18" }, new FontSizeComplexScript { Val = "18" })));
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

        // the procedures add their own numbering instances, after these
        numbering = new Numbering(bullets, numbers,
            new NumberingInstance(new AbstractNumId { Val = 1 }) { NumberID = 1 },
            new NumberingInstance(new AbstractNumId { Val = 2 }) { NumberID = 2 });
        nextNumberId = 3;
        part.Numbering = numbering;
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
