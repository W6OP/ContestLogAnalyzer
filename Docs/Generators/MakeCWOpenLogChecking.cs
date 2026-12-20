using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

// Writes "CW Open log checking.docx". Usage: MakeCWOpenLogChecking <out.docx>. Build and run with MakeDocs.ps1.
static class MakeCWOpenLogChecking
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
        Title("CW Open log checking");
        Subtitle("How the W6OP Contest Log Analyzer 3.0 checks and scores CW Open logs. For review by the CW Open organizer, December 2026.");

        Para("This describes every step the analyzer takes, in the order it takes them, from loading the logs of one session to the final scores. It describes what the analyzer does today, checked against its code in December 2026. Section 9 lists where it differs from the published CW Open rules, and the questions in section 10 are the places where we would like your decision; please also mark anything else that isn't how you want logs scored.");

        H1("1. What the analyzer needs before it starts");
        Bullet("**The logs of one session.** One Cabrillo file per station, all in one folder. A log is identified by its CALLSIGN: line, not by its file name.");
        Bullet("**The contest, session and year are worked out from the logs.** There is nothing to choose:");
        Bullet("Contest: each log's CONTEST: line is one vote, and the CW Open is chosen when it has more than half of the votes.", 1);
        Bullet("Session: every QSO whose time falls in a session (0000-0359, 1200-1559 or 2000-2359 UTC) votes for it, and the session with more than half of those QSOs is chosen. QSO dates aren't used.", 1);
        Bullet("Year: the most common QSO year. It names the output folder.", 1);
        Bullet("**The bad call list (optional).** A file in the log folder named like 2026BadGood.csv. Each line is a call that is often busted and the call it should be, for example W6OB,W6OP. Used only for a call that can't be checked against another log (section 6).");
        Bullet("If the log folder has no bad call list, the analyzer asks for one; you can choose to go on without it.", 1);

        H1("2. Loading each log: the header");
        Bullet("**CONTEST: missing or naming another contest.** The log isn't loaded. Correct its CONTEST: line or leave it out.");
        Bullet("**CALLSIGN: missing.** The log isn't loaded. A copy goes to the Inspect folder.");
        Bullet("**CATEGORY-OPERATOR: missing.** SINGLE-OP is used. A value the analyzer doesn't recognize makes the log need review.");
        Bullet("**CATEGORY-ASSISTED: missing or empty.** ASSISTED is used. A value other than ASSISTED or NON-ASSISTED makes the log need review.");
        Bullet("**NAME: missing or empty.** The log needs review, because every QSO's sent name is checked against NAME: (section 3). Add the NAME: line in the log editor, or uncheck the log. (Until December 2026 this was only a note.)");
        Bullet("**A log that can't be read** is left out, with a copy in the Inspect folder and the reason on Log status (section 3 lists the QSO lines that do this).");
        Bullet("**A log that needs review** is copied to the Review folder with a .txt file listing the problems. Analysis can't start until the log is corrected, or unchecked to leave it out.");
        Bullet("**Correcting a log in the analyzer.** Double-click the log on Log status, or right-click it and choose Edit, to open it in the analyzer's log editor. The problems are shown above the log and the first line to fix is selected.", 1);
        Bullet("**Find** a call sign or any other text in a long log. The editor shows which match it is on, for example 3 of 12, and the Previous and Next buttons step through the matches.", 1);
        Bullet("**Save and check** saves the corrected copy in a Corrected folder in the session's output folder and checks the log again straight away. The original log in the log folder is never changed. The corrected copy is used every time the logs are loaded; to go back to the original, delete it and reload.", 1);
        Bullet("**A value that isn't allowed must still be corrected.** For example, CATEGORY-ASSISTED: NON ASSISTED has to be changed to NON-ASSISTED in the log; the analyzer doesn't accept it as it is.", 1);
        Bullet("**A check log (CHECKLOG)** is loaded and used to confirm other stations' QSOs, but isn't checked or scored itself.");

        H1("3. Loading each log: the QSO lines");
        Bullet("**The fields.** Each QSO line has the frequency, mode, date, time, the station's call, the serial number and name it sent, the other station's call, and the serial number and name received. A call with a /P, /M, /QRP or similar suffix, or a prefix such as KH6/, is compared without it.");
        Bullet("**Serial numbers.** N is read as the cut number 9 in a field of digits and N's, so 5NN is 599. Then the first run of digits is used, so O39 is read as 39.");
        Bullet("**The station's own call** on each QSO line must be the log's CALLSIGN:, compared without /P, /QRP and the like. A QSO line that sends another call is rejected: \"The call sign is invalid\". (Until 3.0.10 this check did nothing.)");
        Bullet("**Mode** in upper or lower case is accepted (until 3.0.10 a lower case cw stopped the log loading).");
        Bullet("**Lines that make the whole log unreadable.** The log is left out, with a copy in the Inspect folder, when a QSO line:");
        Bullet("is missing a column;", 1);
        Bullet("has a serial number with no digits (often the name and serial number swapped);", 1);
        Bullet("has a time that isn't a number;", 1);
        Bullet("is the first QSO line in the file and sends the name NAME, as a logging program's template does when the name was never filled in.", 1);
        Bullet("**Band.** Only 160, 80, 40, 20, 15 and 10 m count (CW Open rules). A QSO on any other band, or with a frequency that can't be placed on a band, is rejected: \"This band is not used in this contest\". It is listed in the log's reject report and doesn't stop the log loading.");
        Bullet("**Mode.** CW only (CW Open rules). A QSO in any other mode is rejected: \"This mode is not used in this contest\".");
        Bullet("**The session.** Only QSOs in the session's four hours count: 0000-0359 UTC for Session 1, 1200-1559 for Session 2 and 2000-2359 for Session 3. QSOs outside it get no credit and are listed at the top of the log's reject report; Log status says how many. They don't hold up the analysis. A log with no QSOs in the session is left out.");
        Bullet("**The sent name must not change during the session** (your rule, December 2026). The name sent on the first QSO of the session is compared with every other QSO, X-QSOs included, ignoring upper and lower case. A log that sends another name needs review: Log status shows the first name and the others, and the .txt file in the Review folder lists the QSOs that differ.");
        Bullet("The first QSO is the earliest in the session by date and time; when two share the earliest time, the one earlier in the file. X-QSOs aren't used to pick it.", 1);
        Bullet("**The sent name must match the header NAME:** (your rule, relayed on 8 December 2026; checked since 20 December 2026). Every QSO in the session, X-QSOs included, must send the whole NAME: or one word of it, ignoring upper and lower case, dots, quotes and brackets: NAME: TOM SMITH accepts TOM, SMITH or TOM SMITH, and NAME: WILLIAM (BILL) JOHNSON accepts BILL. A nickname that isn't a word of NAME:, such as MIKE for MICHAEL, doesn't match (question 5). A log that sends another name needs review: Log status shows NAME: and the names sent, and the .txt file in the Review folder lists the QSOs. In the log editor the NAME: line is selected first.");
        Bullet("Both name rules apply, so a name that changes partway through is caught even when both names are words of NAME:.", 1);
        Bullet("**X-QSO lines** are loaded so that the other station still gets credit for the QSO. They earn the log that marked them nothing (section 7).");

        H1("4. Names");
        Para("The CW Open exchange is a serial number and a name, so names are used twice: to check what was copied, and to match QSOs between logs.");
        Bullet("**The name for each call** is the one heard most often across all the logs. Every QSO counts once: the name a station sent on each of its own QSOs, and the name each other log copied for it. A station that sent a log is therefore almost always checked against the name it sent.");
        Bullet("**A QSO that copied a different name** is rejected (\"The contact name does not match\") before it is matched with the other log. A call heard with only one name isn't checked.");
        Bullet("**A tie between two names** isn't decided by any rule: the name counted most recently wins (question 3).");

        H1("5. Analysis: the checks across all logs");
        Para("Analysis starts once every log is loaded and no log is waiting for review. Check logs and logs that couldn't be read are skipped. For each QSO of each log, in turn:");
        Bullet("**The name** copied for the other station is checked (section 4).");
        Bullet("**Matching the QSO with the other station's log**, which finds busted calls, unique calls and wrong exchanges (section 6).");
        Para("Then, once every log has been matched:");
        Bullet("**Dupes.** A station may be worked once per band in each session (CW Open rules). Of the QSOs with a call on a band that still count, the first by date and time counts and later ones are dupes: they score zero, with no penalty, and are listed in the reject report under \"Duplicates ignored for scoring purposes\" with the QSO that counts. A QSO that was rejected (for example one the other station never logged, worked again a minute later) doesn't make the next one a dupe. Dupes are matched like any other QSO, so the other station's QSOs are still checked against them.");
        Bullet("A QSO with the same station on another band is not a dupe: it earns its point, but the call is a multiplier only once (section 7).", 1);

        H1("6. Matching: busted, unique and unmatched QSOs");
        Bullet("**A call that can't be checked.** The bad call list is checked; a listed call is rejected as a busted call and the report shows the call it should have been. An unlisted call is accepted as a unique call. This happens when:");
        Bullet("the station worked sent no log. Until 3.0.11 this also happened when the call was in no other log, or no log had this log's station in it, even if the station worked had sent a log; that log is now always searched. (No 2026 Session 3 QSO changes.)", 1);
        Bullet("**A station that sent a log.** The analyzer looks in that log for the other side of the QSO: the two calls the other way round, the name sent matching the name copied, both serial numbers, the same band, and within 10 minutes. If several QSOs match, the first is used.");
        Bullet("If it isn't found, the search is widened one step at a time:");
        Bullet("ignoring the serial numbers: found means a serial number was copied wrong. The side whose received number doesn't match the other side's sent number is rejected (\"The received serial number is incorrect\"). When the other station logged this station more than once at that time, this QSO is rejected only if none of those QSOs sent the number copied (until 3.0.10 it was never rejected in that case);", 1);
        Bullet("ignoring the names: found means this QSO copied the wrong name, and it is rejected (\"The contact name does not match\"), also when several QSOs in the other log fit (until 3.0.10 it then kept its credit);", 1);
        Bullet("ignoring the band: found means one side logged the wrong band. The analyzer decides which from rig control and the bands of the 10 QSOs before and after on each side, and rejects that side (\"The band does not match\"). A log all on one band with rig-control frequencies always wins; if the two sides come out even, both keep the QSO;", 1);
        Bullet("ignoring the time: found means the clocks differ by more than 10 minutes. The QSO is accepted with no penalty.", 1);
        Bullet("**The part of a call before or after its /** must be what the other station sent. Calls are looked up without it, so W1AW/KH finds W1AW/KH6's log; once the QSO is found, a call logged with a different part (W1AW/KH for W1AW/KH6, or W1AW alone) is rejected as a busted call. KH6/W1AW and W1AW/KH6 are the same, and /P, /M, /QRP and the like are ignored. The other station keeps its QSO. (Added in 3.0.11.)");
        Bullet("**Still not found:** the analyzer looks in the other station's log for a QSO with a different call that matches everything else (name, serial numbers, band and time).");
        Bullet("If that call is one character away from this station's call, the other station busted this call: its QSO is rejected as a busted call, and this one counts.", 1);
        Bullet("Otherwise this QSO's call is taken as busted and rejected.", 1);
        Bullet("**Nothing at all in the other station's log:** the QSO is left unmatched and still counts. Unlike the Hawaii QSO Party, the CW Open has no \"not in log\" rejection (section 9, question 1).");

        H1("7. Scoring");
        Bullet("**Check logs** and logs that couldn't be read aren't scored.");
        Bullet("**QSO points:** 1 for every QSO that wasn't rejected. Dupes, and QSOs on a band or in a mode the contest doesn't use, score nothing (sections 3 and 5).");
        Bullet("**X-QSOs** earn the log that marked them no QSO point, no QSO count and no multiplier. The other station still gets credit for the QSO.");
        Bullet("**Multipliers:** each different call worked counts once in the session, not once per band. The first QSO that counts with a call is its multiplier.");
        Bullet("**Score:** QSO points × multipliers.");

        H1("8. What the analyzer produces");
        Bullet("**Log status:** one line per log, with notes such as QSOs outside the session, a header problem, a sent name that changes or isn't in NAME:, or a missing name.");
        Bullet("**Inspect folder:** copies of logs that couldn't be read, with the reason.");
        Bullet("**Review folder:** copies of logs that need review, each with a .txt file listing what to look at.");
        Bullet("**Corrected folder:** the logs corrected in the log editor. The analyzer uses these copies in place of the originals, which aren't changed.");
        Bullet("**Reject report, one per log:** the QSOs outside the session, every rejected QSO with the reason, and the multipliers the log earned.");
        Bullet("**Score sheet:** a CSV file and a PDF with each log's call, operator, station, name, QSOs, multipliers, score, power and assisted (Y or N), highest score first. Every page of the PDF gives, at the foot, the analyzer version, when the logs were scored and the page number.");
        Bullet("**Run info.txt,** in the session's output folder, written each time the logs are scored: the analyzer version, when the logs were scored, the contest and session, the log folder, and how many logs were analyzed and which were corrected, left out or couldn't be used. It shows which version and which inputs produced a set of results.");
        Bullet("**Calls as logged** (called the Pre-analysis report until 3.0.14): a tab listing every call, the names others copied for it and how often, for spotting busted calls and wrong names. It has a search box, the logs behind each name, and a check box, Only calls with more than one name. Export spreadsheet saves the calls listed as a workbook. It can be made before or after analysis.");

        H1("9. Where the analyzer differs from the published rules");
        Para("Compared with the 2026 CW Open rules published by CWops (cwops.org, CW Open page). Everything in sections 2 to 8 not listed here agrees with them: the session times, the exchange, 1 point per QSO with a correct exchange, each different call a multiplier once per session, no multiplier for a busted call, score = QSO points × multipliers, and, since 11 December 2026, dupes, bands and mode.");
        Bullet("**Date.** The contest is on one day (5 September 2026). The analyzer checks only the time of each QSO, so a QSO with the wrong date but in the session's hours counts.");
        Bullet("**QSOs not in the other station's log.** The rules give a point for a \"valid two way QSO\", which suggests a QSO missing from the other station's log shouldn't count. The analyzer counts it (section 6, question 1).");
        Bullet("**Assisted category.** The rules make it voluntary to say that packet, Skimmer or the Reverse Beacon Network was used. The analyzer takes a log that doesn't say as ASSISTED, the opposite way (question 4).");
        Bullet("**Multi-operator entries.** The rules take a multi-operator or \"SO Assisted\" entry as single operator with packet. The analyzer accepts such a log, but the score sheet's assisted column comes only from CATEGORY-ASSISTED, so a MULTI-OP log can be shown as not assisted.");
        Bullet("**Not done by the analyzer:** the combined score across sessions, team scores, award qualification (for example 100 QSOs in a session) and the region (1, 2 or 3) used for awards. The score sheet shows power but not region.");

        H1("10. Questions for you");
        Number("**QSOs not in the other station's log.** When the other station sent a log and the QSO can't be found in it at all, the QSO still counts. The rules' \"valid two way QSO\" suggests it shouldn't. Should it be rejected as not in log, as in the Hawaii QSO Party?");
        Number("**Unique calls.** A call in no other log is accepted unless it is on the bad call list. Is that how you want unique calls scored?");
        Number("**Name ties.** When a call was copied with two names equally often, which name is right isn't decided by any rule. Should such a QSO be accepted, or listed for you to look at?");
        Number("**Missing assisted category.** 26 of the 282 Session 3 logs don't say whether they were assisted, and are taken as ASSISTED. The rules make saying so voluntary and give awards by region and power, not by assisted. Should a log that doesn't say be shown as not assisted?");
        Number("**Nicknames and NAME:.** Every QSO must now send the whole NAME: or one word of it. Of the 282 Session 3 logs, 201 do. 74 have QSOs that send a name that isn't a word of NAME:, usually a nickname on every QSO: MICHAEL FALK sends MIKE, THOMAS MARTIN sends TOM, ANDREW L. FABER sends ANDY, FOLDI LASZLO sends LACI, TODD BENDTSEN sends ED. Those logs need review. Should a nickname count as a match, or is the whole name or one word of it what you want?");
        Number("**Missing name.** A log with no NAME: line (7 in Session 3) now needs review, since there is nothing to check its sent name against. Is that right?");
        Number("**Check logs.** 6 Session 3 logs are CHECKLOG. They are used to confirm other stations' QSOs but aren't scored. Is that right?");
        Number("**The date.** Should a QSO whose date isn't the contest day be rejected, as the HQP rejects QSOs outside its contest period?");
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
