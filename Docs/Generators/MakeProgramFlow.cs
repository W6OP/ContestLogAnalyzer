using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

// Writes "Program flow.docx". Usage: MakeProgramFlow <out.docx>. Build and run with MakeDocs.ps1.
static class MakeProgramFlow
{
    static Body body;
    static Numbering numbering;
    static int numberList = 2;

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
        Title("Contest Log Analyzer program flow");
        Subtitle("A technical walk through the W6OP Contest Log Analyzer 3.0.9 for a programmer: what happens to the logs from the moment a folder is opened to the score sheets, with the classes and methods that do it.");

        Para("This follows the code as it is in version 3.0.9 (December 2026). It describes what the code does, not what the contest rules say; the two log checking documents in this folder describe the rules. Where the code does something surprising, it is described as it is and listed again in section 14. Names in `this type` are classes, methods, properties and files in the solution.");
        Para("A few terms used throughout: the **log owner** is the station that sent the log (`ContestLog.LogOwner`, from its CALLSIGN: line). In a QSO, the **operator** is the log owner's side (`QSO.OperatorCall`, `OperatorName`, `OperatorEntity`) and the **contact** is the station worked (`ContactCall`, `ContactName`, `ContactEntity`). The **other side** of a QSO is the same QSO as logged by the contacted station, if it sent a log. **Entity** is the HQP location: a Hawai'i district, a US state, a Canadian province or DX.");

        // 1 ---------------------------------------------------------------
        H1("1. The projects and the classes that matter");
        Table(new[] { 2300, 2700, 4360 },
            new[] { "Project", "Class", "What it does in the flow" },
            new[] { "ContestLogAnalyzer (the exe)", "`MainForm`", "The whole workflow: opening a folder, the call lists, the three background workers (load, analyze, score), Log status and the reports. Also `LogEditorForm` (correcting a log) and `QrzCredentialStore`." },
            new[] { "AnalysisEngine", "`ContestDetector`", "Reads every log quickly and votes on the contest, the CW Open session and the year." },
            new[] { "", "`CabrilloFile`", "One pass over a log's lines: header tags, QSO lines, X-QSO lines." },
            new[] { "", "`LogProcessor`", "Builds one `ContestLog` from one file: header, QSOs, the per-log checks, the HQP entity work and the lookup dictionaries." },
            new[] { "", "`LogAnalyzer`", "The cross-log analysis: runs the contest analyzers over every log and holds the shared search steps (full search, without band, last chance, busted-call fault)." },
            new[] { "", "`HPQAnalyzer`, `CWOpenAnalyzer`", "The contest-specific checks and search levels, dupes, and (HQP) the entity checks." },
            new[] { "Cabrillo", "`ContestLog`, `LogHeader`, `QSO`", "The data model. `QSO`'s flag setters (`IsDuplicateMatch`, `CallIsBusted`, `IsInvalidEntity`...) also set `Status` and `ReasonRejected`." },
            new[] { "LogAnalyzerCommon", "`Utility`, `LevenshteinDistance`, enums", "Frequency to band, header text to enum, the edit distance used for busted calls; `QSOMode`, `HQPMults`, `RejectReason`, `QSOStatus`." },
            new[] { "ScoreEngine", "`ScoreHQP`, `ScoreCWOpen`", "Multipliers, points and the score of each log." },
            new[] { "PrintEngine", "`PrintManager`, `PDFGenerator`", "Inspect reasons, the reject reports, Review.rpt, the CSV score sheet, the Calls as logged workbook and the PDF score sheets." },
            new[] { "Support\\CallParser.dll", "`PrefixFileParser`, `CallLookUp`, `QrzSession`", "A separate repository, used as a DLL. Call sign prefix to country (`LookUpCall`, returning `Hit` objects with `Country`, `Province`, `Admin1`) and QRZ.com lookups (`LookUpQrz`, returning a `QrzRecord`, cached per call for the run). HQP only." });

        // 2 ---------------------------------------------------------------
        H1("2. The flow at a glance");
        Para("Everything to do with one log happens while it loads. Nothing that compares one log with another happens until **Start log analysis**. So the answer to \"are the logs processed as they load, or after all have loaded?\" is: both, but in two different senses. Each log is read, parsed, validated and partly checked on its own as it loads. Every check that needs another log (matching, not in log, busted calls, majority votes, the HQP contest period, dupes) waits for the analysis, when all the logs are in memory.");
        StartNumbers();
        Number("**Open a folder** (UI thread, `MainForm.OpenLogFolder`): list the .log files, detect the contest, session and year, choose the output folder, use corrected copies, log on to QRZ.com (HQP), find the call lists.");
        Number("**Load the logs** (background worker, `BackgroundWorkerLoadLogs`): one log at a time, in file name order, `LogProcessor.BuildContestLog` builds a `ContestLog`. A log that fails is excluded and copied to Inspect; a log that needs review is copied to Review. Log status shows the result.");
        Number("**Decide on the flagged logs** (UI thread): uncheck them, or correct them in the log editor (`ApplyCorrection` re-runs the load on the corrected copy). Analysis is blocked while a red or needs-review log is checked (`MainForm.BlockReason`).");
        Number("**Start log analysis** (background worker, `BackgroundWorkerAnalyzeLogs`): the included logs, sorted by owner, go to `LogAnalyzer.PreAnalyzeContestLogs`, which marks every QSO valid or rejected with a reason.");
        Number("**Score contest logs** (background worker, `BackgroundWorkerScoreLogs`): `ScoreHQP` or `ScoreCWOpen`, then the reject reports, Review.rpt, the CSV and PDF score sheets and Run info.txt.");
        Para("The three workers run one at a time; `MainForm.Busy` stops a second one starting. Within a worker everything is sequential: there is no parallelism, so the order of the logs matters in a few places (section 8.9).");

        // 3 ---------------------------------------------------------------
        H1("3. Start-up");
        Bullet("`Program.Main` allows one copy of the app (a named mutex; a second launch brings the open window forward and exits).");
        Bullet("`MainForm_Load` creates one `LogProcessor` and one `LogAnalyzer` for the life of the window and hooks their progress events.");
        Bullet("`LoadResourceFiles` reads two embedded text files into `ILookup` tables on the `LogProcessor`: `EmbedCounties_Ohio.txt` (`LogProcessor.Ohio`, four-letter county codes), `EmbedCounties_Kansas.txt` (`LogProcessor.Kansas`, three-letter codes) Each line is `code,name`.");
        Bullet("The CallParser prefix list is not loaded at start-up. It is loaded on a background `Task` (`LoadPrefixList`) the first time an HQP folder is opened, and the load worker waits for it before the first log is built. The CW Open never uses the CallParser.");

        // 4 ---------------------------------------------------------------
        H1("4. Opening a log folder");
        Para("`OpenLogFolder(folder)` runs on the UI thread, in this order. Any step that fails leaves every log listed on Log status as not loaded, with the reason.");

        H2("4.1 The file list");
        Bullet("`LogProcessor.BuildFileList`: every `*.log` in the folder itself (no subfolders).");
        Bullet("Every other step sorts the files by name, ignoring case, so file name order is the order logs are scanned, loaded and listed.");

        H2("4.2 Detecting the contest, session and year");
        Para("`ContestDetector.Detect(files)` reads every file in full (`File.ReadAllLines`) but looks at only two things in each: the first CONTEST: line and the QSO: lines. A file that can't be read gets an empty scan.");
        Bullet("**CONTEST: value.** The first line whose trimmed start is CONTEST: (any case). The value is normalized to upper case with everything but letters and digits removed, so CW-OPEN, cw open and CWOPEN are all CWOPEN, and looked up in a fixed table: CWOPSOPEN, CWOPEN and CWOPSCWOPEN are the CW Open; HIQSOPARTY, HAWAIIQSOPARTY and HQP are the HQP. An unknown value votes under its own upper case text.");
        Bullet("**Contest vote.** Each log with a CONTEST: value casts one vote. A contest is chosen only with more than half the votes. If an unknown contest wins, `MajorityKey` records it and nothing is loaded (\"Most logs are for ..., which this app doesn't score\").");
        Bullet("**CW Open session vote.** Every QSO line's time field (field 4, exactly four digits) votes for the session window it falls in: 0000–0359 is session 1, 1200–1559 session 2, 2000–2359 session 3; other times don't vote and dates are ignored. All logs vote, even ones with header problems. A session needs more than half of the in-window QSOs.");
        Bullet("**Year.** The most common year among the QSO dates (the first four characters of field 3) of the logs for the winning contest; on a tie the later year. With no readable date, the current UTC year. It names the output folder and picks the call list files.");
        Para("If the contest or the session can't be decided, every log is listed with its CONTEST: value and analysis is blocked until the logs are corrected and reloaded.");

