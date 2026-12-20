# Contest Log Analyzer notes

Rules from the contest organizers, how the contest manager works with the app,
and decisions about how the app applies the rules. Add a dated entry when a rule
or a decision changes.

## How the contest manager works

1. **Load logs.** Drop a folder of Cabrillo logs on the window, or click
   **Load logs** to browse for one. The app works out the contest, year and
   session from the logs and lists every log on **Log status** with an
   **Include** check box.
2. **Read the notes on Log status.** A log with a problem is shown in amber or
   red with a note. Logs the app could not read are excluded automatically and a
   copy is placed in the **Inspect** folder. Logs that need review stay checked
   and a copy is placed in the **Review** folder.
3. **Decide about each flagged log.** The app does not decide, but **Start log
   analysis** stays disabled while a log with a header problem (red) or a log
   that needs review is checked (2026-12-08). Out-of-session QSOs do not block
   analysis; those QSOs get no credit. The contest manager either:
   - unchecks **Include** to leave the log out, or
   - double-clicks the log on Log status, or right-clicks it and chooses
     **Edit**, to correct it in the log editor (see "Correcting a log on Log
     status" below), or
   - corrects the log some other way, copies it into the input folder and
     clicks the **Reload** button (the circular arrow next to Load logs).
4. **Start log analysis**, then **Score contest logs**.

### Correcting a log on Log status (2026-12-10)

Double-clicking a log on Log status (anywhere but its check box), or
right-clicking it and choosing **Edit**, opens it in the app's log editor.
The editor shows what is wrong with the log above the text and selects the
first line to fix (the bad header line, or the first QSO that needs review).
**Save and check** saves a corrected copy in a **Corrected**
folder in the contest's output folder
(`<output folder>\<CONTEST>_<Year>\Corrected`, in the session folder for the
CW Open), and checks the log again. **Cancel** saves nothing; closing
the window with changes asks whether to save them.

**Find**, above the log, locates text in a long log, ignoring case. It goes
to the first match as you type and shows which match is selected (for
example 3 of 12); **Previous** and **Next**, or Enter, step through the
matches and wrap around. Finding doesn't count as a change.

The first version (2026-12-10) opened the log in Notepad and watched the
Corrected folder for the save. The Windows 11 Notepad doesn't ask to save
when a tab is closed: it keeps the unsaved text in its own session, so a
correction could look made in Notepad and never reach the file. The editor is
in the app so a correction is either saved and checked, or not made.

- **The original in the log folder is never changed.** The first correction
  saves the copy in Corrected; later ones open the copy already there.
- **Save and check checks that one log again.** Its Log status line updates
  without loading the other logs again or changing which logs are included.
  Old Review and Inspect copies of the log are replaced by what the new check
  finds.
- **Corrected copies are used from then on.** Every later load uses a log's
  corrected copy in place of the original, and its status starts "Loaded from
  Corrected". Unlike the other folders, Corrected is never deleted. To go back
  to the original, delete the file from Corrected and reload.
- **All the logs are loaded again instead** when analysis has already started
  (the app warns before opening the log), and for a log that wasn't loaded
  because of a CONTEST: problem.
- **A log that couldn't be read** (excluded automatically) can be corrected
  the same way; it is included once it loads.
- **The file's encoding is kept:** UTF-8 when the log is valid UTF-8, otherwise
  the Windows code page that older loggers write. Line ends are saved as CR LF.
- Corrected copies are kept per output folder: after changing the output
  folder, the copies in the old one are not used.
- The analyzer still accepts only the exact header values: for example
  `CATEGORY-ASSISTED: NON ASSISTED` must be corrected to `NON-ASSISTED`
  (the contest manager wants to go through the correction, 2026-12-10).

### Output folder (2026-12-08)

The contest manager chooses where results are saved. Each contest has its own
output folder (since 2026-12-10; before, one folder served both contests, so
after the HQP chose one the CW Open never asked). The app asks the first time
logs of a contest are loaded, and again if that contest's folder no longer
exists. The choices are saved between runs (`OutputFolderHQP` and
`OutputFolderCWOpen` in the user settings). **Output folder** in Contest
details shows the folder for the open folder's contest ("Set for each contest"
before a folder is opened); click it to change that contest's folder.
Changing it while logs are loaded loads them again, so analysis and scoring
must be run again.

The dialog starts at the contest's own folder; for a contest without one, at
the other contest's folder, or at the single folder earlier versions saved
(`OutputFolder`, now used only for that), or Documents. So after updating,
each contest asks once.

Results go to `<output folder>\<CONTEST>_<Year>`, with a `<Session>` folder
below that for CW Open, for example `D:\Contests\CW_OPEN_2026\Session 3`.
Before 3.0 they went to `Documents\W6OP\LogAnalyser\<CONTEST>_<Year>`; results
already there are not moved.

The Inspect, Report, Review and Score folders in that folder are
deleted and recreated every time logs are loaded, so corrected logs belong in
the Corrected folder (correct the log from Log status) or the input folder,
not in those folders. The Corrected folder is kept.

### Header checks (2026-12-08)

When a log loads, the app checks its header:

| Header line | Missing or empty | Value that is not valid |
|---|---|---|
| `CALLSIGN:` | Log excluded, copy in Inspect | n/a |
| `CATEGORY-OPERATOR:` (`CATEGORY:` in Cabrillo 2) | `SINGLE-OP` is used | Log needs review (red) |
| `CATEGORY-ASSISTED:` | `ASSISTED` is used | Log needs review (red) |
| `NAME:` | Note on Log status, no review | n/a |

A valid `CATEGORY-ASSISTED:` value is `ASSISTED` or `NON-ASSISTED`. A valid
`CATEGORY-OPERATOR:` value is one the app recognizes: `SINGLE-OP`, `MULTI-OP`,
`CHECKLOG` and the older combined forms such as `SINGLE-OP LOW`.

A log that needs review is copied to the Review folder with a `.txt` file
listing the problems, and analysis waits until it is unchecked or corrected
in the log editor (see "Correcting a log on Log status").

