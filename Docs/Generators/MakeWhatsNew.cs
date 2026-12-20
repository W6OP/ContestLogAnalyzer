using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

// Writes "What's new in 3.0.docx". Usage: MakeWhatsNew <out.docx>. Build and run with MakeDocs.ps1.
static class MakeWhatsNew
{
    static Body body;

    static int Main(string[] args)
    {
        string path = args[0];

        using (WordprocessingDocument doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = doc.AddMainDocumentPart();
            main.Document = new Document(body = new Body());
            AddStyles(main);
            AddNumbering(main);
            Content();
            body.Append(new SectionProperties(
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

    static void Content()
    {
        Title("What's new in Contest Log Analyzer 3.0");
        Subtitle("Features the W6OP Contest Log Analyzer 3.0 has that the previous version did not. December 2026.");

        H1("Getting started");
        Bullet("**Drag and drop a log folder.** Drop a folder of Cabrillo logs on the window, or click the drop area or Load logs to browse for one. The old version needed a log folder, a contest and a session picked separately before loading.");
        Bullet("**Contest, year and session found from the logs.** The analyzer reads the logs and works out whether they are CW Open or Hawaii QSO Party logs, the year and the CW Open session. There are no contest or session lists to set.");
        Bullet("**Contest details panel.** One panel shows the contest, session, year, log folder, number of logs, number of QSOs, status and output folder.");
        Bullet("**Step buttons.** Load logs, Start log analysis and Score contest logs are shown as numbered steps. Each step is enabled only when it can run, and the current step is highlighted.");
        Bullet("**Reload button.** The circular arrow next to Load logs loads the same folder again, for example after a corrected log has been copied into it.");
        Bullet("**Bad call and Hawaii call lists load from the log folder.** A file named like 2026BadGood.csv or 2026_HiCalls.csv in the log folder is found and loaded automatically. The analyzer asks for a list only when the folder doesn't have one. The old version had a separate Load Bad Call List button.");

        H1("Output folder");
        Bullet("**Choose where results are saved.** The old version always saved to Documents\\W6OP\\LogAnalyser. Now the contest manager picks the output folder.");
        Bullet("**A separate output folder for each contest.** The CW Open and the Hawaii QSO Party each remember their own folder between runs. The analyzer asks the first time a contest's logs are loaded, and again if that folder no longer exists.");
        Bullet("**Change it at any time** by clicking Output folder in the contest details panel.");
        Bullet("**A folder for each year.** Results go into a folder such as HQP_2026 inside the output folder, with a folder for each session for the CW Open.");
        Bullet("**The year in the file names** of the score and report files.");

        H1("Lists you can sort");
        Bullet("**Click any column header to sort.** This works on all five tabs: Log status, Analysis, Scoring, Compare logs and Log search. Click again to reverse the order. An arrow in the header shows the sorted column.");
        Bullet("Text columns sort A to Z first and number columns highest first.", 1);
        Bullet("Date and time columns sort by the QSO time, and status lines stay at the top.", 1);

        H1("Checking logs before analysis");
        Bullet("**Include check box for each log** on Log status, to leave a log out of the analysis.");
        Bullet("**Clearer notes on Log status.** A log with a problem is shown in amber or red, with the reason.");
        Bullet("**Analysis waits for flagged logs.** Start log analysis stays disabled while a log with a header problem, or a log that needs review, is included. Correct the log in the log editor (below), or uncheck it.");
        Bullet("**Stricter header checks**, for example on CALLSIGN:, CATEGORY-OPERATOR: and CATEGORY-ASSISTED:. A missing NAME: is only noted and never holds up the analysis.");
        Bullet("**CW Open: a sent name that changes during a session** flags the log for review.");
        Bullet("**Two logs with the same owner** each get their own reject report instead of sharing one.");
        Bullet("**Reject reports are .txt files.** Each log's report in the Report folder is now named like AH7RF.txt instead of AH7RF.rpt, so it opens in Notepad with a double-click. Review.rpt is now Review.txt too. Changed in 3.0.20.");
        Bullet("**The part of a call before or after its / is checked.** Calls are looked up without it, so a QSO with W1AW/KH used to count as a QSO with W1AW/KH6. Now a call logged with a different part than the other station sent is rejected as a busted call, for both contests. In the 2026 logs this rejects one QSO in AA1AO's log (156 to 138). Added in 3.0.11.");
        Bullet("**A QSO missing from a check log is still checked for a busted call.** A call on the bad call list, or one the station never signed (KN6BAZ alone when it only used KN6BAZ/KH6), is rejected even when the station's check log doesn't hold the QSO, and the reject report gives the call, not the location, as the reason. A call in another call area (W1AW/7) that sent a location outside Hawai'i is another station and counts. In the 2026 logs K6FA (572 to 539) and W5RAW (2 to 0) each lose a QSO, and NH6Y (5320 to 5376) and WD6T/KH6 (45260 to 45384) each gain one with W1AW/7 in OR. Added in 3.0.11.");
        Bullet("**A station that sent a log is never taken as a unique call.** A call in no other log used to be accepted without looking at that station's own log, so KH6ML's QSO with JF1TEU counted although JF1TEU logged it 15 minutes later. Now the log is searched, and that QSO is rejected as not in log (KH6ML 17192 to 17080). Added in 3.0.12.");
        Bullet("**A call's country: the prefix list, then QRZ.com.** When the prefix list gives a call more than one DXCC entity, QRZ.com decides; with no QRZ.com entry, the prefix list's first answer is used, as before. This matters for DX multipliers in the HQP. No 2026 score changes. Added in 3.0.12.");
        Bullet("**A location with no log to check it against is judged by the stations nearby.** When the contacted station sent no log, or the QSO isn't in it, the location used to be checked against what most logs had for that call over the whole weekend. W1AW/KH6 was on the air from LHN and MAU at once, so QSOs with the MAU operators were rejected because LHN was logged more often. Now the QSOs with that call on the same band and mode within 10 minutes decide when they are clear; the whole weekend decides only when they aren't. 46 QSOs with W1AW/KH6 in MAU count again and 42 scores go up. Added in 3.0.13.");
        Bullet("**When nothing nearby decides a location, the QSOs in the same mode vote.** A station on the air from two places may use different modes in each: every digital QSO with W1AW/KH6 in 2026 was with the MAU station, but phone and CW, mostly LHN, outvoted it, so JH7UJU's FT8 QSO with MAU was rejected. Now only QSOs in the same mode vote (every mode when there are no others in that mode). JH7UJU 350 to 418; IX1CKN's RTTY QSO logged as LHN is now rejected (5 to 2). Added in 3.0.14.");
        Bullet("**W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good calls.** W1AW ran several stations at once in 2026, in Hawai'i and on the mainland, and the contest manager ruled that none of these forms is a busted call; KH7 covers all of Hawai'i, not only Kure. W1AW/KH and misspelled calls such as W1QW/KH6 are still busted. K6FA, W5RAW, AH6K, WH6FBP and WH6EY each get a QSO back. Added in 3.0.14.");
        Bullet("**A contact logged again a minute or two later counts as the correction.** When a station logs the same call on the same band and mode again within three minutes, with a different location or form of the call, the later entry is scored and the earlier one is the dupe (KH6TU's K9DX IL, re-logged as K9DX/3 DE). Added in 3.0.14.");
        Bullet("**A QSO in a mode the other log doesn't have at all counts.** When a station's log has no QSO in a mode (only CW and phone, say), a QSO logged with it in that mode is judged as if the station sent no log, instead of not in log. KH6HAM and WH6EY each get FT8 QSOs back. Added in 3.0.14.");
        Bullet("**Fewer logs fail to load.** A mode in lower case, such as cw, and a SOAPBOX: or other header line that mentions QSO: no longer stop a log loading. Added in 3.0.10.");
        Bullet("**A QSO line that sends someone else's call is rejected.** Each QSO line's own call must be the log's CALLSIGN:; one that isn't is rejected as an invalid call. This check existed but did nothing before. Added in 3.0.10.");

        H1("Correcting a log in the app");
        Bullet("**Edit a log from Log status.** Double-click a log, or right-click it and choose Edit, to open it in the analyzer's own log editor. There's no need to open the file in another program and copy it back.");
        Bullet("**The problem is shown and the line selected.** The editor shows what is wrong with the log above the text and selects the line to fix, such as the bad header line or the first QSO that needs review.");
        Bullet("**Find** a call sign or any other text in a long log. The editor shows which match it is on, for example 3 of 12, and the Previous and Next buttons step through the matches.");
        Bullet("**Save and check** saves the corrected log and checks it again straight away. Its line on Log status updates without loading the other logs again, and analysis can start as soon as no flagged logs are left.");
        Bullet("**The original log is never changed.** The corrected copy is kept in a Corrected folder in the output folder and is used every time the logs are loaded. To go back to the original, delete the corrected copy and reload.");
        Bullet("**Cancel** leaves the log as it was, and closing the editor with unsaved changes asks whether to save them.");
        Bullet("**Open logs on Compare logs** opens the logs of the two call signs read only, side by side, each with the other call already in Find, so the first QSO between them is selected. With one call sign entered, just its log opens. A call sign with two logs (WD6T and WD6T/KH6) opens both unless the full call is typed. The logs only need to be loaded, not analyzed. Added in 3.0.12.");

        H1("Hawaii QSO Party");
        Bullet("**QRZ.com lookup for grid squares.** When a station sends a grid square instead of a state, province or country, the analyzer looks the call up on QRZ.com to find its state or province.");
        Bullet("**QRZ.com logon saved in Windows Credential Manager.** The logon is asked for only when an HQP log folder is opened, and can be saved so it isn't asked for every time. The CW Open doesn't need it.");
        Bullet("**Contest weekend taken from the logs**, not from the calendar.");
        Bullet("**QSOs outside the contest period or on bands not used in the contest are rejected.**");
        Bullet("**The location a station sent is checked against that station's own log**, when it sent one.");
        Bullet("**Not-in-log QSOs are rejected** when the other station sent a full log and the QSO isn't in it. A check log, which may hold only part of a station's operating, is the exception.");
        Bullet("**A grid square for which no state or province is found is rejected**, except when QRZ.com couldn't be reached.");
        Bullet("**The first of a set of dupes is checked against the other station's log.** Before, it was never checked, so it counted even when the other station hadn't logged it. In the 2026 logs this changes one score.");
        Bullet("**Bad call list entries for portable calls match.** An entry such as W1QW/KH6,W1AW/KH6 never matched before, because the analyzer compared the call without its /KH6, so the busted call was accepted as a unique call. In the 2026 logs this rejects two QSOs, in AC7RX's and NO5Z's logs. Fixed in 3.0.5.");
        Bullet("**A QSO rejected through the bad call list shows the call it should have been** in the reject report. Added in 3.0.5.");
        Bullet("**The entity check uses a QSO in the same mode only.** When a station sent a log, the entity logged for it is checked against the same QSO in that log. A QSO in another mode a few minutes away used to count as the same QSO, so in 2026 eight QSOs with the W1AW/KH6 station in LHN were rejected against the W1AW/KH6 station in MAU. Fixed in 3.0.6.");
        Bullet("**Ohio and Kansas county codes are read as OH and KS.** A station may send its county instead of its state, for example ADAM for Adams County, Ohio, or ALL for Allen County, Kansas. The county is now counted as the state, both in the station's own log and in the log of the station that worked it. Before, a logged county was rejected. Added in 3.0.7.");
        Bullet("**A set of dupes counts its first QSO that passes.** When the first QSO of a set of dupes is rejected, for example because it isn't in the other station's log, the next one is checked in its place. Before, the whole set scored nothing, even when a later QSO was good. No 2026 score changes. Added in 3.0.7.");
        Bullet("**A mode that doesn't fit its frequency is caught.** When two stations logged a QSO in different modes and both logs are all one mode, both used to keep the QSO. Now, if one side logged a mode that doesn't fit its own frequency, such as CW at 21270 in the phone part of 15 m, that side is rejected. In the 2026 logs this rejects two of N6GEO's QSOs (360 to 300). Added in 3.0.11.");
        Bullet("**The 2026 rule changes** from the HQP manager, for example Hawai'i is no longer a multiplier for a Hawai'i station.");

        H1("Scoring");
        Bullet("**X-QSOs earn no credit for the log that marked them**, for either contest. The other station still gets credit for the QSO. Before, a valid X-QSO counted in the CW Open as a QSO and could be a multiplier; in the HQP it earned its QSO points but no multiplier. In 2026 Session 3 this affects one QSO: W4WF's X-QSO with K4RO (79,587 to 79,016). No 2026 HQP score changes.");
        Bullet("**Calls as logged fixes** (then called the Pre-analysis report). The report no longer drops its first entry, and for the HQP it shows the district, state, province or DX logged for each call (its Entity column was empty until 3.0.4).");
        Bullet("**The Pre-analysis report is now called Calls as logged.** It lists, for every call, what the other stations logged for it and how often, and it can be made before or after analysis, so the old name was misleading. The workbook is Calls as logged.xlsx (Calls as logged <session>.xlsx for the CW Open), with sheets named Every call and location (or name) and Counts. Changed in 3.0.15.");
        Bullet("**Calls as logged opens in its own tab.** The button now lists the calls in a Calls as logged tab instead of writing a workbook straight away: each call, its total and every location (or name) logged for it with its count, for example KON (14), HI (5). A search box finds calls or values as you type, and Export spreadsheet saves the same workbook as before. Changed in 3.0.16.");
        Bullet("**Location variation report.** The Calls as logged tab has a Logs column naming the logs behind each location (or name), and a check box, Only calls with more than one location, that lists only the calls other logs recorded in more than one place: stations that moved, were miscopied or share a call. In the 2026 HQP that is 22 calls, such as AH6WP (KON 14, HI 5, HIL 3). Export spreadsheet saves the calls listed, with the logs in the Counts sheet. Changed in 3.0.17.");
        Bullet("**CW Open dupes follow the rules.** A station counts once per band in each session; a dupe on the same band scores zero, with no penalty, and is listed in the reject report with the QSO that counts. Before, CW Open dupes weren't checked, so a dupe earned a point. In 2026 Session 3 this affects 107 QSOs in 63 logs; no multipliers change.");
        Bullet("**CW Open serial number and name checks when the other station logged a call more than once.** A wrong serial number or name is now rejected in that case too; before, the QSO always kept its credit. The band in \"The band does not match\" is now shown correctly. No 2026 Session 3 score changes. Fixed in 3.0.10.");
        Bullet("**CW Open: a QSO is no longer judged against the wrong QSO.** When a station logged the same contact twice, its unmatched QSO could take the other station's good QSO and reject it for a serial number it had copied right. A QSO that matches exactly is now left out of the looser searches. In 2026 Session 3 six logs gain a QSO (N3RD, NJ3K, VE3CT, K6LL, NM2A; K3AJ two), and NJ3K and K3AJ also gain multipliers. Fixed after 3.0.20.");
        Bullet("**CW Open bands and mode are checked.** Only QSOs on 160, 80, 40, 20, 15 and 10 m in CW count, as the rules say; other QSOs are rejected and listed in the reject report.");

        H1("Speed");
        Bullet("**Much faster analysis.** CW Open Session 3 (282 logs) went from 26 to 36 seconds to about half a second. The 2026 Hawaii QSO Party went from about 3 seconds to a quarter of a second.");
        Bullet("**Faster loading and scoring.** Reading the logs and scoring are several times faster.");
        Bullet("**Reports are written in the background**, so the window no longer freezes while they are written.");

        H1("Window and installation");
        Bullet("**New look**, sized to fit a laptop screen.");
        Bullet("**Its own icon**, a log page written in Morse code with a check, in the taskbar, the Start menu and Apps & features. Added in 3.0.1.");
        Bullet("**Sharp on high-resolution screens.** The window scales correctly on high-DPI displays and when moved between monitors.");
        Bullet("**Remembers the window size and position** between runs.");
        Bullet("**Which version made the results.** Each time the logs are scored, a Run info.txt file in the output folder records the analyzer version, when the logs were scored and which logs and call lists were used. The PDF score sheet gives the version and time at the foot of every page, and a Debug build says so in the window title. Added in 3.0.8.");
        Bullet("**One copy at a time.** Starting the analyzer while it is already running brings the open window to the front instead of opening a second copy, which could overwrite the first one's reports and settings. Added in 3.0.9.");
        Bullet("**Settings kept on update.** The output folders and other settings carry over when a new version is installed.");
        Bullet("**No Working folder.** Logs are no longer copied into a Working folder when they are loaded: each log is read from its corrected copy, or from the original, and is never changed. A log that can't be read is copied to the Inspect folder with the reason. Working folders left by earlier versions can be deleted. Changed in 3.0.18.");
        Bullet("**You can see when you are logged on to QRZ.com.** The QRZ.com button in Tools turns green with a check mark and your call, for example ✓ QRZ.com: W6OP, once QRZ.com accepts the logon. Added in 3.0.19.");
        Bullet("**Call lookup.** A Call lookup… button in Tools opens a small window: type a call sign and press Enter to see what QRZ.com has for it (grid, DXCC number and country, location and county), and for the HQP the district in the Hawaii call list once HQP logs are open. Added in 3.0.19.");
        Bullet("**Download from GitHub.** The latest release is on the Releases page at github.com/W6OP/ContestLogAnalyzer/releases. Its installer replaces version 2.x or an earlier 3.0.");

        H1("Documentation");
        Bullet("**HQP log checking.docx** explains every step the analyzer takes to check and score Hawaii QSO Party logs, for review by the HQP manager.");
        Bullet("**CW Open log checking.docx** does the same for CW Open logs, for review by the CW Open organizer, with the questions that still need the organizer's decision.");
        Bullet("**User manual.docx** explains how to use the analyzer, from installing it to reading the results, with a quick start and answers to common problems. Added in 3.0.18.");
    }

    // ---------------------------------------------------------------- writing

    static void Title(string text) => body.Append(P("Title", text));
    static void Subtitle(string text) => body.Append(P("Subtitle", text));
    static void H1(string text) => body.Append(P("Heading1", text));
    static void Para(string text) => body.Append(P(null, text));

    static void Bullet(string text, int level = 0)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = level }, new NumberingId { Val = 1 }));
        body.Append(p);
    }

    static void Number(string text)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = 0 }, new NumberingId { Val = 2 }));
        body.Append(p);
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
        styles.Append(Style("ListParagraph", "List Paragraph", "Normal", false,
            new ParagraphProperties(new SpacingBetweenLines { After = "80" }, new ContextualSpacing())));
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

        part.Numbering = new Numbering(bullets, numbers,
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
            l.Append(new NumberingSymbolRunProperties(new RunFonts { Ascii = font, HighAnsi = font, Hint = font == "Symbol" ? FontTypeHintValues.Default : (FontTypeHintValues?)null }));
        }
        return l;
    }
}