        H2("4.3 The output folder");
        Bullet("Each contest has its own saved output folder (`Settings.OutputFolderHQP`, `OutputFolderCWOpen`), asked for the first time (`EnsureOutputFolder`).");
        Bullet("`SetupContestProperties` sets the base folder: `<output>\\HQP_2026`, or `<output>\\CW_OPEN_2026\\<session description>` for the CW Open. Inside it: Inspect, Report, Review, Score and Corrected.");
        Bullet("It also creates the scorer for the contest and a `PrintManager`, and tells `LogProcessor` and `LogAnalyzer` which contest is active.");

        H2("4.4 Corrected copies");
        Para("`UseCorrectedCopies`: a log corrected earlier in the log editor is kept as `Corrected\\<same file name>`. For every file that has one, the corrected copy is loaded instead of the original (the original is never changed). The folder is scanned again with the corrected copies; the new scan is used only if it gives the same contest, session and year.");

        H2("4.5 QRZ.com (HQP only)");
        Para("`EnsureQrzLogon` logs on with the logon saved in Windows Credential Manager, or asks for one. Without a logon the HQP logs are not loaded. The QRZ.com session is passed to the CallParser's `CallLookUp`.");

        H2("4.6 The call lists");
        Bullet("`FindCallListFile` looks at the folder's *.csv files. Only the letters of the file name count, upper case: a **bad call list** contains BAD (2026BadGood.csv); a **Hawaii call list** contains HICALL or HAWAII (2026_HiCalls.csv). If more than one file matches, only those with the contest year in the name are kept; the list is used only if exactly one file is left.");
        Bullet("`ReadCallPairFile` reads either kind: blank lines are skipped; the first line decides the separator (a comma if it has one, otherwise spaces and tabs); each value is trimmed and upper case; a line with fewer than two values is skipped and counted. The result is an `ILookup<string,string>` from the first value to the second.");
        Bullet("The bad call list (busted call → correct call) goes to `LogAnalyzer.BadCallList`. The Hawaii call list (call → district) goes to `LogProcessor.HawaiiCallList`. A missing Hawaii call list is asked for and is required for the HQP; a missing bad call list is asked for and can be declined (`AskForMissingCallLists`).");

        H2("4.7 Sorting the logs and starting the load");
        Para("`LoadLogFiles` makes one `LogEntry` per file:");
        Bullet("no CONTEST: line → an import problem (red), not loaded;");
        Bullet("a CONTEST: value for another contest → an import problem (\"Contest mismatch\"), not loaded;");
        Bullet("otherwise pending, to be loaded.");
        Para("`CreateFolders` deletes and recreates Inspect, Report, Review and Score (not Corrected). The load worker starts with the pending entries.");

        // 5 ---------------------------------------------------------------
        H1("5. Loading one log");
        Para("`BackgroundWorkerLoadLogs_DoWork` empties `LogProcessor.CallDictionary` and `NameDictionary`, waits for the HQP prefix list, then calls `LoadEntry` for each pending entry in file name order. `LoadEntry` calls `LogProcessor.BuildContestLog(file, contestLogs, session)`, which reads the log's corrected copy when there is one, otherwise the original; it only reads it. From 3.0.10 to 3.0.17 it read a copy in a Working folder, removed in 3.0.18. The steps below happen in that order. Any exception ends the log: see 5.12.");

        H2("5.1 Sorting the lines: CabrilloFile");
        Para("`CabrilloFile.Read(File.ReadAllLines(...))` makes one pass:");
        Bullet("A line that starts with QSO: (after any leading spaces, in any case) is a QSO line; one that starts with X-QSO: or XQSO: is an X-QSO line. Until 3.0.10 any line containing QSO: was taken as a QSO line, so a SOAPBOX: that mentioned one failed the log.");
        Bullet("Any other line with a colon after its first character is a header line. Its tag is the text up to and including the first colon; only the **first** line with each tag is kept, compared without regard to case. Every OPERATORS: line is kept, and the first CONTEST: line.");

        H2("5.2 The header: ProcessHeader and BuildHeader");
        Bullet("**START-OF-LOG:** is required; without it the log fails. Its value is the Cabrillo version: a value of three or more characters starting with 3 is version 3; a shorter value is taken as version 2; anything starting with neither 2 nor 3 leaves the header unbuilt and the log fails.");
        Bullet("`BuildHeader` reads each tag with a default for a missing line. `HeaderValue` trims and upper-cases and also uses the default for an empty value; `RawHeaderValue` only trims, and an empty value stays empty.");
        Table(new[] { 3000, 2400, 3960 },
            new[] { "Header line", "Default", "Notes" },
            new[] { "CALLSIGN:", "UNKNOWN", "Parsed like a QSO call (5.4): KH6/W1AW or W1AW/KH6 becomes W1AW. This is `ContestLog.LogOwner`. The text as written is kept in `CallSignAsSent`." },
            new[] { "CATEGORY-OPERATOR: (v3) or CATEGORY: (v2)", "SINGLE-OP", "Converted to `CategoryOperator` by its description. CHECKLOG makes the log a check log." },
            new[] { "CATEGORY-ASSISTED:", "ASSISTED", "" },
            new[] { "CATEGORY-BAND:, -POWER:, -MODE:, -STATION:, -TRANSMITTER:", "ALL, HIGH, MIXED, UNKNOWN, UNKNOWN", "Used only on the score sheets." },
            new[] { "CLAIMED-SCORE:", "0", "Commas removed; anything not a number becomes 999999." },
            new[] { "NAME:", "NONE", "The operator's name. A missing one is a note in the HQP; in the CW Open the log needs review (5.9)." },
            new[] { "Name Sent:", "NONE", "Cabrillo 2 only. With none, the name comes from the first QSO (5.7)." },
            new[] { "CONTEST:, LOCATION:, CLUB:, CREATED-BY:, SOAPBOX:, OPERATORS:, ADDRESS-STATE-PROVINCE:, ADDRESS-COUNTRY:", "", "Kept for the reports; not checked." });
        Bullet("Text is turned into an enum value by `Utility.GetValueFromDescription<T>`: tabs become spaces, runs of spaces become one, then the value must equal a `[Description]` (or the member name) exactly. A value that matches nothing gives the enum's first member.");
        Bullet("`AnalyzeHeader` fails the log if the call is UNKNOWN (no CALLSIGN: line) or the Name Sent: value is UNKNOWN or [BLANK].");
        Bullet("`CheckHeaderValues` records **header problems** (the log needs review, shown in red): a CATEGORY-OPERATOR: (or CATEGORY:) value that isn't one of the app's categories, or a CATEGORY-ASSISTED: value other than ASSISTED or NON-ASSISTED. The value is compared after the same whitespace clean-up and upper-casing; an empty or missing line is not a problem. A NAME: that is missing, NONE, UNKNOWN or [BLANK] is a **header note** only in the HQP; in the CW Open it sets `HeaderNameMissing`, which makes the log need review (since 2026-12-20). Otherwise the NAME: value is kept in `HeaderName`.");