A missing or empty `NAME:` never holds up analysis, in either contest: it is
only a note on Log status (`ContestLog.HeaderNotes`, which `NeedsReview`
doesn't count). For the Hawaii QSO Party the name isn't needed for scoring,
but the note is kept on purpose because the HQP manager finds it useful to
know. For CW Open the name matters. In the 2026 HQP logs, 8 logs have no
name (JG1FMA, KN6BAZ-KH6, N5JDT, N9TG, VA7TTO, VE3SIF, W8KNX, WH6FBP); all
of them load and are scored.

Before this change an unrecognized category value was silently replaced with
`SINGLE-OP` or `ASSISTED`, and only the literal values `UNKNOWN` and `[BLANK]`
excluded a log.

Code: `LogProcessor.AnalyzeHeader()` and `LogProcessor.CheckHeaderValues()`
(AnalysisEngine), `ContestLog.HeaderProblems` and `ContestLog.HeaderNotes`
(Cabrillo).

## Performance

### How to measure

Time the work before and after a change, and check the results did not
change. Use a small harness that loads a folder of logs through
`LogProcessor.BuildContestLog()` the way the app does, times it and writes
every header field and QSO of every log to a text file, so two builds can be
compared with `diff`. Use the 2026 Session 3 logs (282 logs).

### Header reading (2026-12-08)

Before, each header field searched the whole file with its own LINQ query
(about 25 passes over every line, QSO lines included), and each category
value was looked up in its enum by reflection every time.

Now:

- `CabrilloFile.Read()` (AnalysisEngine) sorts the lines in one pass: the
  first line of each header tag, the `OPERATORS:` lines, and the QSO and
  X-QSO lines.
- `LogHeader` (Cabrillo) is read only: every property is set by its
  constructor in `LogProcessor.BuildHeader()` and never changes after.
- The name a log sends moved from `LogHeader.NameSent`, which used to be
  overwritten with the first QSO's name, to `ContestLog.NameSent`.
  `LogHeader.NameSent` is now only the `Name Sent:` header line.
- `HeaderIsValid` was removed: a log with an invalid header is never loaded.
- `Utility.GetValueFromDescription()` caches each answer.
- Header tags are matched ignoring case, as the header checks already did.
  A lowercase `category-band:` line used to be ignored.

| Session 3, 282 logs | Before | After |
|---|---|---|
| Header processing | 74 ms | 23 ms |
| Whole load | about 2.0 s | about 1.9 s |

Every header field and QSO of all 282 logs came out the same. The header was
under 4% of the load, so the remaining load time is in reading the QSOs and
building the dictionaries: that is where to look next.

### QSO loading (2026-12-08)

Timed step by step, the load was mostly two steps: `BuildDictionaries`
(930 ms) and `CollectQSOs` (730 ms).

- **Lists 2000 long.** `BuildDictionaries` made a `List<QSO>(2000)` for every
  call worked in every log: 29,876 lists of 16 KB, about 480 MB of empty space
  kept for the whole session. Most hold one or two QSOs. The lists now grow
  as needed, and so do `ContestLog.QSOCollection` and `QSODictionary`. The
  smaller memory also made `CollectQSOs` faster, and should help analysis
  and scoring.
- **Serial numbers.** `ConvertSerialNumber` ran the regex `\d+` twice per
  serial number. It now scans for the first run of digits (the same digits
  the regex matched).
- **`CollectQSOs`** is one loop instead of a LINQ query, cleans each line in
  one pass (`CleanQSOLine`), and upper-cases with `ToUpperInvariant`. The
  fields are still set in the same order, so a bad line fails at the same
  field with the same message.
- **`QSO.QSODateTime`** used to parse `QsoDate` and `QsoTime` every time it
  was read, which sorting by time does many times. It is now parsed the
  first time it is read, and again only if `QsoDate` or `QsoTime` change.

| Session 3, 282 logs, 37,828 QSOs | Before | After |
|---|---|---|
| `CollectQSOs` | 730 ms | 300 ms |
| `BuildDictionaries` | 930 ms | 120 ms |
| Whole load | about 1.9 s | about 0.6 s |
| Short garbage collections during the load | about 115 | about 21 |

Every field of every QSO of all 282 logs came out the same, and so did a set
of test logs with bad lines (tabs, missing columns, bad frequency, mode,
time and serial numbers): the same logs failed with the same messages.

### Analysis (2026-12-08)

Measured with `LogAnalyzer.PreAnalyzeContestLogs()` on CW Open 2026 Session 3
(282 logs, 37,828 QSOs) and the 2026 Hawaii QSO Party (218 logs, 4,931 QSOs,
with its bad call and Hawaii call lists).

- **Finding the other side of a QSO.** `FindCWOpenMatchingQsos` and the
  Hawaii `SelectQSOs` went through every entry of every log's
  `QSODictionary` to find one call, and because the result was not kept as a
  list, did it again at each search level (serial number, name, band,
  time). `LogAnalyzer.FindOtherSideQSOs()` now looks the call up in each log,
  in the same log order, once.
- **A station's own log.** `ContestLogList.Where(b => b.LogOwner == ...)`
  searched all logs for every QSO. `LogAnalyzer.LogsOwnedBy()` uses a
  dictionary built when analysis starts.
- **Band and mode fault checks.** The checks that walk 10 QSOs back and 10
  forward found the QSO's place in its log again at every step.
  `LogAnalyzer.StepsBack()` and `StepsForward()` find it once and step by
  index. They keep the old behaviour exactly, including one that may be a
  bug: once the walk back reaches the first QSO of the log, the remaining
  steps score that same QSO again. Not changed; to be looked at with the
  organizer.
- **Hawaii entity check.** `MarkIncorrectContactEntities` gathered every QSO
  of every log that worked the contacted station, often most of the contest,
  for each QSO, and built a list of pairs that was never used. It now looks
  the call up in each log's `QSODictionary`.

| Analysis | Before | After |
|---|---|---|
| CW Open Session 3 | 26 to 36 s | about 0.5 s |
| Hawaii QSO Party 2026 | about 3.1 s | about 0.24 s |

Every property of every QSO came out the same for both contests, and for CW
Open with a bad call list loaded too.

### Scoring and reports (2026-12-08)

Measured on the same two contests, from scoring through every report.

- **Reject reports were slow because of the totals at the end.** `AddFooter`
  in `PrintManager` went through the whole log 9 times, and for most QSOs it
  looked up the mode's text 6 times. Each lookup read the enum's
  `[Description]` attribute through reflection, about 5 microseconds a call.
  `EnumHelper.GetDescription` now remembers each answer, and
  `Utility.GetDescription` uses it. The footer counts in one pass.
- **Multipliers.** `ScoreCWOpen.MarkMultipliers` and the two `ScoreHQP`
  multiplier counts searched the whole log again for each call or entity.
  They now find the first valid QSO for each call, country, entity or band in
  one pass. They mark the same QSOs as before, including one that may be a
  bug: for a station outside Hawaii, the QSO marked as a multiplier is the
  first valid QSO on that band, which may be a different entity. Only the
  `IsMultiplier` flag is affected; the multiplier count is right. Not
  changed.
- **Reports run in the background.** The reject, review and score reports
  and the PDF were written in `RunWorkerCompleted`, on the window's thread,
  so the window froze while they ran. They are now written at the end of
  `BackgroundWorkerScoreLogs_DoWork`. A report error is still shown in a
  message box.
- **PDF.** Most of the PDF time is iText starting up: a second PDF in the same
  run takes about 1 s. Nothing changed there.

| Step | CW Open before | CW Open after | Hawaii before | Hawaii after |
|---|---|---|---|---|
| Scoring | 233 ms | 18 ms | 66 ms | 25 ms |
| Reject reports | 1.4 to 1.5 s | 0.1 s | 268 ms | 78 ms |
| Score PDF (first in the run) | 2.2 to 4.6 s | same | 2.1 s | same |

The scores, every QSO and every report file (compared by hash) came out the
same for both contests. The PDFs were compared by size only.

## Calls as logged (the Pre-analysis report until 3.0.14)

The **Calls as logged** button in Tools opens the **Calls as logged** tab
(since 3.0.16, 2026-12-16; before that it wrote the workbook straight
away). Before analysis it covers the included logs; after analysis, the logs
analyzed. It uses what each station copied for the other station (contact
call, and the name in the CW Open or the district, state, province or DX in
the HQP), X-QSOs, dupes and rejected QSOs included. Clicking it again
refreshes the list; clearing or reloading the logs closes the tab.

- **The tab:** one row per call, sorted by call: Call, Total (QSOs with that
  call), Locations (CW Open: Names), each value with its count in first-met
  order, e.g. `KON (14), HI (5), VOL (1)`, and Logs, the logs behind each
  value, e.g. `KON: AA0FO, AA6MU, ...; HI: JE1LFX, K6GHA, ...`. An empty
  value shows as `(blank)`. The search box keeps the calls whose call or any
  value contains the text (case ignored); the line under it says "N of M
  calls". Columns sort by click; a cut-off cell shows in full on hover.
- **Only calls with more than one location** (CW Open: name), a check box
  under Export spreadsheet, is the **location variation report** (added in
  3.0.17, 2026-12-16): only the calls the other logs recorded with more
  than one value, for spotting stations that moved, were miscopied or share a
  call. 2026 HQP: 22 of 1,861 calls, e.g. AH6WP (KON 14, HI 5, HIL 3, VOL,
  KOH and WHN once each); CW Open Session 3: 128 of 785. It covers stations
  that sent no log; a station's own log that sends more than one location is
  flagged on Log status instead.
- **Export spreadsheet** saves the calls listed (after the search and the
  check box) to `Calls as logged.xlsx` (HQP) or `Calls as logged
  <session>.xlsx` (CW Open), with " - more than one location" (or name)
  added when the check box is ticked, in the Report folder unless another
  name or folder is chosen. It has two sheets:
  - **Every call and location** (HQP) or **Every call and name** (CW Open):
    every distinct call and copied value, sorted by call.
  - **Counts:** for each call, how many times it was worked, then each value
    copied for it, how many times and the logs that copied it (column E,
    Logs, added in 3.0.17). A call worked once or twice may be busted; a
    value copied once when everyone else copied another may be wrong.

Code: `MainForm` region Calls as logged (the tab, made in code the first time
it is needed); `PrintManager.CollectCallsAsLogged()` and
`WriteCallsAsLogged()` (PrintEngine). `PrintCallsAsLogged()` writes the
workbook to the Report folder in one step; ScoreBench uses it.

**Renamed (2026-12-15, 3.0.15).** It was the Pre-analysis report, with
`Unique_Calls_Entities_.xlsx` / `Unique_Call_Names_<session>.xlsx` and sheets
"Unique Call Entity Pairs" / "Unique Call Name Pairs" and "Call-Entity Counts"
/ "Call-Name Counts". The name was misleading: it can be made before or after
analysis, and it reports what was logged, not what the analysis found. The
HQP column heading Entity is now Location. The content is unchanged. The
Mac version was given a specification with the new names:
`Docs\Calls as logged for the Mac.md`. ScoreBench writes the workbook when
`CALLSASLOGGED=1` is set.

### Fixes (2026-12-08)

- **First entry missing.** Row 1 of each sheet was given the column headings
  instead of the first entry, so the first call in sort order never appeared
  (in Session 3, `1N4BP BOB`, worked once). The headings are now row 1 and
  the entries start on row 2.
- **Speed.** The counts searched all 37,828 QSOs twice for every pair. They
  are now counted in one pass: about 4 s down to about 0.55 s for Session 3.
  Every other row and count is the same as before.

### HQP entity fix (2026-12-11, 3.0.4)

The report always read `ContactName`, which the HQP leaves empty (it keeps
the received district, state or province in `ContactEntity`), so the HQP
workbook had a blank Entity column and only the total for each call. It now
reads the entity for the HQP. The CW Open workbook is unchanged. On the 2026
HQP logs it shows, for example, KH6HAM logged as MAU 49 times and HI twice:
useful when building the next year's Hawaii call list.

## Bad call list and Hawaii call list

Both are text files with one call per line followed by a second value,
separated by commas or spaces (the first line decides which). Blank lines are
ignored. A line without a second value is skipped, and the status line says
how many were skipped. Calls and values are trimmed and made upper case, as
the calls in the QSOs are (2026-12-08; before, a blank line or a one-value
line in the Hawaii file stopped it loading).

- **Bad call list**, both contests, optional: `bad call,correct call`.
  During analysis it is checked only for a QSO whose call
  matches no other log (a call in only one log, or a station that sent no
  log). If the call is listed, the QSO is marked as a busted call with the
  correct call as the guess; if not, the QSO is accepted as a unique call.
  Code: `LogAnalyzer.CheckBadCallList()`.
  - **Calls with a `/` (2026-12-12, 3.0.5).** `ParseCallSign()` stores the
    contact call without its prefix or suffix (`W1QW/KH6` becomes `W1QW`,
    with KH6 as the prefix), and the list was looked up only with that, so
    an entry like `W1QW/KH6,W1AW/KH6` never matched. The QSO now also keeps
    `ContactCallAsLogged`, and the list is checked with it first, then with
    the bare call: an entry can be written either way. The reject report now
    shows `W1QW/KH6 --> W1AW/KH6` after "the call may be busted:"; before,
    a QSO rejected through the list showed no call there. In 2026 this
    rejects AC7RX's W1QW/KH6 and NO5Z's W6AW/KH6, both in the W1AW/KH6 check
    log at the same minute. The list's other `/` entries change nothing:
    W1AW/KH and W1AW/KH7 are matched to the W1AW/KH6 log, and KI65RRN/KL7
    isn't in any 2026 log. (Since 2026-12-14 both are rejected as busted
    anyway: see "The part of a call after its / is checked" and "Unmatched
    QSOs are checked for busted calls too".)
- **Hawaii call list**, Hawaii QSO Party only, required: `call,district`.
  Used while loading, when a Hawaii station gives a Hawaii grid square
  instead of a district: the list gives the district for the multipliers.
  Code: `LogProcessor.GetHawaiinEntityFromGrid()`.

Both look the call up directly (2026-12-08); before, every lookup searched
the whole list. Code for reading the files: `MainForm.ReadCallPairFile()`.

### Loaded from the log folder (2026-12-08)

The lists are kept with the logs, named by year, for example
`2026BadGood.csv` and `2026_HiCalls.csv`. When a folder is opened, the app
looks at its .csv files: a name with "bad" in it is the bad call list, and a
name with "hicall" or "hawaii" is the Hawaii call list (ignoring case, digits
and punctuation). If more than one file matches, the one with the contest
year in its name is used; if that still isn't one file, none is loaded. The
Hawaii call list is only looked for in an HQP folder. Each reload reads the
files again, and a list from another folder is never carried over.

If a list wasn't found, the app asks right away, before the logs load:

- **Hawaii call list missing (HQP):** choose the file, or the logs aren't
  loaded (it is used while they load). Putting the file in the folder and
  clicking Reload loads them later.
- **Bad call list missing:** Yes chooses the file, No goes on without one.
  It isn't asked again when the same folder reloads.

A list chosen by hand is kept for its folder when it reloads. The "Load bad
call list" button was removed, and so was the "Hawaii call list" button in
Tools (2026-12-09): both lists come from the log folder, or the prompt when
one is missing. To use an updated list, replace the file in the log folder
and click Reload. The analysis list shows which files were used.
Code: `MainForm.LoadCallListsFromFolder()`, `FindCallListFile()` and
`AskForMissingCallLists()`.

**Idea, not built (2026-12-09): remember the bad call list per contest and
year.** CW Open has a folder per session, and the bad call list may be in
only one of them. Today a list chosen by hand is kept only for its own
folder and only until the program closes, so opening Session 2 or 3 asks
for it again (and again after each restart). The idea: remember the bad
call list by contest and year, saved between runs. When a folder for the
same contest and year has none of its own, use the remembered file if it
still exists, and say so on the status line ("Bad call list:
2026BadGood.csv from Session 1"); otherwise ask, as now. A list in the
folder itself still wins, so a corrected list for one session is used for
that session. The Hawaii call list could work the same way, though HQP has
only one folder a year.

## X-QSOs (2026-12-09)

An `X-QSO:` line is a QSO the log's owner says shouldn't count for them,
while the other station still gets credit for it. Rule confirmed by the user
on 2026-12-09: an X-QSO earns the log that marked it nothing.

- X-QSOs are loaded and marked `IsXQSO`, and other logs are matched against
  them as before, so the other station keeps its credit.
- `QSO.CountsForScore` is a valid or review QSO that isn't an X-QSO. Scoring
  (points, QSO totals and multipliers for both contests), the score sheet,
  the PDFs, the reject report footer and the Analysis list use it.
- Before, an X-QSO earned its QSO points in the HQP (only its multiplier was
  withheld), and in the CW Open it counted as a QSO and could be a
  multiplier.

Tested: the 2026 HQP logs have no X-QSOs, and every score is unchanged. In
CW Open 2026 Session 3, W4WF has three X-QSOs; the one with K4RO was valid
and had been counted, so W4WF drops from 333 QSOs, 239 multipliers and
79,587 to 332, 238 and 79,016. K4RO still gets credit for the QSO. Every
other log is unchanged. A test copy of WH6EY's HQP log with an added
digital X-QSO scores the same as without it (1,596 points).

## HQP not-in-log QSOs (2026-12-09)

Rule confirmed by the user on 2026-12-09: a QSO that isn't in the other
station's log is rejected, `RejectReason.NotInLog` ("Not in log: the other
station sent a log and this QSO is not in it").

- In `HPQAnalyzer.SelectQSOs`, when no search level finds the other side and
  `LastChanceMatch` finds no QSO with a busted call either, the QSO is not
  in log.
- The two QSOs must still be within 10 minutes (`TimeInterval`); the user
  chose to keep that. A clock an hour off makes both sides not in log.
- Not for a check log: if any log the contacted call owns is a check log,
  a missing QSO still counts. In 2026 the only W1AW/KH6 log was AD6E's
  check log of 298 QSOs; without this exception 200 of 221 rejections were
  W1AW/KH6 QSOs made by its other operators.
- Unchanged: a call in no other log (unique, or busted from the bad call
  list), and a station that sent no log, are handled as before.
- CW Open is unchanged: there a QSO missing from the other log still counts.

Tested on the 2026 logs: 21 QSOs in 7 logs are not in log (WH6EY 8, KH6HAM
5, WD6T 3, AH7RF 2, AA6MU, KH6TU and VE7CV 1 each). KH6TU and VE7CV logged
each other an hour apart; WD6T and WA6OUD 15 minutes apart; the rest are
not in the other log at all. Points drop for those 7 logs; no multiplier is
lost (for 6 QSOs the multiplier moves to a later QSO with the same
multiplier). Nothing else changes.

## HQP grid with no state found (2026-12-09)

Rule confirmed by the user on 2026-12-09: a QSO where a Hawai'i station
logged a grid for a US or Canadian call, and no state or province can be
found for it, is rejected, `RejectReason.NoStateForGrid`.

- "No state found" means QRZ.com has no record of the call (or no state),
  the call sent no log, and no other log gives a state for it
  (`HPQAnalyzer.SetEntityFromGrid`). The rejection is made in
  `LogAnalyzer.PreAnalyzeContestLogs`, right after that grid pre-pass.
- The country never comes from the grid, only from QRZ.com or the call sign
  prefix, so a DX call is never "no state found": it counts as its country.
- Not when the QRZ.com lookup failed (`QSO.ContactQrzLookupFailed`): the
  state is then unknown only because of the outage, so the QSO keeps its
  points and earns no multiplier, as before. Log status already says the
  lookup failed.

Tested with the WH6EY test copy and the made-up call K7QXZJ (grid DN31,
no log): logged on to QRZ.com it is rejected and WH6EY loses its 3 points;
with QRZ.com unreachable it keeps them. No Hawai'i station logged a
mainland grid in 2026, so the 2026 results are unchanged.

## HQP Ohio and Kansas county codes (2026-12-12)

Decided by the user on 2026-12-12: an Ohio or Kansas county code sent
instead of the state is converted to OH or KS, for both the location a
station sent and the location it logged for the other station. Stations
may send their county when they are also in a state QSO party (the Ohio
QSO Party is usually on the same late-August weekend; not checked).

- The codes come from the embedded `EmbedCounties_Ohio.txt` (87 counties,
  four-letter codes such as `ADAM`) and `EmbedCounties_Kansas.txt` (104,
  three-letter codes such as `ALL`), loaded by `MainForm` into
  `LogProcessor.Ohio` and `LogProcessor.Kansas`.
- `LogProcessor.CountyToState()` converts the code as the QSO line is read,
  so every later step (the entity check against the other station's log,
  the majority vote, multipliers) sees OH or KS. The QSO line in the
  reports still shows the county. HQP only: CW Open names aren't touched.
- The codes can't be mistaken for anything else in an HQP exchange: no
  Kansas code is a Mult Map district or a state, and the Ohio codes have no
  digits, so they aren't grids.
- Before, the conversion in `SetHQPEntityInfo` was never reached for a
  logged county: a Kansas code was rejected as an invalid district and an
  Ohio code as a bad grid. A county a station sent as its own location only
  kept the log from being flagged.

No 2026 QSO uses a county code, so the 2026 results are unchanged. Tested
on a copy of the 2026 logs with county codes in both directions (ADAM, ALL,
WYA, DOU, FRAN, including the first and last line of each file): each was
read as the state and matched the other station's log; ZZZZ was still
rejected.

## Known gap: HQP log with the wrong dates (2026-12-09)

Noted only, not changed (the user's choice, 2026-12-09): no 2026 log had
wrong dates. The only 2026 QSO outside the period is AH7RF's at 0400 UTC
Monday, a minute late, and only that QSO is rejected.

- `MarkHQPOutsideContestPeriod` rejects each QSO outside the period on its
  own. A log a week off loses every QSO; a log a day off keeps the QSOs that
  land inside the period.
- Since not-in-log QSOs are rejected, the stations that worked an off-date
  log lose those QSOs as not in log, because its dates don't match theirs.
- Tested with copies of K6GHA's log (77 QSOs, worked by 16 logs). One day
  late: K6GHA keeps 14 QSOs (43 outside the period), and the others lose 35
  QSOs as not in log. One week late: K6GHA keeps none, the others lose 38.
- Intended fix, chosen by the user: reject the whole log when more than half
  its QSOs are outside the period (AH7RF's 1 of 420 wouldn't be), and let
  other stations' QSOs with it still count, as with a check log (that half
  wasn't confirmed by the user).

## HQP unique calls (2026-12-10)

Confirmed by the user on 2026-12-10, no code change: a call in no other log
is accepted as a unique call unless it is on the bad call list, which
rejects it as busted (`LogAnalyzer.CheckBadCallList`, called from
`HPQAnalyzer.FindHQPMatchingQsos`).

## Logs on OneDrive (2026-12-10)

A user reported that the old version (on `main`) couldn't find log files
kept on OneDrive. Not reproduced: we weren't signed in to OneDrive, and on
this computer Documents isn't moved to OneDrive. Reasons, from the code on
`main`, most likely first (the user agrees the first is the likely one):

1. **The logs were in the other Documents folder.** OneDrive can move
   Documents and Desktop to `C:\Users\<name>\OneDrive\Documents`, leaving
   an empty `C:\Users\<name>\Documents` behind. The old folder dialog opens
   at This PC with `C:\` selected (`RootFolder = MyComputer`,
   `SelectedPath = "C:\\"` in `MainForm.Designer.cs` on `main`), which
   leads to C: > Users > name > Documents: the empty folder.
2. **The dialog returned no folder.** The old-style folder dialog that .NET
   Framework uses gives no path for some virtual items (a library, Quick
   access). The old code then did nothing
   (`if (!string.IsNullOrEmpty(SelectedPath))`), which looks like no logs.
3. **The files were online-only.** With Files On-Demand a log may be only a
   placeholder. Windows lists it, but reading it fails when OneDrive isn't
   running or signed in, or the computer is offline. That shows as logs
   that can't be read rather than "not found".

The new version, from the code (not tested with OneDrive):

- An empty folder gives "There are no .log files in <folder>", naming the
  folder, so a wrong Documents folder shows at once.
- A folder can also be dragged from File Explorer onto the window, which
  gives the real path.
- `ContestDetector` catches read errors (`IOException`,
  `UnauthorizedAccessException`), so an online-only log that can't be read
  shouldn't stop the others loading. What that log then shows hasn't been
  checked.

**For users:** check where the logs really are: click the address bar of
the folder holding them and look for `OneDrive` in the path. If they are
online-only, right-click the folder and choose "Always keep on this device"
before loading them.

## The Word documents in Docs (2026-12-11)

`HQP log checking.docx`, `CW Open log checking.docx`, `What's new in
3.0.docx` and `Program flow.docx` are written by programs in
`Docs\Generators`, one per document (`MakeHQPLogChecking.cs`,
`MakeCWOpenLogChecking.cs`, `MakeWhatsNew.cs`, `MakeProgramFlow.cs`).
Don't edit the .docx files in Word: the next run would overwrite the change.

`Program flow.docx` (added 2026-12-14) is for a programmer: the technical
flow from opening a folder to the score sheets, with the classes and
methods, what is done to each log as it loads and what waits for the
analysis, the header and QSO parsing, every search level used to match
QSOs, the exact and fuzzy comparisons, scoring and the output files. Its
last section lists oddities in the 3.0.9 code found while writing it, and
what was done about each (see "Oddities from Program flow fixed").

`User manual.docx` (added in 3.0.18, 2026-12-17) is for the contest
manager: installing, what's needed (logs, the Hawaii and bad call lists,
the QRZ.com logon), a quick start, the window, loading and correcting logs,
a summary of the checks and the scoring, the output folders, Compare logs,
Log search and Calls as logged (with the location variation check box),
problems and answers, and a glossary, with seven screenshots of the main
window and one of the Call lookup window (2026 HQP logs, retaken with 3.0.19
on 2026-12-19) from `Docs\Images`, which MakeDocs.ps1 passes to the
generator. They were taken with a test build writing to the scratchpad, the
logs and output mapped to a temporary drive L: so the folders read
L:\HQP 2026 logs and L:\Contest results; retake them when the window
changes. Its generator is `MakeUserManual.cs`;
the version it names is the `Version` constant at the top, to update with
each release that changes what it describes. `HQP 2026 compared with the
official run.docx` comes from `MakeComparison.cs` and its markdown file.
MakeDocs.ps1 writes all six documents.

To change a document, edit the `Content()` method of its generator, build the
solution in Visual Studio, then run `Docs\Generators\MakeDocs.ps1` (see "The app
icon" for how to run a script here). It builds
the generators against the Open XML libraries in `ContestLogAnalyzer\bin\Debug`,
writes all the documents into Docs and checks each with the Open XML
validator ("valid" means Word will open it). `-OutFolder` writes them somewhere
else to compare first.

When the analyzer's checks or scoring change, update the log checking
document for that contest and, for something a user would notice, What's new.
When the flow, matching or scoring code changes, update `Program flow.docx`.

## The app icon (2026-12-11, version 3.0.1)

The icon is a log page whose lines are Morse code, with an orange check, on a
navy rounded square. It was chosen over a radio wave in a magnifier, an
antenna tower and a plain page under a magnifier, because Morse says ham
radio at a glance and suits the CW Open.

- `ContestLogAnalyzer\AppIcon.ico` is the icon, with eight sizes from 16 to
  256 pixels. The 256 image is a PNG; the others are bitmaps, because .NET
  Framework's `Icon` class doesn't read PNG images (it ignores the 256 one).
- `ContestLogAnalyzer\Icon\MakeIcon.cs` draws it and `MakeIcon.ps1` rebuilds
  the .ico. `AppIcon.svg` holds the same design and `AppIcon-256.png` is a
  preview. Change the drawing in `MakeIcon.cs` and the SVG together. At 24
  pixels and below the check is drawn bolder with a thinner navy edge, or the
  orange disappears in the title bar.
- Where it is set: `<ApplicationIcon>` in the project (the exe, so Explorer
  and the Start menu shortcut), `Program.AppIcon` on every window, and
  `ARPPRODUCTICON` in `Product.wxs` (Apps & features). A new window needs
  `Icon = Program.AppIcon;`, or it shows the Windows Forms default.

PowerShell scripts are blocked on this machine by default, so run the two
scripts as `powershell -ExecutionPolicy Bypass -File .\MakeIcon.ps1` (and the
same for `MakeDocs.ps1`); that allows them for the one run only.

## Which build made the results (2026-12-13)

On 2026-12-13 the Mac version compared against `Documents\HQP_2026`, written
that morning, and found the 13 "LHN --> MAU" rejects that 3.0.6 fixed. The
run had been made with the installed 3.0.3 or the 3.0.5 Debug build in
Visual Studio, and nothing in the output said which. So now:

- **`Run info.txt`** in the contest's output folder (`MainForm.WriteRunInfo`,
  after the score reports): the version, the time scored (local and UTC),
  the contest, year and CW Open session, the log folder, the number of log
  files and logs analyzed (check logs counted), and the logs used from the
  Corrected folder, left out on Log status or not usable, by file name. For
  the HQP also the Hawaii call list and bad call list files, and how many
  QSOs had a failed QRZ.com lookup.
- **PDF footer** (`PDFGenerator.FooterText`): "W6OP Contest Log Analyzer
  3.0.7.0, scored 2026-12-13 11:39" on the left, "Page 1 of 7" on the right,
  on every page of both score sheets.
- **Window title**: the version, with " Debug" for a Debug build
  (`MainForm.VersionText`).

Tested through the scoring harness, which calls `WriteRunInfo` by reflection
on the 2026 HQP and CW Open Session 3 logs, and with `pdftotext` on the PDFs.
An earlier "·" separator in the footer came out as an unreadable character,
so it is a comma. Scores and reports are unchanged.

## Oddities from Program flow fixed (2026-12-14)

Section 14 of `Program flow.docx` listed oddities in the 3.0.9 code. All but
one were fixed (for 3.0.10, not yet released):

- `MarkIncorrectOperatorCallSigns` now rejects a valid QSO whose sent call
  isn't the log's call, `InvalidCall` ("sent --> log call"). Before, it set the
  flag to false and did nothing. The station worked then loses that QSO as
  not in log (HQP), since it can't be found under the call sent.
- The band fault message in `SearchWithoutBand` shows the band, not
  "W6OP.ContestLogAnalyzer.QSO --> 20".
- `InspectNextQSOsForMode` checks the neighbours' wrong mode, not wrong band.
- CW Open `SearchWithoutSerialNumber` with several candidates: mine is rejected
  only if no candidate sent the serial I received (before, it always ended
  valid). `SearchWithoutNames` with several candidates now rejects mine and
  links the candidates (before, it did nothing).
- `LastChanceMatch` leaves out QSOs with my call, not with the contact's call.
- `CabrilloFile`: only a line starting with QSO: (or X-QSO:/XQSO:) is a QSO
  line, so a SOAPBOX: mentioning QSO: no longer fails the log.
- Modes are parsed ignoring case (cw no longer fails the log).
- Removed: the dead 84 cap, `SubmittedLogDictionary`, `QSOContactDictionary`,
  `CountryPrefixes` and `EmbedCountryPrefixes.txt`.
- `LoadEntry` passes the Working copy to `BuildContestLog`.
- The mainland `IsMultiplier` flag marks the first QSO with each district on
  each band (nothing reads it).

Left alone: candidates aren't filtered by status. A CW Open dupe is rejected
only after matching and must still confirm the other station's QSO.

ScoreBench on the 2026 HQP and CW Open Session 3 copies: no score changed.
Five CW Open reject reports changed: four band messages, and DK9PY's 2118 QSO
with KU8E now rejected for a received serial of 34 (KU8E sent 134) instead of
its 2119 dupe being listed. 657 HQP QSOs moved their multiplier flag. A
test copy of AA0FO's log with cw, a SOAPBOX: mentioning QSO: and AA0FX sent
on one line failed to load before; now it loads, that line is rejected
`InvalidCall`, and WH6R's QSO with AA0FO is rejected as not in log.

5NN: `ConvertSerialNumber` read only the first run of digits, so 5NN, the CW
short form of 599, was 5. N is now read as the cut number 9 when the field is
digits and N's starting with a digit (5NN and 5N9 give 599; O39 is still 39).
No 2026 HQP or CW Open Session 3 log has such a field, so nothing changed
there; a test copy of AA0FO's log with 5NN and 5nn read both as 599.

Also seen while testing, and fixed: every valid QSO had `ReasonRejected`
Band. `Band` is the first value of `RejectReason`, so it was the default for
a new QSO; `ReasonRejected` now starts at None. Only rejected and review QSOs
had their reason read, so no score or report changed.

## HQP mode mismatch decided by the band plan (2026-12-14, after 3.0.10)

The contest manager found this pair, which both kept credit:

    QSO: 21270 CW 2026-08-22 2358 N6GEO 599 CA WD6T/KH6 599 MAU
    QSO: 21300 PH 2026-08-22 2358 WD6T/KH6 599 MAU N6GEO 599 CA

`SearchWithoutModeHQP` found it, but `DetermineModeFault` gives 99 to a log
that is all one mode with rig control: N6GEO is all CW, WD6T/KH6 all phone,
and neither 21270 nor 21300 is a band edge. 99 = 99 is a tie, so both kept
the QSO.

Now `RejectModeByBandPlan` runs first. `ModeFitsFrequency` says a mode
doesn't fit its own logged frequency when it is CW or digital above the start
of the US phone segment (3600, 7125, 14150, 21200, 28300 kHz) or phone below
the lowest phone use in any region (3600, 7040, 14100, 21150, 28300). If
exactly one side doesn't fit, that side is rejected, `Mode`; otherwise the
fault scoring decides as before. 160 m and band-edge frequencies (no rig
control) are never judged this way.

On the 2026 HQP logs these are the only two matched pairs with different
modes. Both are N6GEO's: WD6T/KH6 at 21270 and NH6Y at 21322 (NH6Y logged
phone on the same frequency). N6GEO goes from 360 to 300; nothing else
changes, in the HQP or CW Open Session 3.

## The part of a call after its / is checked (2026-12-14, after 3.0.10)

The contest manager found this QSO counted:

    QSO: 21075 DG 2026-08-23 1924 AA1AO 599 OR W1AW/KH 599 MAU

There is no W1AW/KH. `ParseCallSign` reads it as W1AW with the suffix KH,
and the search compares calls without their prefix or suffix, so it found
W1AW/KH6's QSO (`QSO: 21074 DG 2026-08-23 1925 W1AW/KH6 ... AA1AO`) and
both counted.

Now `LogAnalyzer.MarkWrongCallDesignator` runs after each QSO is matched
(HQP and CW Open): if the call was matched exactly, the prefix or suffix I
logged must equal the one the other station sent, compared without regard to
case (KH6/W1AW and W1AW/KH6 both give KH6; /P, /M, /QRP and the like are
already dropped by `ParseCallSign`). Otherwise my QSO is rejected,
`BustedCallSign` ("W1AW/KH --> W1AW/KH6"), and the other station keeps its
QSO. Last chance matches, which pair different calls, are left to
`DetermineBustedCallFault`.

Only matched QSOs are checked: a W1AW/KH with no log behind it is still
judged as before (unique, not in log and so on).

On the 2026 logs only this QSO changes: AA1AO 156 to 138. CW Open Session 3
is unchanged.

## Unmatched QSOs are checked for busted calls too (2026-12-14, after 3.0.10)

The contest manager found this QSO counted, when every other QSO with W1AW
used /KH6:

    QSO: 7031 CW 2026-08-23 0556 K6FA 599 CA W1AW/KH7 599 LHN

W1AW/KH6's log is a check log holding only the Maui operating, so this QSO
matched nothing, and a QSO missing from a check log counts. The check above
needs a matched QSO, and the bad call list (which has W1AW/KH7) was only
consulted for calls found in a single log.

Now, in `HPQAnalyzer.SelectQSOs`, a QSO that matched nothing is checked first
against the bad call list (`CheckBadCallList`), then by
`LogAnalyzer.MarkCallDesignatorNotUsed`: the portable part logged must be one
the station used, on its CALLSIGN: line or in its own QSOs. Either rejects the
QSO, `BustedCallSign` ("W1AW/KH7 --> W1AW/KH6"), before the not-in-log and
check log rules.

On the 2026 logs only this QSO changes: K6FA 572 to 539. CW Open Session 3 is
unchanged.

**Checked before the location (2026-12-14).** The contest manager asked about

    QSO: 21297 PH 2026-08-22 2344 AH6K 599 KAU W1AW/7 599 MAU

It was rejected, but as a wrong district (MAU --> LHN, by the vote of the
other logs), because `CheckHQPQso` ran the entity check first and a rejected
QSO is never matched. `ParseCallSign` drops a suffix of digits only (meant
for W6OP/65), so W1AW/7 is read as W1AW with no portable part, which W1AW
never signed. `MarkCallDesignatorNotUsed` now runs first in `CheckHQPQso`,
for every HQP QSO with a station that sent a log; a busted call stops there.
The call in `SelectQSOs` is gone (it could no longer fire); the bad call
list check stays there.

The 2026 W1AW/7 QSOs are all in Hawai'i logs at 21297-21300 phone (one on
10 m digital): AH6K, WH6FBP and WH6EY logged MAU, NH6Y and WD6T/KH6 logged
OR. The OR ones may be a real W1AW/7 in Oregon, a different station; the
user decided (2026-12-14) to treat them all as W1AW/KH6 copied wrong. All
five were rejected before and now say "W1AW/7 --> W1AW/KH6". W5RAW's plain
`W1AW ... LHN` is now busted too (W5RAW 2 to 0), as a matched W1AW alone
already was. No other score changes; CW Open is unchanged.

**W1AW/7 in OR counts (2026-12-14, later).** The user found that W1AW was
operating from several states that day, which is allowed, so
`QSO: 21297 PH 2026-08-22 1945 NH6Y 599 MAU W1AW/7 599 OR` is fine. In
`MarkCallDesignatorNotUsed`, a call logged with a single call-area digit
after its / (`IsCallAreaCall`, read from `ContactCallAsLogged` since
`ParseCallSign` drops the digit) whose location isn't a Hawai'i district
(`HQPMults`) is now another station with no log: `NoMatchingLog`, valid, and
no other check. With a Hawai'i district (the three MAU ones) it is still
busted as W1AW/KH6. (`QSO.IsHQPEntity` can't be used for this: it says the
log is a Hawai'i log, not that the location is a district.) On the 2026 logs:
NH6Y 5320 to 5376 and WD6T/KH6 45260 to 45384; nothing else changes, and
CW Open is unchanged.

## How a busted call is found: the last chance match (2026-12-14)

The contest manager asked how the app decided this pair, which is right
(KH6KB busted the call):

    QSO: 7007 CW 2026-08-24 0359 VA7TTO 599 BC KH6KB 599 HIL
    QSO: 7008 CW 2026-08-24 0359 KH6KB 599 HIL VA7TTX 599 BC

It is found from VA7TTO's side, the station whose call was copied wrong:

1. **The normal search finds nothing.** For VA7TTO's QSO the app looks in
   KH6KB's log for a QSO with VA7TTO; there is none.
2. **The last chance match** (`LogAnalyzer.LastChanceMatch`, HQP level 6)
   looks in KH6KB's log for a QSO with any other call that matches on
   everything else: same band and mode, both locations the right way round
   (KH6KB sent HIL and logged BC; VA7TTO sent BC and logged HIL), within 10
   minutes (`TimeInterval`). KH6KB has 16 QSOs on 40 m CW from 0341 to 0359;
   the only one with a BC station is VA7TTX at 0359. The location check is
   what narrows it to one. (None at level 6: level 7 needs only one location
   to match. More than one: level 8 drops the locations.)
3. **Who busted it** (`DetermineBustedCallFault`). The edit distance
   (`LevenshteinDistance.Compute`) between my call, VA7TTO, and the call the
   candidate logged, VA7TTX, is 1, so KH6KB copied it with one error: KH6KB's
   QSO is rejected, `BustedCallSign` ("VA7TTX --> VA7TTO"), and VA7TTO's is
   matched to it and keeps its points.

KH6KB's QSO had already been passed as a unique call, since VA7TTX is in no
other log; the bust found from VA7TTO's log overrides that.

If no candidate is at distance 1 (two errors, or a transposition, which is
two edits), the rule goes the other way: VA7TTO's own QSO is rejected as the
busted one, because the other station was working someone else then.
Program flow 8.4 has the same example.

## The entity vote looks at nearby QSOs first (2026-12-14, after 3.0.12)

Question from the Mac developer: W3KZX logged W1AW/KH6 as MAU at 2342 on 15m
phone and Windows rejected it as "MAU --> LHN", although the QSO isn't in
W1AW/KH6's log (AD6E's MAU check log has no phone). Was that a vote, and is
the vote meant to apply when two operations share a call?

It was the vote, but a contest-wide one: when the contacted station's log
doesn't hold the QSO, `MarkIncorrectContactEntities` counted every QSO with
that call in every log over the whole weekend. W1AW/KH6 was logged LHN 232
times and MAU 155 times, so every MAU QSO not in AD6E's log was rejected:
53 QSOs. For 47 of them other stations logged MAU on the same band and mode
within 10 minutes and nobody logged LHN, so they were almost certainly with
a MAU operator whose log wasn't sent.

**Changed (manager's choice, "nearby vote"):** before the contest-wide vote,
the QSOs with that call on the same band and mode within 10 minutes (other
logs, leaving out QSOs already rejected for their entity) decide when they
are clear:

- rejected if at least two of them logged one other entity and they
  outnumber those that logged this one (this QSO counts for itself);
- accepted if any of them logged the same entity;
- otherwise (nothing nearby, or a single QSO disagreeing) the contest-wide
  vote and the prefix lookup decide, as before. A single disagreeing QSO
  isn't enough: AH6WP (no log, KON) logged HIL by K6GHA with one KON nearby
  stays rejected by the contest-wide vote.

Results on the 2026 copies against 3.0.12: 46 W1AW/KH6 MAU QSOs count again
and 42 scores go up (for example K6GHA 5208 to 5320, W0ZB 855 to 944, K9PW
90 to 132, N0JK 3 to 21). Two more MAU QSOs (NV4T 2018 and WA2JQK 2330, 15m
CW) are now rejected by the check log rule instead: AD6E's log was on 15m CW
then and doesn't have them. Still rejected as MAU --> LHN: W3KZX (10 LHN
nearby) and K6ICS (15 LHN nearby), and three with nothing nearby (WA2JQK
1913 and 2030, JH7UJU). W6JPL and WA6OUD's HIL at 0140 is still rejected,
now as HIL --> MAU from the stations nearby. CW Open is unchanged.

**Answer for the Mac developer.** In 3.0.12 W3KZX's QSO was rejected by the
whole-weekend vote (LHN 232, MAU 155), not by the nearby contacts, and that
vote didn't allow for two operations sharing a call. Under the nearby vote
it stays rejected, on stronger evidence: every W1AW/KH6 15m phone QSO on
21307 from 2334 to 2353 was logged LHN (N5GG, N6RO, K9JK and NO2C before
W3KZX; K2YG, W0PI, VE3RGO and K2AL after), and W3KZX logged MAU on 21307 at
2342. N1LQ, N6TQ and KN6OKY, which the Mac developer listed, logged 21000,
probably the band edge rather than a frequency. Crediting every such QSO,
as the Mac does, would pass W3KZX too. The vote uses the band, not the
frequency, because many logs give only the band edge; preferring QSOs on
the same frequency when both are real frequencies would be a refinement,
not needed for 2026. A question for the manager is under "Question for the
HQP manager: W1AW/KH6 logs and the nearby vote".

## A log with no QSOs in a mode doesn't cover that mode (2026-12-15, 3.0.14)

Found going through the official comparison (D59 to D62, D70 to D74, D77):
ten FT8 QSOs by KH6HAM and WH6EY with K5CM, WD0BRP, N5KW, VE3RQ, F4BHK and
K0TC were rejected as not in log, but none of those six logs has a single
digital QSO, and the two Hawai'i stations often logged the same station
minutes apart. The official run accepted all ten.

In `HPQAnalyzer.SelectQSOs`, when nothing matches (after `LastChanceMatch`
and the bad call list) and none of the other station's logs has a QSO in
this QSO's mode, the QSO is judged as if the station sent no log
(`NoMatchingLog`) and counts, instead of not in log. The user chose this and
put it to the manager as question 5.

2026 HQP against the previous build: exactly those ten QSOs count (KH6HAM
33801 to 34485, WH6EY 150912 to 152640). CW Open is unchanged.

## A contact logged again within three minutes is a correction (2026-12-15, 3.0.14)

Found going through the official comparison (D51). KH6TU logged
`QSO: 21033 CW 2026-08-23 1948 KH6TU 599 MAU K9DX 599 IL` and a minute later
`QSO: 21033 CW 2026-08-23 1949 KH6TU 599 MAU K9DX/3 599 DE`: K9DX was signing
/3 from Delaware, and KH6TU corrected an entry probably filled in from a call
history. K9DX/3 is read as K9DX, so the two were dupes and the app kept the
first (IL, wrong); the official run rejected both (IL --> DE, then the dupe).

`HPQAnalyzer.MarkCorrectedQSOs`, run first by `MarkDuplicates`: the same
contact call on the same band and mode again within `CorrectionMinutes` (3),
with a different entity or a different call as logged (and not a different
Hawai'i district, which is a new QSO), makes the later QSO the one scored and
the earlier one its dupe. Chosen by the user over leaving it as it was.

2026 HQP against the previous build: only KH6TU's pair swaps (no score
change). It is the only such pair in the 2026 logs. CW Open is unchanged.

## W1AW's calls are all good (2026-12-15, 3.0.14)

Ruling from the contest manager, given while going through the comparison
with the official run (group C of `Docs\HQP 2026 compared with the official
run.md`): W1AW is ok, W1AW/7 is ok, W1AW/KH7 is ok, W1AW/KH6 is ok. W1AW was
running several stations that weekend, some in Hawai'i and some on the
mainland, which makes it an anomaly. KH7 now covers all of Hawai'i, not
just Kure (this answers the KH7 question below).

Changed in `LogAnalyzer`:

- `CallDesignator` reads KH7 as KH6, for every call.
- `MultiStationCalls` holds W1AW. A QSO with it logged as W1AW, W1AW/<digit>,
  W1AW/KH6 or W1AW/KH7 (`IsMultiStationVariant`) is never busted for its
  portable part: not by `MarkCallDesignatorNotUsed`, not by
  `MarkWrongCallDesignator`, and not by the bad call list, although the 2026
  list has W1AW/KH7 --> W1AW/KH6. W1AW/7 with a mainland location is still
  another station that sent no log. Other spellings (W1AW/KH, and W1QW/KH6
  and W6AW/KH6, which are on the bad call list) are still busted.
- The location is checked as usual, but for W1AW the QSOs logged with a
  call-area digit (W1AW/7) are a separate station: they vote only with each
  other, and AD6E's W1AW/KH6 check log isn't searched for them
  (`MultiStationGroup`, used by `MarkIncorrectContactEntities` and
  `FindOtherSideForEntity`). W1AW/7 was on 21297, apart from the W1AW/KH6
  runs. Plain W1AW votes with W1AW/KH6: W5RAW's plain W1AW at 2225 is in the
  LHN run on 21307.

2026 HQP against the previous build (CW Open unchanged): K6FA's W1AW/KH7
LHN counts (539 to 572), W5RAW's W1AW LHN (2 to 8), AH6K's and WH6FBP's
W1AW/7 MAU on 21297 (2304 to 2470, 460 to 528), WH6EY's W1AW/7 MAU on 10m
FT8 (150624 to 150912). Nothing else changes.

## The fallback entity vote counts the same mode (2026-12-15, 3.0.14)

Found going through the comparison with the official run (D22 in
`Docs\HQP 2026 compared with the official run.md`). JH7UJU logged
`QSO: 21075 DG 2026-08-23 0714 JH7UJU 599 DX W1AW/KH6 599 MAU`. It isn't in
AD6E's MAU check log (AD6E ran digital 0346-0420 and 1855-1959 that day) and
nobody else worked W1AW/KH6 on 15m near then, so the nearby vote had nothing
and the whole-weekend vote decided: every mode, LHN 232 to MAU 155, so
"MAU --> LHN". But all 18 digital QSOs with W1AW/KH6 in all logs were with
MAU: 16 logged MAU, and the two logged LHN (JE1LFX, KE8FT) are in AD6E's log
as MAU. The LHN operation didn't work digital.

**Changed:** in `MarkIncorrectContactEntities`, when the nearby vote doesn't
decide, only the QSOs with that call in the same mode vote; if no other QSO
with that call is in this mode, every mode votes, as before. The prefix
lookup still follows when no entity was logged more than once.

2026 HQP against 3.0.13 (CW Open unchanged):

- JH7UJU's QSO counts (350 to 418).
- IX1CKN's `QSO: 14000 RY 2026-08-23 0743 IX1CKN 599 DX W1AW/KH6 599 LHN` is
  now rejected, LHN --> MAU (5 to 2). WH6EY worked W1AW/KH6 in MAU on 14080
  FT8 a minute earlier; IX1CKN had worked the LHN station on phone at 0602.
  The official run accepted it.
- N6GEO's CW QSO with WD6T/KH6 at 2358, already rejected for its mode, now
  also carries "MAU --> CA": the vote pools every QSO with the base call
  WD6T, and the CW ones are with the California log. It isn't shown in
  the report, which gives the mode reason; no score change.

## A call's country: CallParser, then QRZ.com (2026-12-14, after 3.0.11)

The contest manager's rule for a call's DXCC entity: look in the CallParser
first; if it returns more than one, ask QRZ.com; if QRZ.com has no entry,
take the first one the CallParser returned.

Before, every country lookup took the CallParser's first hit and never asked
QRZ.com (QRZ.com was used only to turn a grid into a US state or Canadian
province). It matters for the HQP, where a Hawai'i station's DX contacts
score one multiplier per country (`ScoreHQP`, by `ContactCountry`).

Now all eight lookups in `LogProcessor` and `HPQAnalyzer` go through
`CountryLookUp.Hits` (AnalysisEngine): the CallParser's hits, with the one
the rule chooses moved to the front, so the code that reads the first hit is
unchanged. QRZ.com is asked only when the hits are for more than one DXCC
entity: hits for one entity (a country and one of its provinces) agree on
the entity. The hit whose `DXCC` equals QRZ.com's `Dxcc` is used; when
QRZ.com has no entry, isn't logged on, fails, or gives an entity none of the
hits has (a portable call it knows only by the home call), the first hit is
used. The lookups still use the call they used before (some the call
without its portable part).

On the 2026 HQP logs (1,876 calls) only two calls have hits for two
entities: 3D2USU (Rotuma or Conway Reef) and FK4AP (New Caledonia or
Chesterfield). Both stay with the first hit, so no QSO or score changes. CW
Open doesn't use countries and is unchanged.

## A station that sent a log is never unique (2026-12-14, after 3.0.11)

The contest manager asked why this counted for KH6ML:

    QSO: 14270 PH 2026-08-23 0618 KH6ML 599 WHN JF1TEU 599 DX
    QSO: 14000 PH 2026-08-23 0633 JF1TEU 599 DX KH6ML 599 WHM

JF1TEU's QSO was already rejected when it loaded (WHM is not a district).
KH6ML's was accepted as a **unique call**: `LogProcessor.CallDictionary`
maps a call to the logs that have a QSO *with* it, and JF1TEU appears only
in KH6ML's log, so `FindHQPMatchingQsos` took it as unique and stopped,
without looking at JF1TEU's own log. The same happened when no log had a QSO
with the log's owner. CW Open had the same two checks.

Now both checks (HQP and CW Open) apply only when the station worked sent no
log (`LogsOwnedBy(ContactCall)` is empty); otherwise its log is searched as
usual. Here the two QSOs are 15 minutes apart, past the 10-minute window,
so nothing matches, and KH6ML's QSO is rejected `NotInLog`.

On the 2026 logs: KH6ML 17192 to 17080 (phone QSOs 50 to 49), the only score
change. About 40 other QSOs with stations that sent logs lose `IsUniqueCall`
because they are now matched, and all stay valid; nothing reads the flag
except the review check for unique calls with an unknown grid. CW Open
Session 3 is unchanged.

## Open logs on Compare logs (2026-12-14, after 3.0.11)

Asked for by the user. **Open logs** (`MainForm.ButtonOpenLogs_Click`), next
to Compare, opens the logs of the call signs in the two boxes read only, each
in its own window; with one box filled, only that log opens. Two windows split
the screen the main window is on, side by side; one is centered on it.

- **Which log:** `LogEntriesFor` takes the loaded log whose `CALLSIGN:` line
  is the call as typed (`LogHeader.CallSignAsSent`, so WD6T/KH6), otherwise
  every log the call owns (`LogOwner`: WD6T opens both of WD6T's logs). A
  call with no loaded log gets a message; the other still opens.
- **Which file:** `LogFileToShow` shows what was loaded: the corrected copy
  when there is one, otherwise the original. (Until the Working folder was
  removed in 3.0.18 it showed the copy in Working.)
- **The window** is `LogEditorForm.ReadOnlyView`: the log editor with the
  text read only (kept white), no Save and check, Close instead of Cancel,
  Esc closes, and Ctrl+S does nothing. Find works as in the editor, and it
  starts filled with the other call, so the first QSO between the two is
  selected. The windows are not dialogs, so both stay open beside the app.
- Needs the logs loaded, not analyzed (unlike Compare).

## Releases (2026-12-11)

**3.0.0** was tagged `v3.0.0` on 2026-12-11, when `main` was fast-forwarded to
`version-3.0.0`. It was never published. Work now goes on `main`;
`version-3.0.0` is left where it was. Four releases followed the same day, two more the next day, three the day after, and one on 2026-12-14:

- **3.0.1** adds the app icon.
- **3.0.2** completes the installer's license. The 3.0.1 installer still showed
  the old one, an unfinished template naming Cordell software.
- **3.0.3** writes the PDF score sheets with PDFsharp-MigraDoc 6.2.4 instead
  of iText, so the app has no AGPL code (see "PDF score sheets" below).
  Scores, reports and CSV files on the 2026 HQP and CW Open Session 3 logs
  are unchanged; the installer is 3.3 MB instead of 3.9 MB.
- **3.0.4** fixes the HQP pre-analysis report, whose Entity column was empty
  (see "Calls as logged" below), and removes the unused
  `RefineHQPEntities` method. Scores are unchanged.

- **3.0.5** (2026-12-12) makes bad call list entries for calls with a `/`
  match (see "Bad call list and Hawaii call list" below). On the 2026 HQP
  logs it rejects two busted calls that were accepted as unique: AC7RX
  240 to 216 and NO5Z 161 to 120. The CW Open Session 3 results are
  unchanged. The published 2026 results stand.
- **3.0.6** (2026-12-12) checks the HQP logged entity only against a QSO
  in the same mode (see "How the contact entity check works" below). On the
  2026 HQP logs eight QSOs with the W1AW/KH6 station in LHN count again:
  AA6MU, KJ6MBW, KZ3P, N1LQ, N5GG, N6IC, N6RO and VE2GT score higher. The CW
  Open is unchanged.
- **3.0.7** (2026-12-13) reads Ohio and Kansas county codes as OH and KS
  (see "HQP Ohio and Kansas county codes" below) and scores an HQP set of
  dupes with its first QSO that passes (see "Dupes: the first QSO that
  passes counts" below). No 2026 score changes, in the HQP or the CW Open.
- **3.0.8** (2026-12-13) records which build made the results: a
  `Run info.txt` in the output folder, the version and time at the foot of
  every page of the PDF score sheets, and "Debug" in the window title of a
  Debug build (see "Which build made the results" below). Scores are
  unchanged.
- **3.0.9** (2026-12-13) allows only one copy of the analyzer at a time: a
  second launch brings the open window to the front and exits
  (`Program.Main`, a named mutex). Scores are unchanged.
- **3.0.10** (2026-12-14) fixes the oddities found while writing
  `Program flow.docx` (see "Oddities from Program flow fixed" above): a QSO
  line sending another call is rejected, CW Open serial number and name
  checks work when the other log has several matching QSOs, lower case modes
  and a SOAPBOX: mentioning QSO: no longer fail a log, and 5NN is read as
  599. No 2026 score changes in the HQP or CW Open Session 3; five CW Open
  reject reports change.
- **3.0.11** (2026-12-14) tightens HQP call and mode checks: a mode mismatch
  is decided by the band plan first, the part of a call after its / must be
  what the station sent or signed (W1AW/KH, W1AW/KH7 and W1AW alone are
  busted against W1AW/KH6, also when its check log doesn't hold the QSO, and
  before the location is checked), and a call-area call such as W1AW/7 with a
  mainland location counts as another station. The installer no longer
  needs leftover DLLs in `Deploy` and drops five unused ones. 2026 HQP scores
  against 3.0.10: N6GEO 360 to 300, AA1AO 156 to 138, K6FA 572 to 539, W5RAW
  2 to 0, NH6Y 5320 to 5376, WD6T/KH6 45260 to 45384. CW Open Session 3 is
  unchanged.
- **3.0.12** (2026-12-14) adds Open logs on Compare logs (one or both logs,
  read only, side by side), searches a station's own log before calling its
  call unique (KH6ML 17192 to 17080, the only 2026 score change against
  3.0.11), and asks QRZ.com for a call's country when the prefix list gives
  more than one DXCC entity (no 2026 changes). CW Open Session 3 is
  unchanged.
- **3.0.13** (2026-12-14) judges an HQP location that can't be checked
  against the other station's log by the stations working that call on the
  same band and mode within 10 minutes, before the whole-weekend vote.
  46 W1AW/KH6 MAU QSOs count again and 42 scores go up against 3.0.12 (for
  example K6GHA 5208 to 5320, W0ZB 855 to 944); W3KZX stays rejected. CW
  Open Session 3 is unchanged.
- **3.0.14** (2026-12-15) comes from going through every difference between
  3.0.13 and the official 2026 HQP results (`Docs\HQP 2026 compared with the
  official run.md`). When nothing nearby decides a location, only the QSOs
  in the same mode vote; W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good
  calls (the manager's ruling; KH7 covers all of Hawai'i); a contact logged
  again within three minutes with a different location or call is the
  correction; and a QSO in a mode the other station's log doesn't have at
  all is judged as if that station sent no log. 2026 HQP against 3.0.13:
  JH7UJU 350 to 418, K6FA 539 to 572, W5RAW 2 to 8, AH6K 2304 to 2470,
  WH6FBP 460 to 528, KH6HAM 33801 to 34485, WH6EY 150624 to 152640, IX1CKN
  5 to 2. CW Open Session 3 is unchanged.
- **3.0.15** (2026-12-15) renames the Pre-analysis report to **Calls as
  logged** (button, messages, `Calls as logged.xlsx` / `Calls as logged
  <session>.xlsx`, sheets Every call and location (or name) and Counts; the
  HQP heading Entity is now Location), because it can be made before or after
  analysis and reports what was logged. Its content, and every score and
  report, is the same as 3.0.14.
- **3.0.16** (2026-12-16) opens **Calls as logged** in its own tab, like the
  Mac version: each call, its total and every location (or name) logged for
  it with its count, a search box and **Export spreadsheet**, which saves
  the same workbook as before. Every score and report is the same as 3.0.15.
- **3.0.17** (2026-12-16) adds the **location variation report** to the
  Calls as logged tab: a check box, Only calls with more than one location
  (CW Open: name), and a Logs column naming the logs behind each value (also
  column E of the Counts sheet). Export spreadsheet now writes the calls
  listed. Every score and report is the same as 3.0.16.
- **3.0.18** (2026-12-17) removes the **Working folder**. Loading reads each
  log's corrected copy, otherwise the original, and only reads it; a log that
  can't be read is copied (not moved) to Inspect. Open logs shows the same
  file. Output folders from earlier runs keep their old Working folder; the
  analyzer leaves it alone. User manual.docx, with screenshots of the main
  window, is attached to the release. Every score and report is the same as
  3.0.17.
- **3.0.19** (2026-12-19): the QRZ.com button in Tools turns green with a
  check mark once QRZ.com accepts the logon, and a **Call lookup…** button
  next to it looks one call up on QRZ.com (see Call lookup under QRZ.com
  logon). Every score and report is the same as 3.0.18.
- **3.0.20** (2026-12-20): each log's reject report is `<call>.txt`
  instead of `<call>.rpt`, and `Review.rpt` is `Review.txt`, so they open
  in Notepad (see "Reject reports are .txt files"). Every score and report
  is the same as 3.0.19 apart from the file names. What's new also says what
  the CW Open dupe and X-QSO rules replaced.
- **3.0.21** (2026-12-20): a CW Open QSO that matches exactly is no longer
  taken by a looser search and judged against the wrong QSO (see "A QSO with
  an exact match isn't taken by a looser search"). In 2026 Session 3 six
  logs go up (7 QSOs, 3 multipliers) and none go down; HQP scores are the
  same as 3.0.20.

Each was published on GitHub with the installer and What's new attached.
**3.0.21 is the Latest release.** Whether a superseded release is deleted on
GitHub is decided each time; its tag is always kept. 3.0.1 and 3.0.2 were
deleted on 2026-12-11, because they have bugs that later versions fix; 3.0.3
and 3.0.4 were kept when 3.0.5 came out, and deleted on 2026-12-20 after
3.0.20 was released; 3.0.5 and 3.0.6 were deleted after 3.0.21.

Each published installer keeps its version: a change to what the installer
contains, even the license, gets a new version and release rather than a
replaced msi, so two different installers never share a version number.

To make a release:

1. Set the version in the six `AssemblyInfo.cs` files at 3.x (AnalysisEngine,
   Cabrillo, ContestLogAnalyzer, LogAnalyzerCommon, PrintEngine, ScoreEngine)
   and `ProductVersion` in `ContestLogAnalyzerSetup\Product.wxs`. The installer
   keeps the same upgrade code, so it replaces any earlier version.
2. Commit, push and tag it (`git tag -a v3.0.22 -m "Contest Log Analyzer 3.0.22"`,
   then push the tag).
3. Build the solution in Release. The installer project copies
   `ContestLogAnalyzerSetup.msi` into `Setup` at the top of the repository.
   `Setup` is ignored by git: installers go on GitHub, not in the repository.
   (The 2.x installers were committed there; they stay in the 2.x tags.)
   The installer takes its files from `Deploy`, which the Release build of
   ContestLogAnalyzer fills. Until 2026-12-14 it also listed five package DLLs
   that nothing uses (Microsoft.Extensions.DependencyInjection, Logging,
   Options and Primitives, and Newtonsoft.Json): the build never copied them,
   so the installer built only where old copies sat in `Deploy`. They were
   removed from `Product.wxs` and from PrintEngine's packages; the 3.0.10
   installer still has them, unused. PDFsharp needs only the two
   `.Abstractions` DLLs, which the build copies.
4. Create the GitHub release from the tag and attach the msi. With `gh`:
   `gh release create v3.0.22 --verify-tag --latest --title "Contest Log Analyzer 3.0.22" --notes-file notes.md Setup\ContestLogAnalyzerSetup.msi`.
   GitHub doesn't allow apostrophes or spaces in file names: it changes
   `What's new in 3.0.docx` to `What.s.new.in.3.0.docx`, so rename it on the
   release page (3.0.1 has it as `Whats-new-in-3.0.docx`).

The 2.x releases also carried the year's Hawai'i calls list (`2025_HiCalls.csv`
with 2.8.8.1). 3.0.1 doesn't: the 2026 list is for the 2026 logs, and the 2027
list doesn't exist yet. Add it to a release if HQP users need it.

### PDF score sheets

`PrintEngine\PDFGenerator.cs` writes the two PDF score sheets (a title on a
grey band, then a nine-column table with its heading row repeated on each
page) with PDFsharp-MigraDoc-GDI. Until 3.0.3 it used iText 9, which is
AGPL: that clashed with the installer license and its "may not sell" term.

- **Keep PDFsharp and MigraDoc at 6.2.4.** It is the last MIT version; 6.5.0
  (2026-10-14) and later are AGPL-3.0-only. `PrintEngine\packages.config`
  has `allowedVersions="[6.2.4]"`, so Visual Studio won't offer the update.
  Check the license of any new package on nuget.org before adding it.
- **System.Security.Cryptography.Pkcs** is listed only because PDFsharp
  depends on it (for signatures, which the app doesn't use); it isn't
  referenced or shipped. 8.0.1 had two denial-of-service advisories (NuGet
  warnings NU1902 and NU1903, Dependabot alerts); 8.0.2 fixes them.
- **System.ValueTuple:** MigraDoc uses tuples. The app's binding redirect used
  to point at 4.0.3.0, which isn't installed anywhere; it now points at
  4.0.0.0, the System.ValueTuple that is part of .NET Framework 4.8.
- The PDFs embed Arial, so they are about 100 KB instead of 32 KB, and the
  tables are a little tighter than iText's (7 HQP pages instead of 10). The
  table sits a point or two left of the title band; correcting that with
  `Rows.LeftIndent` overshot, so it was left as is.

## Reject reports are .txt files (2026-12-20, 3.0.20)

At the contest manager's request, each log's reject report in the Report
folder is named `<call>.txt` instead of `<call>.rpt` (`PrintManager.PrintLogSummaryReport`),
for both contests, so it opens in Notepad. The content is unchanged. Two logs
with one owner are `WD6T.txt` and `WD6T-KH6.txt`. The Report folder is
emptied at the start of each run, so no old `.rpt` files are left beside
the new ones. The Review folder's `Review.rpt` is now `Review.txt`, and the
Inspect folder's `HawaiiGrid.rpt` is now `HawaiiGrid.txt`. Older notes in this file still say `.rpt`.

## Questions for the CW Open organizer

Findings from the 282 logs of 2026 CW Open Session 3 (all Cabrillo 3.0):

| Header line | Logs |
|---|---|
| `CATEGORY-OPERATOR: SINGLE-OP` | 276 |
| `CATEGORY-OPERATOR: CHECKLOG` | 6 |
| `CATEGORY-ASSISTED: ASSISTED` | 190 |
| `CATEGORY-ASSISTED: NON-ASSISTED` | 66 |
| `CATEGORY-ASSISTED:` line missing | 24 |
| `CATEGORY-ASSISTED:` with no value | 2 |
| `NAME:` missing or empty | 7 |
| `CALLSIGN:` missing or empty | 0 |

1. **Missing assisted category.** 26 logs (about 1 in 11) don't say whether
   they were assisted. The app treats them as `ASSISTED`. Is that right, should
   they be `NON-ASSISTED`, or should the log be reviewed?
2. **Does the assisted category matter for CW Open results?** If results are
   not split by assisted and non-assisted, question 1 doesn't matter.
3. **Operator category.** An old note in the code says the organizer doesn't
   care if the category is wrong and that CW Open is always single operator.
   Is that still true? Should a `MULTI-OP` log be accepted?
4. **Invalid category values.** A value that is not a Cabrillo value (for
   example `CATEGORY-ASSISTED: YES`) now makes the log need review instead of
   being silently replaced. Is that what the organizer wants?
5. **Missing operator name.** 7 logs have no `NAME:` line. The app only notes
   it, because the sent name comes from the QSOs. Is a name required on the
   header? **Decided 2026-12-20 by the contest manager:** the sent name
   needn't match `NAME:`, and a log with no `NAME:` is only noted, as in
   the HQP (see "A missing NAME: is only noted" under CW Open).
6. **Check logs.** 6 logs are `CHECKLOG`. They are loaded and used to match
   other logs' QSOs but not scored. Is that right?
7. **Sent name rule details.** The app compares names ignoring upper and lower
   case, checks X-QSOs too, and ignores the `Name Sent:` header line. Is that
   how the organizer reads the rule?
8. **Must every QSO's sent name match the header `NAME:`? (2026-12-08)**
   **Decided 2026-12-20 by the contest manager: no.** It was built that day
   and taken out again; the first-QSO rule stays (see "A missing NAME:
   is only noted" under CW Open). As first relayed, the rule replaced the
   first-QSO rule below. `NAME:` is usually the
   operator's full name, while QSOs send one word, often a nickname. Cabrillo 3 logs have no separate "name
   sent" line; all 282 Session 3 logs have only `NAME:`. Comparing the sent
   name with `NAME:`:

   | Sent name compared with `NAME:` | Logs |
   |---|---|
   | Same as the whole `NAME:` (`NAME: BOB`, sends BOB) | 30 |
   | Same as the first word (`NAME: TOM SMITH`, sends TOM) | 169 |
   | Not a word of `NAME:`, usually a nickname | 76 |
   | No `NAME:` line | 7 |

   Examples of the 76: MICHAEL FALK sends MIKE, THOMAS MARTIN sends TOM,
   ANDREW L. FABER sends ANDY, HIDEO SHIMIZU sends HIDE, FOLDI LASZLO sends
   LACI, TODD BENDTSEN sends ED.

   An exact match would put about 245 logs in review; a first-word match about
   76 plus the 7 with no name. Questions:
   - Which "header name" is meant, and how must the sent name match it (whole
     name, first name, any word)?
   - Are nicknames such as MIKE for MICHAEL allowed?
   - What happens to a log with no `NAME:` line?
   - Until this is settled the app keeps the first-QSO rule, which still
     catches names that change mid-session (for example `BUDNT4QX`).
9. **Is Calls as logged (then the Pre-analysis report) used? (2026-12-08)** The Tools button writes
   a workbook listing every call in the included logs, the names others
   copied for it and how often (see "Calls as logged" above). Until
   2026-12-08 it left out the first call in sort order. Does the organizer
   use it, for example to spot busted calls or wrong names before scoring? If
   not, it could be removed; if so, is there anything they want added?
10. **Should a missing name hold up analysis? (2026-12-08)** **Decided
    2026-12-20 by the contest manager: no**, it stays a note, as in the
    HQP (see "A missing NAME: is only noted"). How it works:
    a log with no `NAME:` line, or an empty one, loads and is scored like
    any other. Log status shows "No operator name (NAME:) in the
    header", but the log is not copied to Review and analysis does not wait
    for it. Nothing in the scoring uses the header name: the name a station
    sent comes from its QSOs, and the sent-name check compares each QSO with
    the first QSO, not with `NAME:`. Session 3 has 7 such logs.

    The other choice is to treat it like an invalid header value: the log
    needs review (shown in red), a copy and a `.txt` go to the Review folder,
    and analysis waits until the log is unchecked or corrected in the log
    editor. Should a missing name hold up analysis that way? (Only for CW
    Open: in the Hawaii QSO Party the name isn't used, and the note stays
    for information only.) If the rule in question 8 is adopted, a log with
    no `NAME:` has nothing to check its sent name against, which is a reason
    to hold it.

Questions 11 to 14 came from reading the CW Open matching and scoring code
for the CW Open log checking document (2026-12-11). They are questions 1 to
4 in that document.

11. **QSOs not in the other station's log. (2026-12-11)** When the other
    station sent a log and the QSO can't be found in it at all, even after
    the widened searches and the busted-call check, the QSO is left
    unmatched and still counts (`LogAnalyzer.LastChanceMatch()` does
    nothing when it finds no match). The HQP rejects such a QSO as not in
    log. Should the CW Open reject it too?
12. **Dupes. (2026-12-11) Answered by the published rules:** a station
    may be worked once per band in each session; a dupe on the same band
    counts zero points, with no penalty. The analyzer follows this since
    2026-12-11 (see "Dupes, bands and mode follow the published rules"
    below).
13. **Unique calls. (2026-12-11)** A call that can't be checked against
    another log (it is in no other log, or the station sent no log) is
    accepted as a unique call unless it is on the bad call list. Is that
    how the organizer wants unique calls scored?
14. **Name ties. (2026-12-11)** The right name for a call is the one heard
    most often across all logs, counting every QSO: the station's own sent
    names and the names others copied (`CWOpenAnalyzer.MarkIncorrectContactNames()`).
    When two names are tied, the name counted most recently wins, so the
    choice follows no rule. Should a QSO with a tied name be accepted, or
    listed for the organizer to look at?

## CW Open

### Dupes, bands and mode follow the published rules (2026-12-11)

The 2026 CW Open rules on cwops.org (CW Open page) allow a station to be
worked once per band in each session, score a dupe on the same band zero
points with no penalty, and allow only 160, 80, 40, 20, 15 and 10 m and CW.
The analyzer didn't check any of these for the CW Open. Changed at the
contest manager's request, 2026-12-11:

- **Dupes** are marked once every log has been matched
  (`CWOpenAnalyzer.MarkDuplicates()`, called at the end of
  `LogAnalyzer.PreAnalyzeContestLogs()`). Of the QSOs with a call on a band
  that still count, the first by date and time counts and later ones are
  rejected as dupes ("Duplicates ignored for scoring purposes" in the reject
  report, with the QSO that counts). X-QSOs never count, so they are never
  compared.
- **Why after matching, not before:** marking dupes first and leaving them
  out of matching was tried. It went wrong both ways. K6LL logged NJ3K twice
  on 20 m (2056 and 2058) and NJ3K logged only the 2058 QSO; with the 2056 QSO
  kept as the first, the good 2058 QSO was the dupe and K6LL lost the call on
  that band. And KU8E's second QSO with N6CHU on 20 m is what found N6CHU's
  busted KV8E; left out of matching, the bust was missed and KV8E counted as
  a unique call. Matching every QSO and then comparing only the ones that
  still count avoids both.
- **Bands:** a QSO on any other band is rejected when the log loads, "This
  band is not used in this contest" (`LogProcessor.MarkContestBand()`, the
  HQP's band check, now used by both contests). It doesn't fail the log.
- **Mode:** a QSO in any mode but CW is rejected when the log loads, "This
  mode is not used in this contest" (`LogProcessor.MarkCWOpenMode()`, new
  `RejectReason.InvalidMode`, added at the end of the enum).
- In the reject report, a CW Open dupe now shows only the QSO that counts
  ("First match") and the dupe ("Duplicate match"). The HQP report is
  unchanged.

Tested on the 282 logs of 2026 CW Open Session 3, compared with the code
before the change: 107 dupes in 63 logs now score zero (43 logs lose 1 QSO,
the most is 7). No multiplier changes, no log goes up, and every other
reject is the same. Session 3 has no QSOs off the six bands or in another
mode.

The rules also say the contest is on one day, and the analyzer checks only
the time; that, and the other differences, are in section 9 of the CW Open
log checking document.

### A missing NAME: is only noted; the sent name needn't match it (2026-12-20)

The organizer's rule relayed on 2026-12-08 (question 8) was that every
QSO's sent name must match the header `NAME:`. It was built on 2026-12-20
(commit b2ecace: the whole `NAME:` or one word of it), which put 81 Session 3
logs in review, most of them for sending a nickname. The same day the
contest manager decided:

- **The sent name doesn't need to match `NAME:`.** That check was taken out
  again.
- **A log with no `NAME:` line** (missing, empty, NONE, UNKNOWN or
  [BLANK]) was then made to need review in the CW Open (commit 69eefe6).
  Later that day the contest manager decided to treat it **as in the HQP**:
  Log status shows `No operator name (NAME:) in the header` (amber), and the
  log is not held or copied to Review. The code is back to how it was before
  b2ecace, so both contests share it.
- **The sent name must not change during the session** (below) still
  applies; a log that breaks it needs review.

Tested with ScoreBench on copies of the 282 Session 3 logs and the 218
2026 HQP logs, against the "var" baseline: both contests are identical to
it (every score, reject, review flag, QSO and report file; the Calls as
logged workbooks differ only in their random relationship IDs). In Session
3 one log needs review, AA3B (one QSO sent `BUDNT4QX`), and the 7 with no
`NAME:` (DL5AXX, G0MFR, G4BFG, K8GB, KM4JEG, N4HAI, W0ABE) show the note.

### A QSO with an exact match isn't taken by a looser search (2026-12-20, 3.0.21)

Found while checking DK9PY's QSOs with KU8E against the official run. When a
station logs the same contact twice and the other station logs it once (or
twice, with different serials), the QSO with no exact match went on to the
search without serial numbers (`SearchWithoutSerialNumber`). That search
could take the other station's good QSO, the exact match of the second QSO,
and judge it against the wrong serial number. N3RD logged K5ZD once on 40 m
at 2313 and copied it right; K5ZD logged N3RD at 2309 (received 387) and at
2313. K5ZD's 2309 QSO took N3RD's 2313 QSO and rejected it as "69 --> 55".
The official 2026-12-06 run had the same fault.

Fix: before the looser CW Open searches, `CWOpenAnalyzer.NotExactlyMatchedElsewhere()`
leaves out every candidate that exactly matches (calls, names, both serial
numbers, band, within 10 minutes) another of the searching log's QSOs with
that station. `LogAnalyzer.FullParameterSearch()` applies it; the HQP is
unchanged.

Tested with ScoreBench on copies of the 282 Session 3 logs and the 218 2026
HQP logs, compared with 3.0.20: the HQP is identical. In Session 3 six logs
go up and none go down:

| Log | QSOs | Mults | Wrongly rejected QSO |
|---|---|---|---|
| N3RD | 442 → 443 | 261 | K5ZD, 40 m |
| NJ3K | 218 → 219 | 183 → 184 | K6LL, 20 m (its only QSO with K6LL) |
| VE3CT | 107 → 108 | 90 | G4PVM, 40 m |
| K6LL | 359 → 360 | 246 | N3RD, 15 m |
| K3AJ | 77 → 79 | 72 → 74 | SP5LST, 20 m, and K3WW, 40 m |
| NM2A | 171 → 172 | 135 | W0AAE, 40 m |

The other station's extra QSO no longer gets a wrong serial-number reason.
If it isn't in the other log at all it now counts, as any unmatched CW
Open QSO does (question 11), and the matched one is its dupe (K5ZD, G4PVM,
W0AAE; same score). If it went to a different call, it is rejected as a
busted call (AB5SE's K7RB for K6RB, WA2LMC's M5MOT for W5MOT; same score).
KU8E's report no longer says DK9PY's 185 should have been 184: that QSO is
now KU8E's dupe. Dupes listed in Session 3: 106 → 112. Scores: 6 logs up,
QSOs +7, multipliers +3.

### Sent name must not change during a session (2026-12-07)

> **Confirmed 2026-12-20** by the contest manager: this is the sent-name
> rule. The sent name needn't match the header `NAME:` (above).

From the contest organizer: the name a contestant sends on their first QSO is
the name they must send for the whole session. If any QSO in the log sends a
different name, the log must be marked as needing review.

How the app applies it:

- Each CW Open log covers one session. QSOs outside the session are not
  counted and are not checked.
- The first QSO is the earliest in-session QSO by date and time. When two QSOs
  share the earliest time, the one earlier in the file is first. X-QSOs are not
  used to pick the first QSO.
- Every in-session QSO, X-QSOs included, is compared with that name, ignoring
  case and surrounding spaces.
- The `Name Sent:` header line is not used for this check.
- A log that fails the check is still loaded and stays checked. Log status
  shows `Sent name not consistent: first QSO sent <name>, <n> QSOs sent <other
  names>. Copy placed in Review`. The Review folder gets a copy of the log and a
  `<log>.txt` file listing the QSOs that sent a different name.
- Analysis cannot start while such a log is checked (2026-12-08). The contest
  manager unchecks it, or corrects it in the log editor.

Code: `LogProcessor.CheckSentNameConsistency()` (AnalysisEngine),
`ContestLog.NeedsReview` (Cabrillo), `MainForm.SentNameNote()` and
`MainForm.CopyLogToReviewFolder()`.

## Hawaii QSO Party

### Rules for 2026 (saved 2026-12-08)

The published rules, as provided, kept here to check the analyzer against.

**Purpose:** promote contacts between as many Hawai'i and non-Hawai'i
stations as possible.

**Rules**

1. The operating period is 36 hours, from 1600 UTC Aug 22 to 0359 UTC Aug
   24, 2026. In Hawai'i that is 6 am Saturday to 6 pm Sunday. (The rules as
   pasted said Aug 21 to Aug 23, but Aug 21, 2026 is a Friday; the logs run
   from 1600 UTC Aug 22 to 0359 UTC Aug 24.)
2. Only the 10, 15, 20, 40, 80 and 160 meter bands count.
3. A station can be worked only once per band and mode (CW, SSB, digital).
4. Digital includes all digital modes (RTTY, PSK, QPSK, FT-x, VarAC and so
   on).
5. Spotting networks are allowed and encouraged.
6. Operation must follow home country regulations.
7. Logs must be submitted electronically within 14 days after the event.

**Exchange**

- Hawai'i stations send a signal report and their Hawai'i multiplier.
- Non-Hawai'i stations send a signal report and their state or province.
- Stations outside the USA and Canada send "DX".
- If the mode can't send the QTH name, a 4-character grid square is allowed.

**Categories**

| Category | Limit |
|---|---|
| S/O QRP | Single operator, 5 W or less |
| S/O LP | Single operator, 100 W or less |
| S/O HP | Single operator, 1500 W or the legal maximum, whichever is less |
| M/M LP | Multiple operators, multiple stations, 100 W maximum |
| M/M HP | Multiple operators, multiple stations, 1500 W or the legal limit |

**Contacts:** Hawai'i stations work anyone; non-Hawai'i stations work only
Hawai'i stations. Each station can be worked three times per band: once each
on CW, SSB and digital (any binary mode, including RTTY, FT8, FT4 and Winlink
P2P).

**Points:** SSB 2, CW 3, digital 3.

**Multipliers**

- Non-Hawai'i stations: the 14 Hawai'i districts, per band. At most 84 (6
  bands × 14 districts).
- Hawai'i stations: the 14 Hawai'i districts, plus US states (including DC
  but not Hawai'i), Canadian provinces and DXCC entities. Once only, not per
  band. ("but not Hawai'i" is the manager's change of 2026-12-08: Hawai'i
  itself is no longer a multiplier for a Hawai'i station.)
- Only the names on the Mult Map are accepted for the districts (manager,
  2026-12-08). Lanai is `LNI`.
- A grid square is allowed when the mode can't send a multiplier name (FT8,
  for example). Log checking works out the most likely multiplier and uses it
  in the final score.

**Score:** total QSO points times the number of multipliers earned.

### Band and contest period checks (2026-12-08)

Before this, nothing rejected an HQP QSO on another band or outside the
contest period. Now they are marked invalid, so they are listed in the log's
reject report instead of failing the whole log. A QSO that already has
another reject reason keeps it.

- **Band** (rule 2): only 10, 15, 20, 40, 80 and 160 m count. Anything else,
  including a frequency the app can't place on a band, is rejected with
  "This band is not used in this contest". Checked when the log loads
  (`LogProcessor.MarkContestBand()`, used by the CW Open too since
  2026-12-11).
- **Contest period** (rule 1): 36 hours, 1600 UTC Saturday to 0359 UTC
  Monday. A QSO outside it, or with a date or time that can't be read, is
  rejected with "The QSO is outside the contest period". Checked when
  analysis starts (`LogAnalyzer.MarkHQPOutsideContestPeriod()`), because it
  needs every log.

  **Which weekend comes from the logs (changed 2026-12-08).** The date itself
  doesn't matter, only a log that differs from the majority. Each log votes
  for the weekend most of its valid QSOs fall in, and the weekend most logs
  vote for is the contest (`LogAnalyzer.HQPContestPeriodFromLogs()`). So a
  log with a wrong date or year, or a clock a whole weekend off, has those
  QSOs rejected, and the check works whatever weekend the contest is held.
  Check logs vote and are checked too. A QSO a day off but still inside the
  weekend (Saturday logged as Sunday) can't be caught this way.

  Before, the period was worked out from a calendar rule (the fourth
  Saturday of August in the contest year), which would have rejected every
  log if the contest moved. For 2026 both give 1600 UTC Aug 22 to 0359 UTC
  Aug 24, and the results are identical. Tested: every log moved a week
  later scores exactly as before; one log moved a week and one dated 2025
  have all their QSOs rejected and nothing else in them changes.

  A side effect of rejecting a whole log's QSOs (the same before): another
  station's busted call for that log is no longer caught, because the bust
  is found by looking in the log for the real call. In the test, K0DTJ's and
  N6RO's QSOs with WH6T, a bust of WH7T, were accepted when WH7T's log was a
  week off.

In the 2026 logs this rejects one QSO: AH7RF with KZ2V at 0400 UTC Aug 24.
AH7RF loses 3 points; nothing else changes, and CW Open results are
unchanged. Tested with added QSOs on 17, 6 and 30 m, at 1559 and 1600 UTC
Aug 22, at 0359 and 0400 UTC Aug 24, and dated 2025.

### Questions for the HQP organizer (2026-12-08)

From checking the 2026 scores against the rules above (218 logs).

Emailed to the HQP manager on 2026-12-08. Answered the same day; the answers
and what changed are in "The manager's answers" below.

1. **Extra multiplier for Hawai'i stations.** `ScoreHQP` adds one multiplier
   to every Hawai'i station that worked at least one Hawai'i district. The
   code calls it "a little bit of a hack": Hawai'i stations weren't getting a
   multiplier the first time they worked a Hawai'i station, and it asks
   whether that is now handled elsewhere. The rules give no bonus, and the
   check found the district is already counted, so the +1 looks like an extra.
   In 2026 it raised 11 Hawai'i logs by one multiplier: AH6HY, AH6K, AH7RF,
   KH6HAM, KH6KB, KH6ML, KH6TU, KN6BAZ, WH6EY, WH6R and WH7T (for example
   KH6TU 82 instead of 81, KN6BAZ 3 instead of 2). Should the +1 be removed?
2. **Lanai abbreviation.** The app's district list has `LNI` for Lanai.
   `LAN`, `LANI` and `LANAI` are listed as alternates, but a 3-letter
   exchange skips the alternate check, so a QSO sending `LAN` would likely
   be rejected as an invalid district. Which abbreviation is official, and
   should both be accepted? The 2026 logs have one `LNI` and no `LAN`.
3. **One operator, two logs: WD6T.** WD6T sent a California log (`WD6T`,
   12 QSOs) and a Hawai'i log (`WD6T/KH6`, 377 QSOs). The app scores both
   separately: as a mainland station and as a Hawai'i station. Both have the
   log owner `WD6T`, so the reject report for one used to overwrite the
   other's `WD6T.rpt` (fixed, see below). Are two logs from one operator
   allowed, and should they be scored separately, combined, or should only
   one count?

### Reject reports for two logs with one owner (2026-12-08)

Reject reports are named after the log owner, the call without any "/"
part. When two logs have the same owner, the second report overwrote the
first. Now, only for logs that share an owner, each report is named after
the `CALLSIGN:` line as written, with "/" as "-", and the report title shows
that call: `WD6T.rpt` and `WD6T-KH6.rpt` ("results for WD6T/KH6"). If two
such logs have the same `CALLSIGN:`, the log's file name is added
(`WD6T_WD6T.rpt`, `WD6T_WD6T-second.rpt`). Every other report keeps its name.

Code: `PrintManager.PrintLogSummaryReports()` and `ReportNames()`, and the new
`LogHeader.CallSignAsSent`. In 2026 HQP only the WD6T reports change; CW Open
output is unchanged. Tested with a third WD6T log copied under another file
name: 219 logs gave 219 reports.

### Compared with the official 2026 results (2026-12-08)

The official 2026 scoring (`Documents\HQP_2026`, run
2026-09-10 with the 2.x version) differs from the current code on 114 of 218
scores. Most of the difference is in the contact entity check.

**The 3.0 work didn't cause it.** v2.8.8.1, the installed 2.x program
(`Program Files (x86)\W6OP\Contest Log Analzer`, built 2025-09-17) and the
current code all give the same scores on the same logs (only AH7RF differs,
by the one QSO the new contest period check rejects). The logs in the
official Working folder are identical to `Documents\2026_HQP_Logs`. The
official run can't be reproduced exactly: v2.8.8 is closer (51 rows differ)
but not the same, so it probably came from an unreleased build.

**What was wrong: the entity check was a majority vote** (fixed, see below).
`HPQAnalyzer.MarkIncorrectContactEntities()` (added 2025-09-17, commit
7708297) takes every QSO in every log with the same contact call and treats
the most common entity as correct. It never looks at what the contacted
station sent in its own log. For each QSO only the current code rejects, the
contacted station's own log was checked (same calls, same band, within 10
minutes):

| Contact | QSOs | What happened |
|---|---|---|
| W1AW/KH6 | 92 | Worked from two districts: others logged LHN 232 times and MAU 155 times. Its own log (the MAU station) shows it sent MAU in these QSOs. Wrongly rejected. |
| WD6T | 7 | The California log and the WD6T/KH6 log are pooled as one call, so MAU outvotes CA. The California log shows it sent CA. Wrongly rejected. |
| KN6VTC | 1 | Others logged CA; its own log shows it sent WA. Wrongly rejected. |
| W1AW/KH6 as OR, HIL | 4 | OR can't be right for a Hawai'i station. HIL has no QSO in its log to check. Probably right. |
| AH6WP as HIL | 3 | No log; the Hawaii call list says KON. Probably right. |
| W1AW/KH6 as MAU, AJ2Y, KL2A | about 40 | No QSO in the contacted station's log to compare with (most likely the W1AW/KH6 operators whose logs weren't included). Can't be decided from the logs. |

The 100 wrong rejections cost 88 scored logs one QSO or more. Two QSOs were
rejected only by the official run, both in the W1AW/KH6 check log, and both
correctly (KG9X sent IL, WB4HRL sent SC); no score changes because check logs
aren't scored. The rest of the differences in the reports are the WD6T/KH6
report's new name (`WD6T-KH6.rpt`).

**Fixed (2026-12-08):** the entity check now uses the other station's own
log first; see "How the contact entity check works" below. Results on the
2026 logs, compared with before the fix:

- 107 QSOs are no longer rejected. For every one, the other station's log
  shows it sent what was logged (W1AW/KH6 96, WD6T 7, KN6VTC 2, and two more).
- 16 QSOs are newly rejected. For every one, the other station's log shows
  it sent something else (W1AW/KH6 sent MAU where LHN was logged, 12; KG9X,
  WB4HRL, KN6VTC and AH6HY, 1 each).
- Scores differing from the official run: 114 before, 54 now. Every
  remaining difference that can be checked against a log now goes the
  current code's way: the official run accepted 14 QSOs whose other side
  shows a different entity, and rejected 6 whose other side confirms them
  (4 by W1AW/KH6 sending MAU, AH6HY sending PRL, KN6VTC sending WA). The
  other 44 QSOs rejected only now have no matching QSO in the other station's
  log, so the vote decides them; most are W1AW/KH6 QSOs from the operators
  whose logs weren't sent.
- CW Open results are unchanged.

QSOs in check logs are checked too, but only through other logs: when
another station's QSO is matched to a check log's QSO, a check log QSO with
the wrong entity is marked. (Corrects an earlier note here that said check
log QSOs weren't checked.)

### The manager's note about W1AW/KH6 (2026-12-08)

- **"W1AW-KH6.log wasn't matched with W1AW/KH6 in the IX1CKN log, so it
  scored as log not found."** Not what happens in 2026: the app identifies a
  log by its `CALLSIGN:` line, not its file name, and both IX1CKN QSOs with
  W1AW/KH6 are accepted, in the official results and now. Neither review
  report mentions IX1CKN or W1AW/KH6. A file name with "-" for "/" is fine.
- **The W1AW/KH6 log is missing many QSOs; the other operators' logs will be
  sent.** This should also settle most of the "can't be decided" W1AW/KH6
  QSOs above, once those QSOs can be matched.
- **One station in two districts (AH7RF in 2024: KAM one day, KOH the next).
  Can one log be appended to the other, and does QSO order matter?** Tested
  on the 2026 logs: AH7RF's QSOs in reverse order, and KH6TU's log split into
  two complete logs (each with its header and `END-OF-LOG:`) in one file,
  score exactly as before. The header lines are read from the first log, and
  every `QSO:` line is used wherever it is. Order only changes which of two
  dupes is the one rejected and which QSO is listed as the multiplier, not
  the score. Two separate logs with the same call also load, but are scored
  as two entries, as WD6T was.

  **But an appended log from a station that moved is not allowed.**
  The manager answered that each location is a separate log, scored
  independently. `HPQAnalyzer.MarkIncorrectSentEntity()` takes the district
  a station sent most often in its own log as right, and rejects every QSO
  where it sent something else ("sent entity incorrect"). Tested: with the
  last third of AH7RF's QSOs changed to send KON, 139 of those 140 QSOs were
  rejected. Since 2026-12-08 such a log is also flagged for review when it
  loads, so it can be split first (see "The manager's answers").

Follow-up questions from this note (emailed to the manager on 2026-12-08;
answered the same day, see "The manager's answers"):

1. **Dupes for a station that moves.** The rules say a station can be worked
   once per band and mode. If AH7RF works K6XX on 20 m CW from KAM and again
   from KOH, the app marks the second as a dupe, in both logs. Is the second
   QSO allowed because the district changed?
2. **KAM.** KAM is not in the app's district list, so a QSO sending it is
   rejected as an invalid district. Was it a district in 2024, and is it one
   now?
3. **Which log is scored** when a station operates from two districts: one
   appended log, or two logs scored separately?

### How the contact entity check works (2026-12-08)

For every valid QSO in an HQP log, the app checks the entity the operator
logged for the other station (its Hawai'i district, state, province or
"DX"). Code: `HPQAnalyzer.MarkIncorrectContactEntities()`.

1. **The other station sent a log and the QSO is in it.** The app finds the
   same QSO in the other station's log: the two calls the other way round,
   on the same band and mode, within 10 minutes (the nearest in time if there
   is more than one; `FindOtherSideForEntity()`). Its log says what it sent:
   - the logged entity matches what it sent: the QSO is accepted;
   - it doesn't: the QSO is rejected, "The entity is incorrect - logged -->
     sent".

   This is the only direct evidence, so it always wins. It handles a station
   that sends different districts during the contest (several operators on
   one call, like W1AW/KH6, or one that moves) and two logs with the same
   call (WD6T and WD6T/KH6): only the matching QSO is compared.

2. **The other station sent no log, or the QSO isn't in it.** There is
   nothing to compare with, so the app falls back to a majority vote: every
   QSO in every log with that call is gathered, and the entity logged most
   often is taken as right. If no entity was logged more than once, the call
   is looked up (country, and state or province) instead. A logged entity
   that doesn't match is rejected.

A rejected QSO is listed in the operator's reject report with the logged and
the expected entity.

**Same mode only (2026-12-12).** Until then a QSO in another mode was taken
when there was none in the same mode. In 2026 W1AW/KH6 was on the air from
LHN (no log) and from MAU (AD6E's check log), and eight QSOs with the LHN
station were rejected as "LHN --> MAU" against AD6E's QSOs in another mode a
few minutes away: AA6MU, KJ6MBW, KZ3P, N1LQ, N5GG, N6IC, N6RO and VE2GT now
score higher. Five LHN --> MAU rejects remain (JE1LFX, K1GQ, K6ICS, KE8FT,
N6GEO): each is in AD6E's log on the same band and mode, so those operators
really worked MAU. The official 2026 results had none of these rejects; the
step came in with 3.0.

Before 2026-12-08 only step 2 existed, so a station's own log was never
used, and correctly copied QSOs were rejected whenever most other stations
logged something else (see "Compared with the official 2026 results").

### The manager's answers (2026-12-08)

The HQP manager answered all six questions on 2026-12-08. The reply, with
what changed, was emailed the same day; it also asked whether the multiplier
change applies when 2026 is re-scored or only from 2027. It is from 2027:
the 2026 results are final (see "The 2026 results are final").

| Question | Answer | What changed |
|---|---|---|
| 1. Extra multiplier for Hawai'i stations | Hawai'i itself is not a multiplier; he is changing the rule to say "US states (including DC but not Hawaii)" | The +1 is removed from `ScoreHQP` |
| 2. Lanai | `LNI` is the only Lanai abbreviation (`LAN` clashes with LANE county in another state's party). Only the names on the Mult Map are accepted, no variants | The list of alternate spellings is removed |
| 3. WD6T's two logs | Two separate logs (remote to KH6, and from home), scored independently | Nothing: that is how they are scored |
| 4. Dupes for a station that moves | Two logs from two locations, scored independently | A QSO with the same call in a different district is not a dupe |
| 5. KAM | Not a mult name and never was; probably meant KON | Nothing: KAM is rejected as an invalid district |
| 6. Which log is scored for a station that moves | Each location is its own log, scored independently | A log that sends more than one location is flagged for review |

He also asked who was on from Lanai. Nobody: the only `LNI` in the 2026 logs
is N6GP's RTTY QSO with NH6D (21 MHz, 2250 UTC Aug 23). Everyone else logged
NH6D in KAU, NH6D sent no log, and the QSO is rejected.

**About "/" in file names.** He suggested replacing "/" with "_" or "-" in
file names and in every call in the logs. Not needed: the app identifies a
log by its `CALLSIGN:` line, never by the file name, so a file can be named
`WD6T-KH6.log` while the log and everyone else's logs keep `WD6T/KH6`.
Rewriting the calls inside the logs would stop them matching the other
stations' logs. Two logs from one operator get separate reject reports (see
"Reject reports for two logs with one owner").

**County-line operation.** He notes that HQP allows a station on a district
line to send both districts, the way CQP allows `PLUM/LASS`, and a second QSO
with the other district counts. Nobody has done it in HQP yet. The dupe
change below already counts the second QSO; a single exchange such as
`KOH/KON` would still be rejected as an invalid district.

Tested 2026-12-10 on a copy of the 2026 logs: K6GHA logging WH6EY as
`KAU/KON` is rejected ("should be a Hawai'i district"). WH6EY sending
`KAU/KON` on one QSO flags its log for review (more than one location),
which holds up analysis in the app, and K6GHA's QSO, logged as `KAU`, is
rejected because it doesn't match what WH6EY sent. The user doesn't know
whether a combined exchange should be accepted; it stays a question for the
HQP manager in the HQP log checking document, along with whether the other
station gets one multiplier or both.

#### Changes made

- **No extra multiplier for Hawai'i stations.** `ScoreHQP.TotalMultipliersForHPQContestant()`.
  The 11 Hawai'i logs listed in question 1 each lose one multiplier (KH6TU
  82 to 81, KN6BAZ 3 to 2).
- **Only Mult Map names.** The `ALTHQPMults` list (HILO, KONA, MAUI, LAN,
  PEARL and others) and `LogProcessor.CheckForAlternateHQPMult()` are gone, so
  those spellings are rejected as invalid districts instead of being
  converted. No 2026 QSO used one. `HQPMults.LNI`'s label also said "LAN"; it
  now says "LNI" (the check uses the name, so this changed nothing).
- **Same call, different district, not a dupe.** `HPQAnalyzer.MarkDuplicates()`
  no longer treats two QSOs on the same band and mode as dupes when they
  logged the station in two different Hawai'i districts. Only Hawai'i
  districts are compared: a mainland QSO logged again a minute later with a
  corrected state (KH6TU logged K9DX as IL, then DE) is still a dupe. In 2026
  this adds one QSO and one multiplier to WA2JQK (W1AW/KH6 in MAU, then in
  LHN). In 19 other logs a W1AW/KH6 QSO in one district is no longer listed
  as a dupe of one in the other; the entity check now judges each, and their
  scores don't change.
- **Logs that send more than one location are flagged.**
  `LogProcessor.CheckSentEntityConsistency()` finds the district, state,
  province or DX a log sends most often and lists the QSOs that send
  anything else (`ContestLog.SentEntity`, `ContestLog.SentEntityMismatchQSOs`).
  As with a CW Open log whose sent name changes, the log loads, Log status
  says `Sends more than one location: most QSOs sent <entity>, <n> QSOs sent
  <others>. Copy placed in Review`, the Review folder gets a copy and a
  `.txt` listing those QSOs, and analysis waits until the log is unchecked,
  corrected in the log editor (a few mistyped QSOs) or split and reloaded.
  No 2026 log sends more than one; the AH7RF test copy that moves to KON is
  flagged.

Results on the 2026 logs: only the 12 logs above change score. CW Open is not
affected.

### The 2026 results are final (2026-12-08)

The 2026 contest is over and its results are posted; nothing will be
re-scored or republished. So the rule changes above (no Hawai'i multiplier,
Mult Map names only, the dupe and location changes) take effect from 2027.
The 2026 logs and the official 2026 results stay as test data only: when
this version scores them, the 11 Hawai'i logs are one multiplier lower than
the official results because of the rule change, not a fault.

### Dupes: the first QSO is still checked against the other log (2026-12-11)

`HPQAnalyzer.MarkDuplicates()` marks dupes before matching. It used to mark
the first QSO of each set of dupes as already matched, so that QSO was never
compared with the other station's log. In 2026, K5QQ's logging program wrote
every QSO into the log twice; its 15 m QSO with WH6EY at 1917 isn't in
WH6EY's log, but counted. The first QSO is now matched like any other, and
that QSO is rejected as not in log. K5QQ goes from 84 to 72, one more
difference from the official 2026 result (84, which has the same fault).
Every other 2026 score is unchanged; JA6GCE's reject report now also shows a
busted-call guess (AH6TU --> KH6TU) for a QSO it already lost.

The HQP still picks dupes before matching, unlike the CW Open (see "Dupes,
bands and mode follow the published rules"). Picking them after matching was
tried on the 2026 logs: it didn't help any log, and it cost N6GEO a QSO and a
multiplier. AH7RF's second 20 m QSO with N6GEO, a dupe, was matched against
N6GEO's 15 m QSO and N6GEO was blamed for the wrong band, although AH7RF had
also logged that QSO on 15 m.

### Dupes: the first QSO that passes counts (2026-12-13)

Decided by the user on 2026-12-13. Dupes are still marked before matching
(so the N6GEO problem above can't happen), but a set no longer scores nothing
when its kept QSO fails. Once every log has been checked,
`HPQAnalyzer.PromoteDuplicates()` takes each set whose kept QSO was rejected
for another reason (not in log, busted call, bad call list, wrong entity),
makes the next dupe in log order valid and runs the same checks on it
(`LogAnalyzer.CheckHQPQso()`, also used by the main pass), until one passes.
A dupe that fails is rejected for its own reason; the ones after the QSO
that passes stay its dupes, and the reject report shows it as the first
match. It runs after every log because checking one log can reject a QSO in
another.

In 2026 only one kept QSO of a set was rejected: K5QQ's 15 m QSO with WH6EY
at 1917, which its program logged twice. The second copy now fails the same
way and is listed as not in log instead of as a dupe; no score changes, in
the HQP or the CW Open. Tested on a copy of the 2026 logs with failing
attempts added ahead of two good QSOs in AH7RF's log (K3PA logged as MO and
then NE before the real KS QSO, and an NR0P QSO that isn't in NR0P's log
before the real one): before the change AH7RF lost both sets (71,862); after
it the real QSOs count and AH7RF scores its 2026 total (72,216), and every
other log is unchanged.

### Still waiting on the HQP manager (as of 2026-12-08)

- **The other W1AW/KH6 operators' logs.** Only useful for testing now. With
  them, most of the 44 QSOs now decided by the majority vote (see "Compared
  with the official 2026 results") can be checked against what W1AW/KH6
  actually sent, to confirm the entity check.

Confirmed (2026-12-08): a station that works a moving station in two
districts on the same band and mode gets both QSOs, as the app now does.

**Multiplier flag for mainland stations.** Each district counts once per
band, which is right. But the QSO flagged as the multiplier
(`QSO.IsMultiplier`) is the first valid QSO on the band, not the first QSO
with that district, so on a band with three districts one QSO carries the
flag three times and the other two carry none. Nothing reads the flag (no
report or score uses it), so it changes nothing. The QSOs are taken in the
order they are in the log file. The user doesn't mind, as long as each
district counts once per band.

**Idea, not built:** a "Split by location" action on Log status for a log
flagged as sending more than one location. It would show how many QSOs sent
each location, and on OK write one log per location into the log folder (the
original header, only that location's QSOs, named like `AH7RF-KON.log`), move
the original to Review and reload. A choice, not automatic, because a few
QSOs with a mistyped district would otherwise become a tiny log. Until then
such a log is split by hand.

### Question for the HQP manager: KH7 (2026-12-14) — answered 2026-12-15

1. **Is a /KH7 call a Hawai'i station?** K6FA logged
   `QSO: 7031 CW 2026-08-23 0556 K6FA 599 CA W1AW/KH7 599 LHN`. The app now
   rejects it as a busted call (W1AW/KH7 --> W1AW/KH6), because W1AW only
   signed W1AW/KH6 and the bad call list has the same entry; see "Unmatched
   QSOs are checked for busted calls too". But KH7 is generally Kure Atoll
   (KH7K), which is not one of the Hawai'i multiplier districts, and a
   portable /KH7 doesn't name any of them. Today the app takes the district
   from the exchange (LHN here), so a /KH7 or KH7/ call that sent a valid
   district would count as a Hawai'i QSO. Should a QSO with a /KH7 or KH7/
   call count, and with which district? And should a station signing from
   Kure Atoll count at all? Calls whose own prefix is KH7 or WH7 (WH7T,
   AH7RF) are Hawai'i calls and aren't the question.

   **Answer (contest manager, 2026-12-15):** KH7 now covers all of Hawai'i,
   not just Kure. W1AW, W1AW/7, W1AW/KH7 and W1AW/KH6 are all good: W1AW
   ran several stations that weekend, some in Hawai'i and some on the
   mainland. See "W1AW's calls are all good" above.

### Question for the HQP manager: W1AW/KH6 logs and the nearby vote (2026-12-14, not sent yet)

2. **Can the missing W1AW/KH6 logs be had, and is the nearby vote the right
   rule until then?** W1AW/KH6 was on the air from LHN and MAU at the same
   time. The only log received is AD6E's MAU check log (digital and CW, no
   phone), so QSOs with the LHN operation, and with MAU on phone, can't be
   checked against a log. The app now judges their district by the other
   stations that worked W1AW/KH6 on the same band and mode within 10 minutes
   (see "The entity vote looks at nearby QSOs first"): 46 MAU QSOs that the
   whole-weekend vote rejected count again, and W3KZX (MAU on 21307 at 2342,
   in the middle of a run of LHN QSOs on 21307) stays rejected. The Mac
   analyzer instead accepts any Hawai'i district for such QSOs, which would
   also credit W3KZX. (a) Could the LHN operator's log and the MAU phone
   log be obtained? With them, every one of these QSOs is decided by the
   station's own log and no vote is needed. (b) If not, is the nearby vote
   acceptable, or should a QSO with a multi-location station that sent no
   matching log get the benefit of the doubt for any Hawai'i district?

### Question for the HQP manager: a clock an hour off (2026-12-15, not sent yet)

3. **Should a QSO logged exactly an hour apart by both stations count?**
   KH6TU logged
   `QSO: 21033 CW 2026-08-23 1958 KH6TU 599 MAU VE7CV 599 BC` and VE7CV logged
   `QSO: 21033 CW 2026-08-23 1857 VE7CV 599 BC KH6TU 599 MAU`: same band,
   mode, frequency, calls and exchanges, 61 minutes apart, and neither log has
   another QSO with the other. It looks like one clock set an hour off. The
   official 2026 run accepted both sides; the app now rejects both as not in
   log, because the two QSOs must be within 10 minutes (kept on 2026-12-09,
   see "HQP not-in-log QSOs"). It costs KH6TU and VE7CV one QSO each (VE7CV
   196 to 175 against the official result). Should a whole-hour offset
   (60 minutes give or take the usual 10) be forgiven when everything else
   matches and neither log has a closer QSO with the other station, or does
   the 10-minute rule stand?

   A second case (D56 of the official comparison): AH7RF logged
   `QSO: 14044 CW 2026-08-23 0024 AH7RF 599 KOH WA6OUD 599 CA` and WA6OUD
   logged `QSO: 14000 CW 2026-08-23 0323 WA6OUD 599 CA AH7RF 599 KOH`, the
   same minute give or take one but three hours apart, and neither log has
   another QSO with the other. WA6OUD's six-QSO log looks typed in by hand,
   so this is more likely a mistyped hour than a clock. The official run
   accepted AH7RF's side and rejected WA6OUD's; the app rejects both. Does
   the same answer cover a single QSO a whole number of hours off?

### Question for the HQP manager: a location that changes partway through (2026-12-15, not sent yet)

4. **Should a location that two stations logged early, before a station
   apparently switched, get the benefit of the doubt?** AH6WP sent no log.
   In time order the other logs have it as: KY7M HIL (08-23 0243, 20m PH),
   three FT8 QSOs as HI, KY7M HIL (2339, 20m CW), K6GHA HIL (2356, 14047 CW),
   then from AA6MU at 2359 on, 14 KON on 20m CW (with WHN, KOH and VOL once
   each, and two HI). Every HIL comes before the first KON, from two
   different stations, and nobody logged HIL after it, which looks as if
   AH6WP sent HIL at first and then KON; both are Big Island districts. The
   Hawaii call list has AH6WP in KON. The official 2026 run accepted the
   three HIL QSOs; the app rejects them (HIL --> KON), because it treats a
   station as being in one location all weekend: one KON nearby isn't enough
   to decide, so the whole contest votes and KON wins. It costs K6GHA one QSO
   and KY7M two. Should the app accept a location that two or more stations
   logged, when those QSOs all come before (or after) the QSOs logging the
   other location, as a station that changed what it sent? Or is a station
   without a log held to the location most stations logged?

### Question for the HQP manager: a log with no QSOs in a mode (2026-12-15, not sent yet)

5. **Should a QSO count when the other station's log has no QSOs at all in
   that mode?** Six stations sent logs with no digital QSOs, but Hawai'i
   stations logged them on FT8, often two of them minutes apart on 15m:
   K5CM (KH6HAM 1732, WH6EY 1743), WD0BRP (1734, 1737), N5KW (1738, 1745),
   VE3RQ (1752, 1754), plus F4BHK and K0TC with WH6EY. They most likely made
   the FT8 QSOs and left them out of their logs (WSJT-X QSOs that never
   reached the logger they made the Cabrillo file from, for example). The
   official 2026 run accepted all ten. The app used to reject them as not in
   log; it now treats a log with no QSO in a mode as not covering that mode,
   so the QSO is judged as if that station sent no log, and counts (KH6HAM
   33801 to 34485, WH6EY 150912 to 152640). Is that right, or should a
   station that sent a log be held to it, whatever it leaves out?

### Grids to states through QRZ.com (2026-12-09)

A grid sent in an HQP exchange (when the mode can't send a state, FT8 for
example) is turned into a state or province while the logs load, by
`LogProcessor.ConvertGridToEntity()`:

1. A Hawai'i grid becomes a district, as before (a fixed grid list and the
   Hawaii call list).
2. Otherwise the call is looked up on QRZ.com through the CallParser
   (`CallLookUp.LookUpQrz()`, the home call without /P, /7 or KH6/). A US
   record (DXCC 291, or 6 for Alaska) gives its state, a Canadian one (DXCC 1)
   its province.
3. When QRZ.com has no record (LookUpQrz returns null, so the analyzer can
   tell), or the record has no state, the call sign prefix gives the country,
   as before: a DX station is DX, Canada may give its province, Alaska is AK.
4. A US or Canadian contact still without a state or province keeps the grid
   as its entity (`QSO.ContactLocationUnknown`): the QSO scores, but earns no
   multiplier (before, it could count as a DX country).

Then, at the start of the analysis and before any matching
(`HQPAnalyzer.SetEntityFromGrid()`), the entity is corrected from the other
station's own log when it sent one and the QSO is in it: that is what the
station actually sent, and it covers a station operating away from home,
where QRZ.com has its licensed state. With no such log, a contact without a
state takes the one most other logs have for that call. A QSO that logged a
grid is never marked as having the wrong entity, because the operator logged
a grid, not an entity.

A unique call (in no other log) that logged a grid and that QRZ.com has no
record of may be busted. It still scores, but is marked as a Review QSO
(`RejectReason.UniqueCallNotOnQrz`) and listed in `Review.rpt`, written with
the other reports at scoring.

If a lookup fails (no network, QRZ.com refuses), the prefix is used and the
log's Log status line says "QRZ.com lookup failed".

The two embedded files the old conversion used were removed:
`EmbedHQPGrids.csv` (546 grids and the states each covers) and
`EmbedULSCallData.txt` (about 837,000 US calls and their state from the FCC
ULS, from 2021). The unused code that built the ULS file went too. One thing
is lost: a grid entirely inside one state used to give that state even for a
call nobody else logged and that isn't on QRZ.com; now that QSO gets no
multiplier.

Tested 2026-12-09: the 2026 logs score exactly as before (no Hawai'i log
received a mainland grid; the 12 grids in them are Hawai'i grids sent to
KE8FT). A test copy with grids put into WH6EY's log, run without a QRZ.com
logon: K6GHA took CA from its own log, VA3PVK took ON from its prefix, JE1LFX
stayed DX, and a made-up call scored with no multiplier. The lookups that
need a QRZ.com logon still have to be tried in the app.

- The QRZ session key is not saved; it is requested at each run.
- The CallParser caches lookups (one per call per run). Throttling is added
  if QRZ needs it.
- To check: which fields (state) a QRZ XML lookup returns without an XML Data
  subscription. Without a state the prefix is used (step 3).

**Working on the CallParser:** it is its own repository,
`C:\Users\pbourget\source\repos\CallParser` (`CallParser.sln`, GitHub
W6OP/CallParser, branch `main`, renamed from `master` on 2026-12-09), worked on in its own Visual Studio and
Claude session. The analyzer doesn't reference that project: it uses a copy
of the DLL, `Support\CallParser.dll` (last updated July 2021). To use a new
version, build CallParser in Release, copy `CallParser.dll` over
`Support\CallParser.dll`, rebuild the analyzer, and commit the new DLL. The
CallParser repository has build files (`.vs`, `obj\Debug`) committed by
mistake that Visual Studio keeps changing; keep them out of commits. The
analyzer's history has a 2020 commit "Checkpoint. Removed all qrz.com
calls", which may hold the old QRZ logon and lookup code.

### QRZ.com logon (2026-12-09)

The HQP needs a QRZ.com logon (until 2026-12-10 the program needed one to
run, for any contest; see "When it is asked for" below). It uses the
new CallParser (`qrz-lookup` branch, version 2.0.4.0, copied to
`Support\CallParser.dll`), whose `QrzSession` logs on, logs on again by
itself when the session key expires, and caches lookups for the run.

- **When it is asked for** (`MainForm.EnsureQrzLogon()`, changed
  2026-12-10): the first time an HQP folder is opened, before the call
  lists. The CW Open never uses CallParser or QRZ.com, so a CW Open folder
  doesn't ask. If a logon is saved, the app logs on with it ("Logging on to
  QRZ.com", wait cursor). If none is saved, or QRZ.com doesn't accept it,
  the logon dialog opens, showing what went wrong. Cancelling leaves the
  HQP logs not loaded ("Not loaded: the HQP needs a QRZ.com logon"); Reload
  or the QRZ.com button in Tools tries again. Once logged on, it isn't asked
  again for the rest of the run. (Before 2026-12-10 the logon was made when
  the window opened, and cancelling offered to close the program.)
- **The logon dialog** (`QrzLogonForm`, built in code, no designer file):
  user name, password, and "Remember on this computer (Windows Credential
  Manager)", checked by default. It closes only when QRZ.com accepts the
  logon. Errors are given plainly: wrong user name or password, QRZ.com
  can't be reached, account refused, too many requests.
- **Saved where:** Windows Credential Manager, as a generic credential named
  `W6OP.ContestLogAnalyzer:QRZ.com` (`QrzCredentialStore`), encrypted by
  Windows for the signed-in Windows user on this computer. It shows in
  Control Panel > Credential Manager > Windows Credentials, where it can be
  removed. Nothing goes into the settings file or any other file. Unchecking
  "Remember" and logging on removes the saved logon.
- **Changing the account:** the **QRZ.com** button in Tools (it shows the
  logged-on call, for example `QRZ.com: W6OP`) opens the same dialog.
  Cancelling keeps the current logon.
- **Logged on or not** (`MainForm.ShowQrzState`, 2026-12-19, 3.0.19):
  once QRZ.com accepts a logon the button turns light green (#DFF6DD) with a
  green border and text and a check mark, `✓ QRZ.com: W6OP`, and its
  tooltip names the account. Before that it is the plain white
  `QRZ.com logon…` button, whose tooltip says the HQP needs a logon. It
  stays green for the run, because the session logs on again by itself.
- **Session key:** kept in memory only, never saved, as planned.

### Call lookup (2026-12-19, 3.0.19)

**Call lookup…** in Tools, next to the QRZ.com button, opens the Call
sign lookup window (`CallLookupForm`, built in code), asked for by the user
after the Mac version's Callsign Lookup. Type a call (upper case as typed)
and press Enter; it is looked up with `QrzSession.LookUp` and shown as:

    KH6TU
    Grid: BL10rv
    DXCC: 110 · United States
    Location: Wailuku, HI, United States
    QRZ county: Maui
    Hawaii calls file: MAU

- **Country** is QRZ.com's, so KH6 and KL7 stations read United States
  (the user's choice: Hawaii is the United States). Lines QRZ.com leaves
  empty are left out.
- **Hawaii calls file** (grey) appears only when HQP logs have been opened,
  so the Hawaii call list is loaded, and it lists the call.
- **Logon:** the window uses `EnsureQrzLogon`, so it logs on with the saved
  logon or opens the logon dialog. While logs are loading or being checked
  it asks to wait, as the analysis uses the same session.
- **Errors:** "QRZ.com has no record for ZZ9ZZZ." for an unknown call,
  otherwise `QrzLogonForm.DescribeError`. A note says when QRZ.com gave
  limited information (no XML Data subscription).
- **Look:** Windows (Fluent) sizes: a 32 pixel text field (borderless
  TextBox in a white box whose bottom edge turns into a 2 pixel accent line
  with focus) and a 32 pixel Look up button, 14 pixel (10.5 point) Segoe
  UI text, 24 pixel padding. One window at a time; it stays open for more
  lookups until closed (Esc).

Tested 2026-12-19 in a test build: KH6TU (with HQP logs open, MAU from the
Hawaii call list), AA0FO (Grid EM29ne, 291 United States, KANSAS CITY, KS,
Wyandotte, as on the Mac) and ZZ9ZZZ (no record).

The HQP grid lookups themselves aren't changed yet: `CallLookUp` now has the
logged-on session (`new CallLookUp(PrefixFileParser, QrzSession)`), so
`CallLookUp.LookUpQrz(call)` can be used when the grid conversion is
replaced.

Tested: the Credential Manager code saves, reads, replaces and deletes a
test entry with made-up values. The dialog and a real QRZ.com logon still
need checking by the user.
