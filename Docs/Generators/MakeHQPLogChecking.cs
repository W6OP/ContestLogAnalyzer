using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

// Writes "HQP log checking.docx". Usage: MakeHQPLogChecking <out.docx>. Build and run with MakeDocs.ps1.
static class MakeHQPLogChecking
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
        Title("Hawaii QSO Party log checking");
        Subtitle("How the W6OP Contest Log Analyzer 3.0 checks and scores HQP logs. For review by the HQP manager, December 2026.");

        Para("This describes every step the analyzer takes, in the order it takes them, from loading the logs to the final scores. It includes the rule changes you gave us on 8 December 2026, which apply from 2027. The questions in section 9 are the places where we would like your decision; please also mark anything else that isn't how you want logs scored.");

        H1("1. What the analyzer needs before it starts");
        Bullet("**A QRZ.com logon.** The first time an HQP log folder is opened, the analyzer asks for a QRZ.com user name and password, and won't load the HQP logs without them. It can save them in Windows Credential Manager so it doesn't ask every time. QRZ.com is used to find the state or province of a station that sent a grid square (section 4).");
        Bullet("**The logs.** One Cabrillo file per station, all in one folder. A log is identified by its CALLSIGN: line, not by its file name, so a file can be named WD6T-KH6.log while the log itself says WD6T/KH6.");
        Bullet("**The Hawaii call list (required).** A file in the log folder named like 2026_HiCalls.csv. Each line is a Hawai'i call and its district, for example KH6ML,WHN.");
        Bullet("Used only when a Hawai'i station is logged with a Hawai'i grid square instead of a district: the list gives the district.", 1);
        Bullet("If the log folder has no Hawaii call list, the analyzer asks for the file and won't load the logs without it.", 1);
        Bullet("**The bad call list (optional).** A file in the log folder named like 2026BadGood.csv. Each line is a call that is often busted and the call it should be.");
        Bullet("Used only for a call that appears in no other log (section 6). A listed call is rejected as busted; an unlisted one is accepted as a unique call.", 1);
        Bullet("A call logged with a / can be listed as it was logged (W1QW/KH6) or without it (W1QW). Until 3.0.5 only the form without the / matched, so in 2026 AC7RX's W1QW/KH6 and NO5Z's W6AW/KH6 were accepted; both are busted calls for W1AW/KH6.", 1);
        Bullet("If the log folder has no bad call list, the analyzer asks for one; you can choose to go on without it.", 1);

        H1("2. Loading each log: the header");
        Bullet("**CALLSIGN: missing.** The log isn't loaded. A copy goes to the Inspect folder.");
        Bullet("**CATEGORY-OPERATOR: missing.** SINGLE-OP is used. A value the analyzer doesn't recognize makes the log need review.");
        Bullet("**CATEGORY-ASSISTED: missing.** ASSISTED is used. A value other than ASSISTED or NON-ASSISTED makes the log need review.");
        Bullet("**NAME: missing.** Only a note on the Log status list. It never holds up the analysis.");
        Bullet("**A log that can't be read** is left out, with a copy in the Inspect folder and the reason on Log status.");
        Bullet("**A log that needs review** is copied to the Review folder with a .txt file listing the problems. Analysis can't start until the log is corrected, or unchecked to leave it out.");
        Bullet("**Correcting a log in the analyzer.** Double-click the log on Log status, or right-click it and choose Edit, to open it in the analyzer's log editor. The problems are shown above the log and the first line to fix is selected.", 1);
        Bullet("**Find** a call sign or any other text in a long log. The editor shows which match it is on, for example 3 of 12, and the Previous and Next buttons step through the matches.", 1);
        Bullet("**Save and check** saves the corrected copy in a Corrected folder in the output folder and checks the log again straight away. The original log in the log folder is never changed. The corrected copy is used every time the logs are loaded; to go back to the original, delete it and reload.", 1);
        Bullet("**A value that isn't allowed must still be corrected.** For example, CATEGORY-ASSISTED: NON ASSISTED has to be changed to NON-ASSISTED in the log; the analyzer doesn't accept it as it is.", 1);
        Bullet("**A check log (CHECKLOG)** is loaded and used to confirm other stations' QSOs, but isn't scored.");

        H1("3. Loading each log: the QSO lines");
        Bullet("**Hawai'i station or not.** Decided from what the log sends: a Mult Map district (or a Hawai'i grid square) makes it a Hawai'i station; a state, province or DX makes it a mainland or DX station.");
        Bullet("**Modes.** CW is CW. PH, SSB and USB are phone. RY, RTTY, DG, FT8 and the other digital modes are digital. Upper or lower case is accepted (until 3.0.10 a lower case mode stopped the log loading).");
        Bullet("**The station's own call** on each QSO line must be the log's CALLSIGN:, compared without /P, KH6/ and the like. A QSO line that sends another call is rejected: \"The call sign is invalid\". The station worked loses that QSO too, as not in log, because its QSO can't be found under the call that was sent. (Until 3.0.10 this check did nothing.)");
        Bullet("**Band.** Only 160, 80, 40, 20, 15 and 10 m count. A QSO on any other band, or a frequency that can't be placed on a band, is rejected: \"This band is not used in this contest\".");
        Bullet("**Call sign.** A contact call that is all letters or all digits is rejected as an invalid call.");
        Bullet("**What a Hawai'i station sends** must be a Mult Map district. Only the Mult Map names are accepted: LNI for Lanai, and no other spellings (KAM, LAN, HILO and so on are rejected). A Hawai'i grid square is turned into the district with the Hawaii call list.");
        Bullet("**What a Hawai'i station logs for the other station:**");
        Bullet("two letters: a US state (including DC) or a Canadian province, or DX for everyone else;", 1);
        Bullet("three letters: a Mult Map district;", 1);
        Bullet("a grid square: converted as described in section 4;", 1);
        Bullet("an Ohio or Kansas county name: converted to OH or KS;", 1);
        Bullet("anything else: rejected as an incorrect entity. This includes PR for a Puerto Rico station, which should send DX (see question 4).", 1);
        Bullet("**What a mainland or DX station logs for the Hawai'i station** must be a Mult Map district, or a Hawai'i grid square, which the Hawaii call list turns into the district. Anything else is rejected: \"should be a Hawai'i district\".");
        Bullet("**One location per log.** A log that sends more than one district, state, province or DX is flagged for review on Log status, with the QSOs that differ listed in the Review folder. A station that moves sends a separate log for each location, and each is scored on its own.");
        Bullet("**X-QSO lines** are loaded so that the other station still gets credit for the QSO. They earn the log that marked them nothing (section 7).");

        H1("4. Grid squares");
        Para("A grid square is allowed when the mode can't send a multiplier name (FT8, for example). How it is turned into a multiplier depends on whose grid it is.");
        Bullet("**A Hawai'i grid** (for example BL11) becomes the district the Hawaii call list gives for that call.");
        Bullet("If the call isn't on the list, no district can be found and the QSO is usually rejected as an incorrect entity, even when the Hawai'i station sent a log showing its district. If the list gives the wrong district, the QSO is rejected in the same way. See question 2.", 1);
        Bullet("**Any other grid**, logged by a Hawai'i station for a mainland or DX station:");
        Bullet("The call is looked up on QRZ.com. A US record gives its state, a Canadian record its province.", 1);
        Bullet("If QRZ.com has no record of the call, or no state, the call sign prefix gives the country. A DX station is counted as its country, Alaska as AK.", 1);
        Bullet("**The other station's own log wins.** Before any matching, if the station that sent the grid also sent a log, the state or province it sent there is used instead of the QRZ.com one. QRZ.com gives the address where the station is licensed, so a station operating away from home would otherwise be counted in the wrong state. If it sent no log, a station with no state found takes the state most other logs have for it.");
        Bullet("**No state or province found.** If a US or Canadian station still has no state or province after all of this (it isn't on QRZ.com with one, sent no log, and no other log gives one), the QSO is rejected: \"No state or province found for the grid\". It can't be checked or given a multiplier. No 2026 QSO was affected.");
        Bullet("**A QSO logged with a grid is never rejected as an incorrect entity**, because the operator logged a grid, not a state.");
        Bullet("**A unique call with a grid that QRZ.com doesn't know** still counts, but is listed in the Review report (section 8) as a call to check.");
        Bullet("**If QRZ.com can't be reached**, the call sign prefix is used and the log's line on Log status says the QRZ.com lookup failed. A US or Canadian station with no state found then keeps its QSO points but earns no multiplier, rather than being rejected because of the outage.");

        H1("5. Analysis: the checks across all logs");
        Para("Analysis starts once every log is loaded and no log is waiting for review. These steps run in this order.");
        Bullet("**Contest period.** The contest runs 36 hours, 1600 UTC Saturday to 0359 UTC Monday. Which weekend comes from the logs: each log votes for the weekend most of its QSOs fall in, and the weekend most logs agree on is the contest. A QSO outside it, or with a date or time that can't be read, is rejected: \"The QSO is outside the contest period\".");
        Bullet("**Known gap: a log with the wrong dates.** Each QSO outside the period is rejected on its own, so a log a week off loses every QSO, but a log a day off keeps the QSOs that happen to land inside the period. Worse, the stations that worked it lose those QSOs as not in log, because its dates don't match theirs. The intended fix is to reject the whole log when more than half its QSOs are outside the period, and to let other stations' QSOs with it still count, as with a check log. No 2026 log had wrong dates, so this hasn't been done yet.", 1);
        Bullet("**Grid squares** are settled for every log (section 4).");
        Bullet("Then, for each log in turn:");
        Bullet("**What the log sent.** The district, state, province or DX the station sent most often is taken as right. A QSO where it sent something else is rejected: \"The sent entity is incorrect\".", 1);
        Bullet("**Dupes.** A second QSO with the same call on the same band and mode is a dupe. The first one in the log is kept and is checked against the other station's log like any other QSO; later ones are rejected as dupes. If the kept QSO is rejected for another reason, for example it isn't in the other station's log or the location is wrong, the next one is checked in its place, and so on, so the first QSO of the set that passes every check counts. A QSO checked this way that fails is rejected for its own reason. The exception: the same call logged in two different Hawai'i districts isn't a dupe (a station that moved, or several operators on one call such as W1AW/KH6). A mainland station logged twice with a corrected state is still a dupe.", 1);
        Bullet("**A contact logged again as a correction.** When a station logs the same call on the same band and mode again within three minutes, with a different location or form of the call, the later entry is taken as the correction: it is the one scored, and the earlier one is its dupe. In 2026 KH6TU logged K9DX as IL at 1948 and K9DX/3 as DE at 1949; the DE QSO counts. (Added in 3.0.14.)", 1);
        Bullet("**A log with no QSOs in a mode doesn't cover that mode.** When the other station's log has no QSO at all in this QSO's mode (a log with only CW and phone, for a QSO on FT8), the QSO is judged as if that station sent no log, and counts. In 2026 six stations left their FT8 QSOs out of their logs. (Added in 3.0.14; also asked of the contest manager.)", 1);
        Bullet("**The entity logged for the other station.** If the other station sent a log and the same QSO is in it (calls the other way round, same band and mode, within 10 minutes; the nearest in time if there is more than one), what it sent there decides: a match is accepted, anything else is rejected as \"The entity is incorrect\", with what was logged and what was sent. If it sent no log, or the QSO isn't in it, the other stations that worked it on the same band and mode within 10 minutes decide: the QSO is rejected if at least two of them logged one other entity and outnumber those that logged this one, and accepted if any of them logged the same (added in 3.0.13: W1AW/KH6 was on the air from LHN and MAU at once, and 48 QSOs with the MAU operators were rejected because LHN was logged more often over the weekend). With nothing clear nearby, the entity most logs have for that call in the same mode decides (in any mode when no other QSO is in that mode; same mode added in 3.0.14); if no entity was logged more than once, the call sign prefix is used. Until 3.0.6 a QSO in another mode could be taken as the same QSO; in 2026 that rejected eight QSOs with the W1AW/KH6 station in LHN, which sent no log, against QSOs with the W1AW/KH6 station in MAU, which sent a check log.", 1);
        Bullet("**Matching the QSO with the other station's log**, which finds busted and unique calls (section 6).", 1);

        H1("6. Matching: busted, unique and not-in-log QSOs");
        Bullet("**A call in no other log (a unique call)**, from a station that sent no log. The bad call list is checked:");
        Bullet("listed: the QSO is rejected as a busted call, and the report shows the call it should have been;", 1);
        Bullet("not listed: the QSO is accepted as a unique call (confirmed policy, December 2026).", 1);
        Bullet("A station that sent a log is never unique, even when no other log has its call: its log is searched like any other. (Added in 3.0.12: before, KH6ML's QSO with JF1TEU counted although JF1TEU's log has it 15 minutes later, with WHM for WHN.)", 1);
        Bullet("**A station worked by others that sent no log.** The QSO is accepted: there is nothing to check it against.");
        Bullet("**A station that sent a log.** The analyzer looks in that log for the other side of the QSO: the two calls the other way round, same band and mode, matching exchanges, within 10 minutes. If it is found, the QSO is matched and counts. The exchanges compared are the locations (district, state, province or DX); signal reports aren't compared (see question 5).");
        Bullet("If it isn't found, the search is widened one step at a time:");
        Bullet("ignoring the exchange;", 1);
        Bullet("ignoring the band: if the QSO is then found on another band, the analyzer decides which side logged the wrong band from rig-control frequencies and the QSOs just before and after, and rejects that side's QSO (\"The band does not match\"); if it can't tell, both count;", 1);
        Bullet("ignoring the mode: first, if one side logged a mode that doesn't fit its own frequency (CW or digital in the phone part of the band, such as CW at 21270, or phone in the CW part) and the other side's fits, the first side is rejected (\"The mode does not match\"); otherwise it is decided the same way as the band.", 1);
        Bullet("**The part of a call before or after its /** must be what the other station sent. Calls are looked up without it, so W1AW/KH finds W1AW/KH6's log; once the QSO is found, a call logged with a different part (W1AW/KH for W1AW/KH6, or W1AW alone) is rejected as a busted call. KH6/W1AW and W1AW/KH6 are the same, and /P, /M, /QRP and the like are ignored. The other station keeps its QSO. (Added in 3.0.11.)");
        Bullet("**Still not found:** the analyzer looks in the other station's log for a QSO at the same time, band and mode with a different call.");
        Bullet("If that call is one character away from this station's call, the other station busted this call: its QSO is rejected as a busted call, and this one counts.", 1);
        Bullet("Otherwise this QSO's call is taken as busted and rejected.", 1);
        Bullet("**Nothing at all in the other station's log:** the QSO is not in log and is rejected (\"Not in log\"). The two QSOs must be within 10 minutes of each other: in 2026, KH6TU and VE7CV logged each other an hour apart, so both are rejected.");
        Bullet("The exception is a check log, which may hold only part of a station's operating. In 2026 the only W1AW/KH6 log was one operator's check log, so a QSO missing from a check log still counts. In 2026 this rule rejects 21 QSOs in 7 logs; no multiplier is lost.", 1);
        Bullet("Even then, a call on the bad call list, or one signed in a way the station never used (KN6BAZ alone, when its log, header and QSOs, shows only KN6BAZ/KH6), is rejected as a busted call. The way the station signed is checked before the location, so the reject report gives the call as the reason. (Added in 3.0.11.) KH7 is read as KH6: it covers all of Hawai'i, not only Kure (contest manager, added in 3.0.14).", 1);
        Bullet("A call with a call-area digit after its / (W1AW/7) is the same call operating in another state, which is allowed. If it sent a location outside Hawai'i (OR), it is a station with no log and the QSO counts; if it sent a Hawai'i district (MAU), it is busted. (Added in 3.0.11.)", 1);
        Bullet("**W1AW in 2026** ran several stations at once, in Hawai'i (W1AW/KH6 from LHN and MAU) and on the mainland. The contest manager ruled that W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good calls: none of them is busted, even when the bad call list has it (the 2026 list has W1AW/KH7). The location is checked as usual, with W1AW/7 QSOs compared only with each other, since W1AW/7 was a separate station. Other spellings (W1AW/KH, W1QW/KH6) are still busted. (Added in 3.0.14.)", 1);

        H1("7. Scoring");
        Bullet("**Check logs** aren't scored.");
        Bullet("**QSO points:** phone 2, CW 3, digital 3, for every QSO that wasn't rejected.");
        Bullet("**X-QSOs** earn the log that marked them no QSO points, no QSO count and no multiplier. The other station still gets credit for the QSO.");
        Bullet("**Multipliers for a Hawai'i station:** each counts once, not per band:");
        Bullet("the 14 Mult Map districts;", 1);
        Bullet("US states, including DC but not Hawai'i (your change, from 2027);", 1);
        Bullet("Canadian provinces;", 1);
        Bullet("DXCC entities: a station that sent DX counts as its country, found from its call sign prefix.", 1);
        Bullet("**Multipliers for a mainland or DX station:** each of the 14 districts once per band, at most 84 (6 bands × 14).");
        Bullet("**Score:** total QSO points × total multipliers.");
        Bullet("**For 2026:** because Hawai'i is no longer a multiplier for a Hawai'i station, the 11 Hawai'i logs that worked another Hawai'i district score one multiplier lower than the published 2026 results. The 2026 results stand.");

        H1("8. What the analyzer produces");
        Bullet("**Log status:** one line per log, with notes such as a missing name, a header problem or a log that sends more than one location.");
        Bullet("**Inspect folder:** copies of logs that couldn't be read, with the reason.");
        Bullet("**Review folder:** copies of logs that need review, each with a .txt file listing what to look at.");
        Bullet("**Corrected folder:** the logs corrected in the log editor. The analyzer uses these copies in place of the originals, which aren't changed.");
        Bullet("**Reject report, one per log:** every rejected QSO with the reason, and the multipliers the log earned.");
        Bullet("**Review report (Review.rpt):** QSOs that count but are worth a look. At present: unique calls that sent a grid and that QRZ.com has no record of.");
        Bullet("**Score sheet:** a CSV file and a PDF with each log's call, location, phone, CW and digital QSOs, total QSOs, multipliers, score and category. Every page of the PDF gives, at the foot, the analyzer version, when the logs were scored and the page number.");
        Bullet("**Run info.txt,** in the contest's output folder (for example HQP_2026), written each time the logs are scored: the analyzer version, when the logs were scored, the log folder, how many logs were analyzed and which were corrected, left out or couldn't be used, the Hawaii call list and bad call list used, and whether any QRZ.com lookup failed. It shows which version and which inputs produced a set of results.");
        Bullet("**Calls as logged** (called the Pre-analysis report until 3.0.14): a tab listing every call, the locations other stations logged for it and how often, for spotting busted calls, copying errors and stations that moved. It has a search box, the logs behind each location, and a check box, Only calls with more than one location, which is the location variation report: the calls other logs recorded in more than one place (22 in 2026, such as AH6WP). Export spreadsheet saves the calls listed as a workbook. It can be made before or after analysis.");

        H1("9. Questions for you");
        Number("**QRZ.com state or the station's own log.** When a station that sent a grid also sent a log, the state it sent in its own log is used rather than its QRZ.com address. Do you agree?");
        Number("**A Hawai'i grid for a call that isn't on the Hawaii call list, or is listed in the wrong district.** The QSO is usually rejected, even when the Hawai'i station's own log shows the district it sent. The list may be out of date: in 2026 it gives AH6HY as HON, but AH6HY sent PRL on all 86 of its QSOs, so KE8FT's two FT8 QSOs with AH6HY, logged with grids BL02 and BL11, are rejected (\"The entity is incorrect - HON --> PRL\"), although KE8FT logged what it received. Should the analyzer take the district from the Hawai'i station's own log instead, the way it does for mainland grids, and use the list only when that station sent no log?");
        Number("**County-line operation.** Your notes say HQP allows a station on a district line to send both districts, for example KOH/KON. The analyzer doesn't accept a combined exchange yet. The Hawai'i station's log is flagged for review for sending more than one location, which holds up the analysis. The other station's QSO is rejected, whether it logged KOH/KON (\"should be a Hawai'i district\") or only one of the two (it doesn't match what was sent). Two separate QSOs, one for each district, both count. Should a combined exchange be accepted, and if so, does the other station get one multiplier or both? No 2026 log used one.");
        Number("**PR logged for a Puerto Rico station.** Puerto Rico isn't a state, so the rules say its stations send DX, and a Hawai'i station that logged PR has the QSO rejected (\"The entity is incorrect - PR --> DX (PUERTO RICO)\"). In 2026 this rejects 7 QSOs, all on digital modes: AH6K's with KP4CC, and WH6EY's with WP4UAO, WP4UAN, NP3RK, KP4AA, WP4TZU and WP4QEC. PR can only mean Puerto Rico, and the pattern suggests the stations' digital software sent PR rather than DX. Should PR from a Puerto Rico call be accepted as DX, with Puerto Rico as the multiplier (and VI from a US Virgin Islands call the same way)?");
        Number("**Signal reports.** The rules say every station sends a signal report with its location. The analyzer has never compared the reports, only the locations, and we suggest leaving it that way. In the 2026 logs, 9,842 of the 9,862 reports are 599 and the other 20 are 59, so comparing them would only catch typing slips or 59 against 599 on phone, not a real copying error. Do you want signal reports checked, and if so, should a report that doesn't match reject the QSO?");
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