        H2("5.3 The QSO lines: CollectQSOs");
        Para("`CollectQSOs` runs once for the QSO lines and once for the X-QSO lines. For each line:");
        StartNumbers();
        Number("`CleanQSOLine` removes every tab, collapses runs of spaces into one and trims. (Tabs are removed, not turned into spaces, so a tab must not be the only thing between two fields.)");
        Number("The line is split on single spaces. `CheckQSOLength` pads a line with fewer than 11 fields to 11 with the text MISSING_COLUMN. Fields after the 11th (a transmitter number, for example) are ignored.");
        Number("A `QSO` is filled from the fields:");
        Table(new[] { 700, 2700, 5960 },
            new[] { "Field", "Cabrillo", "QSO properties" },
            new[] { "0", "QSO: or X-QSO:", "not used" },
            new[] { "1", "frequency, kHz", "`Frequency`; its setter sets `Band` (5.5). Must be numeric or the log fails." },
            new[] { "2", "mode", "`OriginalMode` as written; `Mode` normalized (5.6), which also sets `HQPPoints`." },
            new[] { "3", "date yyyy-mm-dd", "`QsoDate`" },
            new[] { "4", "time HHMM", "`QsoTime`; CW Open: `SessionIsValid` (5.8)." },
            new[] { "5", "sent call", "`OperatorCall`, `OperatorPrefix`, `OperatorSuffix` (5.4)." },
            new[] { "6", "sent RST or serial", "`SentReport` as written; `SentSerialNumber` (5.7)." },
            new[] { "7", "sent name (CW Open) or location (HQP)", "CW Open: `OperatorName`. HQP: `OperatorEntity`, with Ohio and Kansas county codes turned into OH and KS (`CountyToState`). The property for the other contest is empty." },
            new[] { "8", "received call", "`ContactCallAsLogged` as written; `ContactCall`, `ContactPrefix`, `ContactSuffix` (5.4)." },
            new[] { "9", "received RST or serial", "`ReceivedReport`; `ReceivedSerialNumber`." },
            new[] { "10", "received name or location", "CW Open: `ContactName`. HQP: `ContactEntity`, counties to OH and KS. MISSING_COLUMN here makes the QSO `IncompleteQSO`." });
        Para("Every text field is upper case. `RawQSO` keeps the cleaned line for the reports. `QSODateTime` is parsed from the date and time when first read (`DateTime.TryParse` of \"yyyy-mm-dd HH:MM\"); a date or time that can't be read gives `DateTime.MinValue`.");

        H2("5.4 Call signs: ParseCallSign");
        Para("Calls are matched without their portable parts, so W1AW/KH6, KH6/W1AW and W1AW find the same logs. Once a QSO is matched, the portable part logged must be the one the other station sent (`MarkWrongCallDesignator`, 8.4). The part removed is kept as a prefix or suffix. For a call with a /, A is the text before the first / and B the text after it:");
        Bullet("B is QRP, P, M, MM, MOBILE, AE, AG, A or R: the call is A, with no prefix or suffix.");
        Bullet("B is all digits (W6OP/6): the call is A.");
        Bullet("A is longer than B: if A has a digit, the call is A and B is the suffix, but a B of two or more characters that has a digit (KH6, W6) is a prefix instead. If A has no digit, the call is A.");
        Bullet("A and B are the same length: if A has a digit, the call is A with suffix B; otherwise the call is B with prefix A.");
        Bullet("A is shorter than B: if B has a digit, the call is B with prefix A (KH6/N6JI is N6JI); otherwise the call is A with suffix B.");
        Para("Only the first / is considered. The same parsing gives the log owner from the CALLSIGN: line, so WD6T.log and WD6T-KH6.log (CALLSIGN: WD6T/KH6) both belong to WD6T.");

        H2("5.5 Frequency to band: Utility.ConvertFrequencyToBand");
        Table(new[] { 3000, 1500, 3000, 1860 },
            new[] { "kHz", "Band", "kHz", "Band" },
            new[] { "1800–2000", "160", "14000–14350", "20" },
            new[] { "3500–4000", "80", "18068–18168", "17" },
            new[] { "5000–6000", "60", "21000–21450", "15" },
            new[] { "7000–7300", "40", "24890–24990", "12" },
            new[] { "10100–10150", "30", "28000–29700", "10" },
            new[] { "", "", "50000–54000", "6" });
        Para("Anything else is band 0. A band shorthand in the frequency field (7 for 40 m, for example) is band 0. Both contests count only 160, 80, 40, 20, 15 and 10 m (5.8, 5.9).");

        H2("5.6 Modes: NormalizeMode");
        Para("The mode field must be one of the `QSOMode` names (SSB, USB, CW, DIGI, DG, PH, RTTY, RY, FT8, and a few category values), in any case (until 3.0.10, upper case only); anything else (FM, LSB) throws and the log fails. Then CW stays CW; RTTY, RY, FT8, DG and DIGI become DG; PH, SSB and USB become PH. Setting `Mode` sets `HQPPoints`: 3 for CW and digital, 2 for phone. All later mode comparisons use the normalized mode.");

        H2("5.7 Serial numbers and names");
        Bullet("`ConvertSerialNumber` first reads N as the CW cut number for 9 when the field is digits and N's starting with a digit, so 5NN gives 599 (until 3.0.10 it gave 5). It then takes the first run of digits in the field (O39 gives 39). A field with no digit throws \"Serial Number Format Incorrect\" and the log fails. The HQP stores its RST the same way; it is never compared.");
        Bullet("CW Open names are kept as written, upper case. Nothing else is done to them at load.");

        H2("5.8 X-QSOs and the per-log properties");
        Bullet("The X-QSOs are marked `IsXQSO` and merged into `QSOCollection`, so other logs can be matched against them; they never count for their own log (`QSO.CountsForScore` is valid or review, and not an X-QSO).");
        Bullet("Each QSO's `ParentLog` points at its log. `IsSingleBand` and `IsSingleMode` are true when every QSO is on the first QSO's band or mode (used by the fault scoring, 8.5).");
        Bullet("`AddPrintInformation` fills an empty `Operator`, `Station` or `OperatorName` from the first QSO.");
        Bullet("`CheckHeader`: any `ContactName` of MISSING_COLUMN fails the log (\"One or more columns are missing\"; in practice the CW Open, as the HQP leaves `ContactName` empty). A CHECKLOG category sets `IsCheckLog`. `NameSent` is the Name Sent: value, or the first QSO's sent name. An `OperatorName` of NAME fails the log.");
        Bullet("`CheckQSOCollection`: a log with no QSOs fails. For the CW Open, QSOs outside the session (field 4 not in the session's window; dates are not checked) are moved out of `QSOCollection` into `OutOfSessionQSOs`, so they are never matched or scored; a log with nothing left fails. Then, in both contests, any QSO whose status is not valid (in practice an incomplete line) fails the whole log, listing those QSOs.");

        H2("5.9 CW Open only");
        Bullet("`CheckSentNameConsistency`: the first QSO is the earliest non-X-QSO by `QSODateTime` (a stable sort, so file order breaks ties). Its sent name, trimmed, is `SessionSentName`. Every QSO, X-QSOs included, whose sent name differs from it (ignoring case and surrounding spaces) goes into `SentNameMismatchQSOs`, which makes the log need review.");
        Bullet("`CheckSentNameAgainstHeader` (since 2026-12-20): every QSO, X-QSOs included, whose sent name is neither the whole `HeaderName` (the NAME: line) nor one word of it goes into `HeaderNameMismatchQSOs`, which makes the log need review. Both sides go through `NormalizeName`: upper case, dots and quotes removed, brackets turned into spaces, single spaces; words are split at spaces and commas. A log with no NAME: has `HeaderNameMissing` set by `CheckHeaderValues` instead, and is skipped here.");
        Bullet("`MarkContestBand`: a valid QSO not on 160, 80, 40, 20, 15 or 10 m is rejected, `InvalidBand`.");
        Bullet("`MarkCWOpenMode`: a valid QSO whose mode isn't CW is rejected, `InvalidMode`.");

        H2("5.10 HQP only: entities");
        Para("**Is the log from Hawai'i?** Decided from the first QSO's sent location (`OperatorEntity`): three letters that are a Mult Map district (`HQPMults`: HIL, HON, KAL, KAU, KOH, KON, LNI, LHN, MAU, MOL, NII, PRL, VOL, WHN) make it a Hawai'i log; four to eight characters that are a valid grid are converted (below) and a Hawai'i grid makes it a Hawai'i log. Anything else (a state, a province, DX) is a mainland or DX log. The answer is `ContestLog.IsHQPEntity`.");
        Para("A **valid grid** (`ValidateGrid`) is two letters and two digits, looking only at the first four characters, so FN31pr is a grid.");
        Para("**A Hawai'i log** (`ProcessHawaiiOperators`), for each QSO:");
        Bullet("A contact call that is all letters or all digits is rejected, `InvalidCall`, and nothing else is done to the QSO.");
        Bullet("`IsHQPEntity` is set. A three-letter sent location that isn't a district marks the QSO `InvalidEntity`. A sent grid is converted (`ConvertGridToEntity`).");
        Bullet("`SetContactCountry` works out the contact's country from what was logged for it: two letters go to `SetContactEntity` (a state gives the USA, a province Canada, a district Hawai'i; DX is looked up by prefix and gives the country; anything else is rejected, `InvalidEntity`, with the prefix lookup's suggestion in the message); three letters must be a district (`SetHawaiiContactEntity`), else `InvalidEntity`; four to eight characters must be a grid, which is kept in `ContactGrid` and converted; anything else is `InvalidEntity`.");
        Bullet("For a US or Canadian contact whose location is known, `SetHQPEntityInfo` turns a logged DX into the state from the prefix lookup, and runs the county codes once more.");
        Bullet("**Every prefix lookup** goes through `CountryLookUp.Hits` (added in 3.0.12): the CallParser first; if its hits are for more than one DXCC entity, QRZ.com is asked and the hit for its entity is used; with no QRZ.com entry (or no logon, a failure, or an entity none of the hits has) the CallParser's first hit is used. Hits for one entity (a country and its province) need no QRZ.com. In the 2026 HQP logs only 3D2USU (Rotuma or Conway Reef) and FK4AP (New Caledonia or Chesterfield) have hits for two entities, and both stay with the first hit.");
        Para("**A mainland or DX log** (`ProcessNonHawaiiOperators`), for each QSO:");
        Bullet("The same invalid-call check.");
        Bullet("A sent location of exactly four characters that is a grid is converted.");
        Bullet("What was logged for the Hawai'i station must be a district (three letters, then `SetNonHQPEntityInfo` checks the sender's own location: DX is looked up by prefix and a failed lookup rejects the QSO, `EntityName`; a state, province or district is fine; anything else that isn't an Ohio or Kansas county makes the **whole log fail**, \"The operator entity is invalid\") or a Hawai'i grid (`GetHawaiinEntityFromGrid`, which takes the district from the Hawaii call list). Anything else, a grid outside Hawai'i included, is rejected, \"should be a Hawai'i district\".");
        Para("**Converting a grid** (`ConvertGridToEntity`), always on the first four characters, upper case:");
        StartNumbers();
        Number("A Hawai'i grid (a fixed list of 18: AL91, AL92, BJ91, BK01, BK02, BK09, BK10, BK11, BK18, BK19, BK29, BL01, BL02, BL10, BL11, BL20, BL28, BL29) goes to `GetHawaiinEntityFromGrid`: the call is looked up in the Hawaii call list and, if listed, takes its district; a call that isn't listed keeps the grid. Either way the QSO is marked as a Hawai'i one.");
        Number("Otherwise the home call (the longest part between slashes) is looked up on QRZ.com (`CallLookUp.LookUpQrz`). A US record (DXCC 291, or 6 for Alaska) with a state in the list of 50 states and DC gives that state; a Canadian record (DXCC 1) with a province gives the province. No record sets `ContactNotOnQrz`; a lookup that throws sets `ContactQrzLookupFailed` and adds \"QRZ.com lookup failed\" to the log's notes once.");
        Number("Without a state from QRZ.com, the call sign prefix (`CallLookUp.LookUpCall`) gives the country: Canada may give the province (`Admin1`), Alaska gives AK, anything else the country with the entity DX. A US or Canadian contact still without a state or province keeps the grid as its entity and is marked `ContactLocationUnknown` (it may be settled in the analysis, 7.2).");
        Para("After the entities, `MarkContestBand` rejects QSOs off the six bands, and `CheckSentEntityConsistency` finds the location the log sends most often (ties go to the one first in the file) as `SentEntity`; every QSO sending something else goes into `SentEntityMismatchQSOs`, which makes the log need review.");

        H2("5.11 The lookup dictionaries: BuildDictionaries");
        Para("These make the analysis fast: instead of searching every QSO of every log, it looks calls up. They are built as each log loads and rebuilt from only the included logs, in load order, if any log was left out or corrected (`RebuildDictionaries`).");
        Table(new[] { 2600, 2700, 4060 },
            new[] { "Dictionary", "Key → value", "Used for" },
            new[] { "`ContestLog.QSODictionary` (one per log)", "contact call → that log's QSOs with it", "Finding the QSOs a log has with one call, without scanning the log." },
            new[] { "`LogProcessor.CallDictionary`", "contact call → every log that has a QSO with that call", "Which logs worked a call: the candidate logs for matching, and whether a call is unique (only one log worked it)." },
            new[] { "`LogProcessor.NameDictionary` (CW Open)", "call → (name, count) pairs", "Every QSO adds one count for the name its operator sent and one for the name logged for its contact. The contact name check (8.7) takes the most common." });
        Para("Two HQP dictionaries, `SubmittedLogDictionary` and `QSOContactDictionary`, were built but never read, and were removed in 3.0.10. `LogAnalyzer` builds one more at the start of the analysis: `logsByOwner`, log owner → that owner's logs (usually one; WD6T and WD6T/KH6 are two), used through `LogsOwnedBy(call)`.");

        H2("5.12 A log that fails, and what Log status shows");
        Bullet("Any exception while building a log goes to `HandleExceptions`. The file read (the original or the corrected copy) is copied to Inspect, and `PrintManager.PrintInspectionReport` writes `Inspect\\<file>.txt` with `FailReason` (the reason and the failing lines). The log is not added to the list.");
        Bullet("`LoadEntry` then marks the entry excluded automatically, with the first line of the reason.");
        Bullet("A loaded log's Log status line lists, in order: QSOs outside the CW Open session, header problems, the sent-name note, the CW Open missing-NAME: note, the NAME: note, the sent-location note and header notes. A log that needs review (`ContestLog.NeedsReview`: a header problem, a sent-name mismatch, a CW Open log with no NAME: or a sent name that isn't in it, or a sent-location mismatch) is copied to Review with `<file>.txt` listing the QSOs to look at.");
        Bullet("**Correcting a log** (`LogEditorForm`, then `ApplyCorrection`) saves `Corrected\\<file>`, removes the log's old Review and Inspect copies, loads the corrected copy alone through `LoadEntry`, and rebuilds the dictionaries from every loaded log. If the analysis has already started, the whole folder is reloaded instead.");

        // 6 ---------------------------------------------------------------
        H1("6. Starting the analysis");
        Bullet("`BlockReason` must be null: the contest and session are known, no included log has an import problem or needs review, and at least one log is included.");
        Bullet("The first time, `ContestLogs` becomes the included logs; if any loaded log was left out, `RebuildDictionaries` drops its QSOs from every dictionary, so an excluded log neither confirms nor contradicts anyone.");
        Bullet("`BackgroundWorkerAnalyzeLogs_DoWork` sorts the logs by owner call (A to Z) and calls `LogAnalyzer.PreAnalyzeContestLogs(logs, CallDictionary, NameDictionary)`.");
        Bullet("Check logs and logs with `IsValidLog` false are not analyzed or scored, but they stay in the dictionaries, so other logs are matched against them.");

        // 7 ---------------------------------------------------------------
        H1("7. The analysis: PreAnalyzeContestLogs");
        H2("7.1 HQP: the contest period");
        Para("`MarkHQPOutsideContestPeriod` works out which weekend the contest was from the logs themselves (`HQPContestPeriodFromLogs`):");
        Bullet("For each QSO, `HQPWeekendStart` gives the last Saturday 1600 UTC at or before it (subtract 16 hours, step back to Saturday, add 16 hours).");
        Bullet("Each log votes for the weekend most of its valid, readable QSOs fall in (ties: the earlier weekend). The weekend with the most log votes wins; ties go to more QSOs, then the earlier weekend.");
        Bullet("The period is that Saturday 1600 UTC to 36 hours later minus a minute (Monday 0359 UTC). Every valid QSO outside it, in every log including check logs, is rejected, `OutsideContestPeriod`. A QSO with an unreadable date is outside.");

        H2("7.2 HQP: grids settled before matching");
        Para("Matching compares entities across logs, so every QSO that logged a grid (`ContactGrid` set) gets its final entity first, in `HPQAnalyzer.SetEntityFromGrid`:");
        Bullet("If the contacted station's own log has this QSO (`FindOtherSideForEntity`, below), what it sent there is the entity, whatever QRZ.com said. This covers a station operating away from where it is licensed.");
        Bullet("Otherwise, for a contact still `ContactLocationUnknown`, the state or province most other logs have for that call (from QSOs that didn't log a grid and aren't rejected for their entity; ties go alphabetically).");
        Bullet("The country is set to match (a state is the USA, a province Canada, a district Hawai'i, DX the prefix lookup's country) and `ContactLocationUnknown` is cleared.");
        Bullet("A valid QSO still `ContactLocationUnknown`, where the QRZ.com lookup didn't fail, is rejected, `NoStateForGrid`. If the lookup failed, it keeps its points but earns no multiplier.");

        H2("7.3 The main pass");
        Para("For each log, in owner order, skipping check logs and invalid logs:");
        StartNumbers();
        Number("`MarkIncorrectOperatorCallSigns` (both contests): every valid QSO whose sent call (field 5, parsed) isn't the log's call is rejected, `InvalidCall` (\"sent call --> log call\"). Until 3.0.10 this did nothing (section 14).");
        Number("HQP: `MarkIncorrectSentEntity`. A one-QSO log's sent location must be DX, a state, a province or a district. Otherwise the most used sent location wins and every valid QSO sending another is rejected, `InvalidSentEntity`. (A log that sends more than one location is normally held back for review before this.)");
        Number("HQP: `MarkDuplicates` (8.6), before any matching.");
        Number("For each QSO still valid, in file order: CW Open: `MarkIncorrectContactNames` (8.7), then, if still valid, `FindCWOpenMatchingQsos` (8.3). HQP: `CheckHQPQso`, which is `MarkCallDesignatorNotUsed` (8.4; a busted call stops here), then `MarkIncorrectContactEntities` (8.8), then, if still valid, `FindHQPMatchingQsos` (8.2), then a valid unique call that logged a grid not on QRZ.com becomes a review QSO, `UniqueCallNotOnQrz` (it scores, and is listed in Review.rpt).");
        Number("The Analysis list gets the log's QSO count and the count that `CountsForScore`.");
        Para("After every log has been through the main pass:");
        Bullet("HQP: `PromoteDuplicates` for each log (8.6).");
        Bullet("CW Open: `MarkDuplicates` for each log (8.6).");
        Para("An exception in the analysis is caught and shown in the Analysis list; the QSOs keep whatever state they reached.");

        // 8 ---------------------------------------------------------------
        H1("8. Matching QSOs in detail");
        H2("8.1 Before searching: unique calls and stations with no log");
        Para("Both contests start a QSO's match the same way, with dictionary lookups only:");
        Table(new[] { 3600, 5760 },
            new[] { "Condition", "Result" },
            new[] { "Nobody logged this log's owner (`CallDictionary` has no key for `OperatorCall`), and the contact call sent no log", "The contact call is checked against the bad call list: listed → rejected, `BustedCallSign` (\"logged --> correct\"); not listed → valid, `IsUniqueCall`. Matching ends. If the contact call sent a log, its log is searched (the QSO isn't in it)." },
            new[] { "Only one log worked the contact call (`CallDictionary[ContactCall]` has one log: this one), and it sent no log", "The same: bad call list → busted, otherwise a unique call, valid. Matching ends. Until 3.0.11 the log check was missing, so a station that sent a log but appeared in no other log was unique and never searched: KH6ML's QSO with JF1TEU counted although JF1TEU's log has it 15 minutes later with WHM." },
            new[] { "The contact call sent no log (`LogsOwnedBy(ContactCall)` is empty)", "HQP: valid, `NoMatchingLog`; there is nothing to check against. CW Open: the bad call list decides busted or unique, and `NoMatchingLog` is set. Matching ends." },
            new[] { "The QSO was already matched (`HasBeenMatched`)", "Nothing more to do: an earlier log matched it from the other side (8.9)." });
        Para("**The bad call list lookup** (`CheckBadCallList`) is exact: the call as logged (W1QW/KH6) first, then the parsed call (W1QW). This list is consulted only in the cases above, never for a call that appears in other logs.");
        Para("**The candidates.** Otherwise `FindOtherSideQSOs` collects, from every log in `CallDictionary[OperatorCall]` (every log that worked this log's owner), the QSOs whose contact is this operator and whose operator is this contact: an **exact** match of both parsed calls. Every search level below filters this one list. Candidates are not filtered by status, so a dupe or an already rejected QSO in the other log can be the match.");
        Para("**Time.** Every level that compares time accepts the two QSO times up to 10 minutes apart (`TimeInterval`, the absolute difference of `QSODateTime` in minutes, `<= 10`). Bands and modes are compared as the integer band and the normalized mode, exactly.");

        H2("8.2 The HQP search ladder");
        Para("Each level is a filter on the candidates (\"mine\" is the QSO being matched, \"theirs\" a candidate). The ladder stops at the first level that finds anything.");
        Table(new[] { 1500, 3700, 4160 },
            new[] { "Level (method)", "Compared", "Result" },
            new[] { "1 `FullParameterSearch`", "band, mode, their sent location = what I logged, what they logged = my sent location, time", "1 or more: matched with the first; both QSOs are valid and marked matched." },
            new[] { "2 `SearchWithoutEntity`", "band, mode, their sent location = what I logged, time", "They logged my location wrong. 1 or 2 found: each still-valid candidate is rejected, `InvalidEntity` (\"what they logged --> what I sent\"); mine is matched and stays valid." },
            new[] { "3 `SearchWithoutEntity(isOperator)`", "band, mode, what they logged = my sent location, time", "1 or 2: the candidate is rejected, `InvalidEntity` (\"what they sent --> what I logged\"). In practice 8.8 has usually already rejected mine for the same disagreement." },
            new[] { "4 `SearchWithoutBand`", "mode, both locations, time", "A band disagreement: the fault scoring (8.5) decides who logged the band wrong, and that QSO is rejected, `Band`. Equal scores: both keep the QSO." },
            new[] { "5 `SearchWithoutModeHQP`", "band, both locations, time", "A mode disagreement: the band plan, then the same fault scoring, on mode (8.5); the loser is rejected, `Mode`." },
            new[] { "Last chance (8.4)", "a busted call", "Found: one side is rejected as a busted call." },
            new[] { "Nothing", "", "Busted if the call is on the bad call list (`CheckBadCallList`). Otherwise rejected, `NotInLog`, unless any log the contact owns is a check log, in which case it stays valid." });

        H2("8.3 The CW Open search ladder");
        Para("The calls already match exactly in both directions (8.1). The exchange is a serial number and a name.");
        Table(new[] { 1500, 3700, 4160 },
            new[] { "Level (method)", "Compared", "Result" },
            new[] { "1 `FullParameterSearch`", "their sent name = name I logged, their sent serial = serial I received, serial they received = my sent serial, band, time", "Matched with the first; both valid." },
            new[] { "2 `SearchWithoutSerialNumber`", "name, band, time", "1 found: each side whose received serial isn't the other's sent serial is rejected, `SerialNumber` (\"received --> sent\"). More than 1: every candidate is linked to mine and is rejected if its received serial isn't my sent serial; mine is linked to the first and rejected only if no candidate sent the serial I received. (Until 3.0.10 mine always ended valid.)" },
            new[] { "3 `SearchWithoutNames`", "both serials, band, time", "1 or more found: mine is rejected, `ContactName` (\"name I logged --> name they sent\", the first candidate's name), and the candidates are linked to it. The other side keeps its QSO. (Until 3.0.10, with more than one, nothing was done.)" },
            new[] { "4 `SearchWithoutBand`", "name, both serials, time", "Fault scoring (8.5) on band; the loser is rejected, `Band`." },
            new[] { "5 (in `SearchWithoutBand`)", "name, both serials, band; no time", "1 found: matched, both valid (a clock error is not penalized)." },
            new[] { "Last chance (8.4)", "a busted call", "Found: one side is rejected as a busted call." },
            new[] { "Nothing", "", "The QSO stays valid. The CW Open has no not-in-log rule." });

        H2("8.4 Last chance: busted calls (the only fuzzy call comparison)");
        Para("`LastChanceMatch` runs when no level found anything. It looks in the log(s) of the station I logged, at all of their QSOs except those with my call (already searched exactly; until 3.0.10 it left out the calls matching their own call instead), for a QSO that matches mine on everything but the call:");
        Bullet("HQP level 6: band, mode, both locations, time. None found: level 7, band, mode, time, and either location matching. More than one found at level 6: level 8, band, mode and time only.");
        Bullet("CW Open level 6: name, both serials, band, time.");
        Para("If anything is found, `DetermineBustedCallFault` compares **my call** with the call each candidate logged, using `LevenshteinDistance.Compute` (the number of single-character insertions, deletions and substitutions to turn one into the other):");
        Bullet("The first candidate at a distance of exactly 1: they copied my call with one error. Their QSO is rejected, `BustedCallSign` (\"what they logged --> my call\"); both are marked matched, and mine stays valid.");
        Bullet("No candidate at distance 1: my QSO is rejected, `BustedCallSign`. The other station was working someone else at that moment, so I am taken to have logged the wrong call.");
        Para("Distance 1 is the only tolerance: a call with two errors (or a transposition, which is two edits) is never recognized as a bust of the right call.");
        Para("A bust is found from the side of the station whose call was copied wrong. In the 2026 HQP, VA7TTO logged `QSO: 7007 CW 2026-08-24 0359 VA7TTO 599 BC KH6KB 599 HIL` and KH6KB logged `QSO: 7008 CW 2026-08-24 0359 KH6KB 599 HIL VA7TTX 599 BC`. KH6KB's log has no QSO with VA7TTO, so VA7TTO's QSO reaches `LastChanceMatch`. Of KH6KB's 16 QSOs on 40 m CW from 0341 to 0359, the only one logged with BC is VA7TTX at 0359 (the location check is what narrows it to one). VA7TTX is one letter from VA7TTO, so KH6KB's QSO is rejected (\"VA7TTX --> VA7TTO\") and VA7TTO's is matched and stays valid. KH6KB's QSO had already been passed as a unique call (VA7TTX is in no other log); the bust found later overrides that.");
        Para("**The portable part** (`MarkWrongCallDesignator`, added in 3.0.11, both contests). The search compares calls without what is before or after their /, so W1AW/KH found W1AW/KH6's log and the QSO counted. Now, once a QSO is matched by the exact call, the part before or after the / that I logged must equal the one the other station sent (KH6/W1AW and W1AW/KH6 are the same; /P, /M, /QRP and the like are dropped when the call is read). If it differs, my QSO is rejected, `BustedCallSign` (\"W1AW/KH --> W1AW/KH6\"); the other station keeps its QSO. In the 2026 logs this rejects only AA1AO's QSO with W1AW/KH (156 to 138).");
        Para("**How the station signed** (`MarkCallDesignatorNotUsed`, added in 3.0.11, HQP). Before the entity check and matching, when the station logged sent a log, the portable part logged must be one found on the station's CALLSIGN: line or in its own QSOs, or the QSO is rejected, `BustedCallSign` (\"W1AW/KH7 --> W1AW/KH6\"), and no other check is made. This catches a QSO the station's log doesn't hold (a check log may not hold every QSO), and gives the call, not the district, as the reason. A suffix of digits only is dropped when the call is read, so W1AW/7 is checked as W1AW with no portable part. A call with a call-area digit after its / (W1AW/7, read from the call as logged) and a location that isn't a Hawai'i district (OR) is another station, the same call operating in another state; it sent no log, so the QSO counts (`NoMatchingLog`). With a Hawai'i district it is busted. In the 2026 logs: K6FA's W1AW/KH7 (572 to 539) and W5RAW's W1AW (2 to 0) are busted, three W1AW/7 QSOs with MAU now say busted call instead of the district, and two W1AW/7 QSOs with OR count (NH6Y 5320 to 5376, WD6T/KH6 45260 to 45384). **Changed in 3.0.14** (contest manager, 2026-12-15): KH7 is read as KH6 (it covers all of Hawai'i), and W1AW, which ran several stations at once, is never busted as W1AW, W1AW/7, W1AW/KH7 or W1AW/KH6 (`MultiStationCalls`, `IsMultiStationVariant`), by its own log, by `MarkWrongCallDesignator` or by the bad call list. Its location is checked as usual, but QSOs logged as W1AW/7 vote and look for the other side only among themselves (`MultiStationGroup`), since W1AW/7 was a separate station. K6FA 539 to 572, W5RAW 2 to 8, AH6K 2304 to 2470, WH6FBP 460 to 528, WH6EY 150624 to 150912.");

        H2("8.5 Who logged the band or mode wrong: the fault score");
        Para("When two QSOs agree on everything but the band (`LogAnalyzer.DetermineBandFault`) or the mode (`HPQAnalyzer.DetermineModeFault`), each side gets a score; the lower score is taken to be wrong, and equal scores leave both valid.");
        Bullet("**Rig control.** A frequency other than a band edge (1800, 3500, 7000, 14000, 21000, 28000) is taken as rig control: +1, and if the log is all on one band (or, for mode, all one mode) the score is 99 at once. A band-edge frequency: −1.");
        Bullet("**The 10 QSOs before and the 10 after** in the log's file order (`StepsBack`, `StepsForward`). For each neighbour: −1 if it was already found to have the wrong band (or, for the mode check, the wrong mode; until 3.0.10 the mode check looked at the wrong band going forward); +1 for rig control, else −1; +1 if it is on the same band (or mode) as the QSO next to it in the chain, else −1. Each step compares with the previous step's QSO, not the QSO being judged.");
        Bullet("A step past the end of the log scores +1.5. Looking back, a QSO at the very start of the log scores 10 × 1.5; a QSO a few lines in repeats the first QSO of the log for the remaining steps.");
        Bullet("**Mode only: the band plan first** (`RejectModeByBandPlan`, added in 3.0.11). Before the scores, each side's mode is checked against its own logged frequency (`ModeFitsFrequency`): CW or digital above the start of the US phone segment (3600, 7125, 14150, 21200, 28300) or phone below the lowest phone use anywhere (3600, 7040, 14100, 21150, 28300) doesn't fit. If exactly one side doesn't fit, that side is rejected, `Mode`. 160 m and band-edge frequencies are never judged this way. Without it, two single-mode logs with rig control both scored 99 and both kept the QSO: N6GEO logged CW at 21270 and 21322 with stations that logged phone.");

        H2("8.6 Dupes");
        Para("**HQP** (`HPQAnalyzer.MarkDuplicates`, per log, before matching): a dupe is a valid QSO with the same contact call, band and mode, unless both logged a Hawai'i district and the districts differ (a station that moved can be worked again). The first QSO of each set in file order is kept (`QSOHasDupes`) and still matched normally; the others are rejected, `DuplicateQSO`, with `FirstMatchingQSO` pointing at the kept one. A mainland location logged differently doesn't break a dupe.");
        Para("**Corrections** (`MarkCorrectedQSOs`, HQP, added in 3.0.14, run first by `MarkDuplicates`): when a log has the same contact call on the same band and mode again within `CorrectionMinutes` (3), with a different entity or a different call as logged, and not in different Hawai'i districts, the later QSO is the station's correction. The earlier one becomes its dupe (`FirstMatchingQSO` the later QSO), so the later one is scored, keeps the set when the call is worked again later, and `PromoteDuplicates` can still fall back to the earlier one if the later is rejected. 2026: KH6TU's K9DX IL at 1948 is now the dupe of K9DX/3 DE at 1949 (no score change); CW Open is unchanged.");
        Para("**A log without the mode** (HQP, added in 3.0.14): in `SelectQSOs`, when nothing matches (after `LastChanceMatch` and the bad call list) and none of the logs the contacted station sent has a QSO in this QSO's mode, the QSO is `NoMatchingLog`, as if the station sent no log, and counts, instead of `NotInLog`. 2026: ten FT8 QSOs of KH6HAM and WH6EY with K5CM, WD0BRP, N5KW, VE3RQ, F4BHK and K0TC count (KH6HAM 33801 to 34485, WH6EY 150912 to 152640); CW Open is unchanged.");
        Para("`PromoteDuplicates` (HQP, after every log is analyzed): for each set whose kept QSO ended up rejected for another reason, the next dupe in file order is made valid, its links cleared, and run through `CheckHQPQso`; if it fails it keeps its own reason and the next is tried, until one passes. The dupes after the one that passes become its dupes. This runs last because checking one log can reject a QSO in another.");
        Para("**CW Open** (`CWOpenAnalyzer.MarkDuplicates`, per log, after every log is matched): of the QSOs that still count, sorted by time (file order for ties), the first with each call on each band counts and the rest are rejected, `DuplicateQSO`. Mode isn't part of it (the CW Open is CW only). Dupes are matched like any other QSO, so the other station's QSO can still be checked against them.");

        H2("8.7 CW Open: the name logged for the other station");
        Para("`MarkIncorrectContactNames` runs on each valid QSO before matching. It takes all the names counted for the contact call in `NameDictionary` (5.11). With only one name, there is nothing to check. Otherwise the most counted name is the right one (on a tie, the name whose count was raised most recently); a QSO whose logged name isn't exactly that name is rejected, `ContactName` (\"logged --> majority\"). A station that sent a log contributes one count per QSO for its own sent name, so its own log usually decides.");

        H2("8.8 HQP: the location logged for the other station");
        Para("`MarkIncorrectContactEntities` runs on each valid QSO before matching (not for a QSO that logged a grid: its entity was settled in 7.2).");
        StartNumbers();
        Number("**The other side** (`FindOtherSideForEntity`): in the log(s) of the station I logged, its QSOs with my call, on the same band and the same mode, within 10 minutes; the nearest in time wins. If one is found, the location it sent is the truth: if what I logged differs (ignoring case), my QSO is rejected, `InvalidEntity` (\"logged --> sent\"). Either way the check ends here.");
        Number("**Nearby vote** (added in 3.0.13), when there is no other side: the QSOs in other logs with this contact call on the same band and mode within 10 minutes (leaving out QSOs already rejected for their entity). The QSO is rejected if at least two of them logged one other location and they outnumber those that logged mine (counting my QSO); it is accepted if any of them logged mine. Otherwise (nothing nearby, or a single QSO disagreeing) the next step decides. A call can be on the air from two places at once (W1AW/KH6 from LHN and MAU in 2026), so the stations working it at the same time say more than the whole weekend.");
        Number("**Majority vote**, when the nearby vote doesn't decide: every QSO in every log with this contact call in the same mode, or in every mode when no other QSO is in this mode (same mode added in 3.0.14: W1AW/KH6 worked digital only from MAU, while phone and CW, mostly LHN, outvoted it). If they all logged the same location, it is accepted. Otherwise the location logged most often (leaving out QSOs already rejected for their entity; ties alphabetically) is taken as right.");
        Number("**Lookup**, when no location was logged more than once: the prefix lookup's country. For the USA, a logged two-letter state is accepted; a logged longer value or a province is compared with the lookup's province. For Canada, a province or a longer value is compared with `Admin1`, and any other two-letter value is accepted. Hawai'i is accepted. Any other country is expected as its country name, or as DX for a Hawai'i station's QSO.");
        Number("The QSO is rejected, `InvalidEntity` (\"logged --> expected\"), if the expected value does not **contain** what was logged, ignoring case. This is a substring test: a logged CA is accepted against an expected California.");

        H2("8.9 Order matters: matching from both sides");
        Bullet("When log A's QSO matches log B's, **both** are marked `HasBeenMatched` and linked through `MatchingQSO`. When B's turn comes, its QSO is not searched again (8.1), though its own entity or name check (8.7, 8.8) still runs first.");
        Bullet("The searches can also reject the other side's QSO (a busted call, a wrong location, a wrong serial number, the band or mode fault). So a QSO in a log late in the alphabet may already be rejected before its own log is analyzed, and is then skipped by the main pass.");
        Bullet("The logs are processed in owner order, A to Z, and each log's QSOs in file order. The results can differ if that order changes; the HQP's `PromoteDuplicates` and the CW Open's dupe marking run after the main pass for this reason.");

        // 9 ---------------------------------------------------------------
        H1("9. Exact and fuzzy comparisons: a summary");
        Table(new[] { 2200, 3300, 3860 },
            new[] { "What", "How it is compared", "Where" },
            new[] { "Call signs", "Exact, after parsing (portable parts removed, upper case). After matching, the portable part too (KH6/W1AW = W1AW/KH6).", "`FindOtherSideQSOs`, every dictionary; `MarkWrongCallDesignator`." },
            new[] { "Busted calls", "Fuzzy: Levenshtein distance exactly 1 between my call and the call the other station logged.", "`DetermineBustedCallFault`" },
            new[] { "Bad call list", "Exact: the call as logged, then the parsed call.", "`CheckBadCallList`" },
            new[] { "Band", "Exact integer band from the frequency ranges.", "All search levels." },
            new[] { "Mode", "Exact, after normalizing to CW, PH or DG.", "HQP levels, dupes, entity check." },
            new[] { "Time", "Within 10 minutes either way. The CW Open's level 5 ignores time. The HQP contest period is a weekend voted from the logs.", "All search levels; `MarkHQPOutsideContestPeriod`." },
            new[] { "CW Open name (matching)", "Exact, upper case.", "Search levels 1, 2, 4, 5." },
            new[] { "CW Open name (logged for the contact)", "Exact against the majority name.", "`MarkIncorrectContactNames`" },
            new[] { "CW Open sent name", "Ignoring case and surrounding spaces, against the first QSO's.", "`CheckSentNameConsistency`" },
            new[] { "CW Open sent name against NAME:", "The whole NAME: or one word of it, ignoring case, dots, quotes and brackets.", "`CheckSentNameAgainstHeader`" },
            new[] { "Serial numbers", "Exact integers, from the first run of digits in the field.", "CW Open search levels." },
            new[] { "HQP locations (matching)", "Exact strings, after county codes become OH and KS and grids become entities.", "HQP search levels." },
            new[] { "HQP locations (entity check)", "Against the other side: exact, ignoring case. Against the vote or lookup: the expected value must contain the logged one, ignoring case.", "`MarkIncorrectContactEntities`" },
            new[] { "Grids", "Two letters and two digits (first four characters); Hawai'i grids from a fixed list.", "`ValidateGrid`, `ConvertGridToEntity`" },
            new[] { "CONTEST: header", "Upper case, letters and digits only, against a fixed table.", "`ContestDetector`" },
            new[] { "Header categories", "Tabs to spaces, single spaces, trimmed, upper case, then exact.", "`CheckHeaderValues`, `GetValueFromDescription`" },
            new[] { "Call list file names", "Letters only, upper case, containing BAD, HICALL or HAWAII.", "`FindCallListFile`" });

        // 10 --------------------------------------------------------------
        H1("10. Scoring");
        Para("`BackgroundWorkerScoreLogs_DoWork` calls the contest's scorer with the analyzed logs, which it sorts by owner, Z to A. Check logs and invalid logs aren't scored. Only QSOs that `CountsForScore` (valid or review, not an X-QSO) count.");
        H2("10.1 HQP (ScoreHQP)");
        Bullet("**Points:** the sum of `HQPPoints`: 3 for CW and digital, 2 for phone.");
        Bullet("**A Hawai'i log's multipliers** (`TotalMultipliersForHPQContestant`): each different location logged for the contacts, once for the whole contest (not per band or mode): districts, states and provinces by their code, and DX by the contact's country. A contact still `ContactLocationUnknown` earns none. Hawai'i itself isn't a multiplier for a Hawai'i station.");
        Bullet("**A mainland or DX log's multipliers** (`TotalMultipliersForNonHPQContestant`): each district once per band, whatever the mode (at most 14 × 6 = 84; there is no separate cap).");
        Bullet("**Score:** points × multipliers. The CSV also gets the phone, CW and digital QSO counts.");
        Bullet("The QSO flagged `IsMultiplier` is the first counting QSO with that country or location (Hawai'i log) or the first counting QSO with that district on that band (mainland log; until 3.0.10 the first counting QSO on the band, which might be another district's). Nothing reads the flag.");
        H2("10.2 CW Open (ScoreCWOpen)");
        Bullet("**QSOs:** each counting QSO is one point.");
        Bullet("**Multipliers:** each different contact call, once per session (`MarkMultipliers` flags the first counting QSO with each call).");
        Bullet("**Score:** QSOs × multipliers (just the QSOs if there are no multipliers).");

        // 11 --------------------------------------------------------------
        H1("11. Reports and files");
        Table(new[] { 2800, 2300, 4260 },
            new[] { "File", "Written by", "When and what" },
            new[] { "Inspect\\<log>, <log>.txt", "`LogProcessor.CopyFileToInspectFolder`", "At load: a copy of each log that couldn't be read, and why." },
            new[] { "Review\\<log>, <log>.txt", "`MainForm.CopyLogToReviewFolder`", "At load: logs that need review, and the lines to look at." },
            new[] { "Corrected\\<log>", "The log editor", "Corrected copies, used in place of the originals." },
            new[] { "Report\\<call>.rpt", "`PrintManager.PrintLogSummaryReports`", "At scoring: one per log, every rejected QSO with its reason and the other side, and the multipliers. Two logs with one owner are named from their CALLSIGN: lines (WD6T.rpt, WD6T-KH6.rpt)." },
            new[] { "Review\\Review.rpt", "`PrintManager.PrintReviewReport`", "At scoring: review QSOs (unique calls that logged a grid and aren't on QRZ.com)." },
            new[] { "Score\\ CSV and PDF score sheets", "`PrintManager`, `PDFGenerator`", "At scoring. The PDFs (PDFsharp-MigraDoc 6.2.4) carry the version and time on each page." },
            new[] { "Run info.txt (base folder)", "`MainForm.WriteRunInfo`", "At scoring: version, time, logs used, left out and corrected, call lists, failed QRZ.com lookups." },
            new[] { "Report\\Calls as logged.xlsx (CW Open: Calls as logged <session>.xlsx)", "`PrintManager.CollectCallsAsLogged`, `WriteCallsAsLogged`", "On request, before or after analysis: the Calls as logged tab lists every call and the name or location copied for it, with counts; Export spreadsheet writes the workbook (the Report folder unless another is chosen). Called the Pre-analysis report until 3.0.14." });

        // 12 --------------------------------------------------------------
        H1("12. The other tools");
        Bullet("**Compare logs:** lists the QSOs in each of two logs with the other call (exact call match), side by side.");
        Bullet("**Log search:** every QSO in every analyzed log whose contact call is exactly the text entered.");
        Bullet("**Calls as logged** (the Pre-analysis report until 3.0.14): see section 11.");

        // 13 --------------------------------------------------------------
        H1("13. QSO status and reasons");
        Para("`QSO.Status` is `ValidQSO`, `InvalidQSO`, `ReviewQSO` (counts, but listed in Review.rpt) or `IncompleteQSO` (fails the log at load). `ReasonRejected` holds one reason and starts at `None`; the flag setters on `QSO` set both, and setting a flag back to false restores the QSO only if its reason is still that flag's. A later check can overwrite an earlier reason, which is why most checks look at `Status` first.");
        Table(new[] { 2700, 6660 },
            new[] { "Set at", "Reasons" },
            new[] { "Load", "`InvalidCall`, `InvalidEntity`, `EntityName`, `InvalidBand`, `InvalidMode`, `InvalidSession` (CW Open; those QSOs are taken out of the log)." },
            new[] { "Analysis, before matching", "`InvalidCall` (sent call not the log's), `OutsideContestPeriod`, `NoStateForGrid`, `InvalidSentEntity`, `DuplicateQSO` (HQP), `ContactName` and `InvalidEntity` (majority and other-side checks)." },
            new[] { "Matching", "`BustedCallSign`, `NotInLog`, `InvalidEntity`, `SerialNumber`, `ContactName`, `Band`, `Mode`; `UniqueCallNotOnQrz` (review)." },
            new[] { "After matching", "`DuplicateQSO` (CW Open); HQP promoted dupes take the reason of their own check." });

        // 14 --------------------------------------------------------------
        H1("14. Things a programmer should know");
        Para("Oddities found while writing this document, and what 3.0.10 did about each.");
        Bullet("**Fixed in 3.0.10:**");
        Bullet("`MarkIncorrectOperatorCallSigns` set `IsIncorrectOperatorCall = false`, so a QSO line with someone else's call in field 5 was never rejected. It now rejects it, `InvalidCall`.", 1);
        Bullet("The band fault message in `SearchWithoutBand` printed the QSO object (W6OP.ContestLogAnalyzer.QSO --> 20) instead of its band.", 1);
        Bullet("`InspectNextQSOsForMode` subtracted for neighbours with the wrong band instead of the wrong mode.", 1);
        Bullet("CW Open `SearchWithoutNames` with several candidates set `HasBeenMatched` and then looped only while it was false, so nothing was linked or rejected.", 1);
        Bullet("`LastChanceMatch` left out the contacted station's call (`x.Key != qso.ContactCall`) instead of mine (`qso.OperatorCall`).", 1);
        Bullet("CW Open `SearchWithoutSerialNumber` with several candidates rejected my QSO on one candidate and cleared it on the next, so mine always ended valid.", 1);
        Bullet("`CabrilloFile` took any line containing QSO: as a QSO line.", 1);
        Bullet("Modes were parsed case-sensitively, so cw failed the log.", 1);
        Bullet("A dead 84 multiplier cap in `TotalMultipliersForNonHPQContestant` was removed; the unused `SubmittedLogDictionary`, `QSOContactDictionary`, `CountryPrefixes` and `EmbedCountryPrefixes.txt` were removed.", 1);
        Bullet("`BuildContestLog` read the original (or corrected) file rather than the Working copy; it now reads the Working copy, the one moved to Inspect if the log fails.", 1);
        Bullet("The mainland `IsMultiplier` flag now marks the first QSO with each district on each band.", 1);
        Bullet("A new QSO's `ReasonRejected` started at `Band`, the first value of `RejectReason`, so every valid QSO carried that reason. It now starts at `None`. Nothing read the reason of a valid QSO, so nothing visible changed.", 1);
        Bullet("**Left as it is: candidates aren't filtered by status** (8.1). A rejected QSO in the other log can still confirm or contradict mine. This is intended: a CW Open dupe is rejected only after matching (2026-12-11 note in ContestNotes.md) and still has to confirm the other station's QSO, and an HQP QSO rejected for, say, the wrong location was still made.");
        Bullet("**Effect on the 2026 logs:** no score changed in the HQP or in CW Open Session 3. Five CW Open reject reports changed: four band messages now show the band, and DK9PY's QSO with KU8E at 2118 is now rejected for a received serial of 34 (KU8E sent 134) instead of its 2119 dupe being listed. 657 HQP mainland QSOs moved their (unused) multiplier flag.");
    }
    // ---------------------------------------------------------------- writing

    static void Title(string text) => body.Append(P("Title", text));
    static void Subtitle(string text) => body.Append(P("Subtitle", text));
    static void H1(string text) => body.Append(P("Heading1", text));
    static void H2(string text) => body.Append(P("Heading2", text));
    static void Para(string text) => body.Append(P(null, text));

    static void Bullet(string text, int level = 0)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = level }, new NumberingId { Val = 1 }));
        body.Append(p);
    }

    // each numbered list starts again at 1
    static void StartNumbers()
    {
        numberList++;
        numbering.Append(new NumberingInstance(
            new AbstractNumId { Val = 2 },
            new LevelOverride(new StartOverrideNumberingValue { Val = 1 }) { LevelIndex = 0 }) { NumberID = numberList });
    }

    static void Number(string text)
    {
        Paragraph p = P("ListParagraph", text);
        p.ParagraphProperties.Append(new NumberingProperties(new NumberingLevelReference { Val = 0 }, new NumberingId { Val = numberList }));
        body.Append(p);
    }

    // a table with a shaded heading row that repeats on each page; widths in twips
    static void Table(int[] widths, string[] heading, params string[][] rows)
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

        table.Append(Row(widths, heading, true));
        foreach (string[] row in rows) table.Append(Row(widths, row, false));

        body.Append(table);
        // a little space after the table
        body.Append(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = "0", After = "60" })));
    }

    static TableRow Row(int[] widths, string[] cells, bool heading)
    {
        TableRow row = new TableRow();
        if (heading) row.Append(new TableRowProperties(new TableHeader(), new CantSplit()));
        else row.Append(new TableRowProperties(new CantSplit()));

        for (int i = 0; i < widths.Length; i++)
        {
            TableCellProperties props = new TableCellProperties(new TableCellWidth { Width = widths[i].ToString(), Type = TableWidthUnitValues.Dxa });
            if (heading) props.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "D9E2F3" });
            Paragraph p = P("TableText", heading ? "**" + cells[i] + "**" : (i < cells.Length ? cells[i] : ""));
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
