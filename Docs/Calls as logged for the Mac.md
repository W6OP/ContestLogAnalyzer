# Calls as logged: a specification for the Mac version

This describes what the Windows Contest Log Analyzer (3.0.17 and later;
3.0.18 changed nothing in it) does when the **Calls as logged** button is
clicked, closely enough to reproduce it or to check the Mac version against
it. Until 3.0.14 it was called the **Pre-analysis report**; the name was
misleading, because it can be made before or after analysis and it reports
what was logged, not what the analysis found. Use the new names below.

The Mac already has a Calls as logged view, and Windows 3.0.16 copied its
layout; both count 1,861 calls in the 2026 HQP logs.

**What to change on the Mac to match Windows 3.0.17:**

1. Add a **Logs** column to the list: for each value, the calls of the logs
   that logged it (see "The tab").
2. Add the check box **Only calls with more than one location** (CW Open:
   **name**), the location variation report: ticked, it lists only the calls
   with more than one value (2026 HQP: 22 calls).
3. Make **Export spreadsheet** write the calls listed, after the search and
   the check box, instead of every call. With the box ticked, suggest a name
   ending in " - more than one location" (CW Open: " - more than one name").
4. Add column E, **Logs**, to the Counts sheet (see "Sheet 2").
5. Settle the "excluded contacts" wording (check 1 at the end).

"Checks for the Mac" at the end lists what to compare once it's done.
"How Windows reads the log files" (3.0.18) and "QRZ.com logon and Call
lookup" (3.0.19) at the end describe later Windows changes that aren't part
of Calls as logged.

Code on Windows: `PrintManager.CollectCallsAsLogged()` and
`WriteCallsAsLogged()` in PrintEngine, and the Calls as logged region of
`MainForm.cs` (started from `ButtonCallsAsLogged_Click`).

## What it is for

It answers one question about every call in the logs: **what did the other
stations log for it?** For each call it lists the different values the other
stations copied: the location (district, state, province or DX) in the HQP,
the operator name in the CW Open. It also says how many times each value was
copied. The contest manager reads it to spot problems by eye:

- a call worked only once or twice may be a busted call;
- a value copied once when everyone else copied another is probably a copying
  error (in 2026, AH6WP was logged as KON 14 times, HI 5 times and HIL 3
  times);
- a call with two values copied many times each may be a station that moved,
  or a call used by two stations (W1AW/KH6 from LHN and from MAU in 2026).

It doesn't change any QSO, score or report. It only reads the logs.

## When it can run

- The button (in Tools) is enabled once logs are loaded, and stays enabled
  after analysis and scoring. It is disabled while the logs are cleared or
  reloaded, and does nothing while another job is running.
- **Before analysis** it covers the logs that are included (the Include check
  box on Log status). **After analysis** it covers the logs that were
  analyzed.
- Check logs are included: they are loaded logs like any other.
- It runs in the background. The status line says "Listing the calls as
  logged" while it runs, then "Calls as logged lists <N> calls", or
  "Calls as logged failed. <message>".
- When it finishes it opens the **Calls as logged** tab (see "The tab"
  below). Clicking the button again refreshes the list; clearing or
  reloading the logs closes the tab.

## What it reads

Every QSO line in every covered log, whatever its status: valid, rejected,
dupe and X-QSO lines are all counted. For each QSO it takes two values:

- **Call:** the contact call (column 9 of the Cabrillo QSO line) as the
  analyzer stores it, **without the part before or after a "/"**. W1AW/KH6,
  KH6/W1AW, W1AW/7 and W1AW are all counted as W1AW. /P, /M, /QRP and similar
  are dropped as well.
- **Value:**
  - HQP: the location logged for the other station (column 11), after the
    changes the analyzer makes when it reads the line. An Ohio or Kansas
    county code becomes OH or KS. A grid square becomes a Hawai'i district, or
    a state or province (looked up on QRZ.com); a grid with no state found
    stays as the grid.
  - CW Open: the name logged for the other station, as logged.
  - A missing value is listed as an empty cell.

## The tab

Windows (since 3.0.16) shows the list in a tab before
anything is written, as the Mac already does:

- A heading, **Calls as logged**, and a line under it: "The locations (CW
  Open: names) other stations logged for each call, and how many times.
  Every QSO counts, dupes and rejected QSOs included."
- A search box ("Search calls or values") and an **Export spreadsheet**
  button beside it.
- A line "<shown> of <all> calls", e.g. "1,861 of 1,861 calls", and on the
  same line, at the right, a check box **Only calls with more than one
  location** (CW Open: **name**), unticked when the tab opens.
- The list, one row per call, sorted by call, with four columns:
  - **Call**;
  - **Total**: how many QSOs have the call;
  - **Locations** (CW Open: **Names**): each value with its count, in
    first-met order, separated by commas, e.g. `KON (14), HI (5), VOL (1),
    HIL (3), KOH (1), WHN (1)`. An empty value shows as `(blank)`;
  - **Logs**: for each value, in the same order, the value, a colon and the
    calls of the logs that logged it, sorted and separated by commas; the
    values are separated by semicolons, e.g. `KON: AA0FO, AA6MU, AA7V, ...;
    HI: JE1LFX, K6GHA, VE3CWU, W0PI, W6IA; VOL: K4GM; ...`. A log that
    logged the call with two values is under both (K6GHA: HI and HIL).
- The search keeps the calls whose call or any value contains the text,
  ignoring case, as you type.
- **The check box is the location variation report** (Windows
  3.0.17): ticked, it keeps only the calls with more than one value, so the
  stations that moved, were miscopied or share a call. 2026 HQP: 22 of 1,861
  calls (AH6WP is one); CW Open Session 3: 128 of 785. It works with the
  search: both filters apply.
- **Export spreadsheet** asks where to save, starting in the Report folder
  with the name below, and writes **the calls listed**, after the search and
  the check box. With the check box ticked the suggested name ends in
  " - more than one location" (CW Open: " - more than one name"), e.g.
  `Calls as logged - more than one location.xlsx`. The button is disabled
  when the list is empty. The status line then says "Calls as logged is in
  <file>".

## What Export spreadsheet writes

One Excel workbook (.xlsx), usually in the **Report** folder of the contest's
output folder, with the name below. Any existing file with the same name is
replaced.

- HQP: `Calls as logged.xlsx`
- CW Open: `Calls as logged <session>.xlsx`, for example
  `Calls as logged 3.xlsx`.

The workbook has two sheets. Row 1 of each sheet is the column headings; the
data starts on row 2. Text is stored as text and counts as numbers.

### Sheet 1: every distinct pair

Sheet name: **Every call and location** (HQP) or **Every call and name**
(CW Open).

| Column | Heading | Content |
|---|---|---|
| A | Call Sign | the call |
| B | Location (HQP) or Operator Name (CW Open) | one value copied for it |

One row for each distinct (call, value) pair, sorted by call. Pairs with the
same call keep the order in which they were first met when reading the logs
(logs in load order, QSOs in file order).

### Sheet 2: the counts

Sheet name: **Counts**.

| Column | Heading | Content |
|---|---|---|
| A | Call Sign | the call, on the first row of each call only |
| B | Total | how many QSOs, in all covered logs, have this call; first row of each call only |
| C | Location (HQP) or Operator Name (CW Open) | one value copied for it |
| D | Count | how many of those QSOs have this value |
| E | Logs | the calls of the logs that logged this value, sorted, separated by ", " |

The rows are in the same order as sheet 1, one per pair. For each call, the
Counts add up to the Total. The cells in A and B are left empty on the second
and later rows of a call, so each call reads as a block.

Example from the 2026 HQP logs (Windows 3.0.16: 1,861 calls, 1,896 pairs):

| Call Sign | Total | Location | Count | Logs |
|---|---:|---|---:|---|
| AH6WP | 25 | KON | 14 | AA0FO, AA6MU, AA7V, K2DFC, K6ICS, KE0TT, N6MU, N6TQ, N7EPD, N7IR, NN3E, VE3WG, WA9LEY, ZL3P |
| | | HI | 5 | JE1LFX, K6GHA, VE3CWU, W0PI, W6IA |
| | | VOL | 1 | K4GM |
| | | HIL | 3 | K6GHA, KY7M |
| | | KOH | 1 | N8II |
| | | WHN | 1 | W0ZB |
| AH7RF | 219 | KOH | 219 | (every log that worked AH7RF) |

The values within a call are in first-met order, not sorted, so their order
depends on the order the logs were loaded. The 2026 CW Open Session 3 logs
give 984 pairs (for example 7L2VPL: Total 6, HIDE 5, JIDE 1).

## Fixes to keep (Windows)

- The first pair in sort order must appear: an early version wrote the
  headings over row 1's data, so the first call never showed (fixed
  2026-12-08).
- The HQP value is the location logged for the other station. Before 3.0.4
  the column was empty.
- Count every QSO in one pass, with a dictionary keyed by call and by (call,
  value); don't search all QSOs again for each pair.

## Checks for the Mac

Compare the Mac's view and export with Windows 3.0.17 on the same logs:

1. **Which logs count.** The Mac's subtitle says "including duplicate and
   excluded contacts". On Windows, dupe and rejected QSOs are counted, but
   before analysis only the **included** logs are read (a log unticked on
   Log status is left out). If "excluded" on the Mac means QSOs from
   unticked logs, change the Mac to leave those logs out; if it means
   rejected QSOs, the wording should say "rejected".
2. **The call.** Drop the part before or after a "/": W1AW/KH6, KH6/W1AW,
   W1AW/7 and W1AW all count as W1AW (2026 HQP: 1,861 calls).
3. **The HQP value.** County codes become OH or KS, and grids become a
   district, state or province, before counting.
4. **Order.** Calls sorted by call; values in first-met order (logs in load
   order, QSOs in file order), not sorted by count.
5. **Totals.** For each call, the counts add up to the Total. Spot checks
   from 2026 HQP: AH6WP 25 (KON 14, HI 5, VOL 1, HIL 3, KOH 1, WHN 1); AH7RF
   219 (KOH 219).
6. **Search.** Matches the call or any value, ignoring case, as you type;
   the count line shows "<shown> of <all> calls".
7. **Export.** Writes the calls listed (search and check box), with the
   file name, the two sheet names (Every call and location / name, Counts)
   and the column headings above, Logs included, starting in the Report
   folder.
8. **Location variation.** With the check box ticked the 2026 HQP list has
   22 calls; AH6WP's Logs cell is the one in the example above.

## How Windows reads the log files (3.0.18)

Not part of Calls as logged, but worth matching on the Mac. Until 3.0.17,
Windows copied every log into a **Working** folder when the logs were
loaded and read the copy. 3.0.18 removed the Working folder:

- **Read, never write.** Each log is read from its corrected copy when there
  is one (the Corrected folder in the contest's output folder, written by
  the log editor), otherwise from the original in the log folder. Nothing
  is ever written to the log folder.
- **A log that can't be read** is **copied** (never moved) to the Inspect
  folder, with `<log>.txt` giving the reason. The original stays where it
  is.
- **Open logs** shows the same file that was loaded.
- **The output folders** Inspect, Report, Review and Score are emptied
  each time logs are loaded; Corrected is kept. A Working folder left by an
  earlier version is no longer used.
- **Scores.** Every score and report is the same as with the Working folder.

If the Mac copies logs to a working folder, it can stop doing so in the same
way. If it ever moves or edits a file in the log folder, it should change to
copying, so the original logs are never changed.

## QRZ.com logon and Call lookup (3.0.19)

Not part of Calls as logged either. Windows 3.0.19 added two things the Mac
partly has already.

**What to change on the Mac to match Windows 3.0.19:**

1. **Country in Callsign Lookup.** Show the country QRZ.com gives, not the
   DXCC entity name. KH6TU on the Mac reads "DXCC: 110 · Hawaii" and
   "Location: Wailuku, HI, Hawaii"; it should read "DXCC: 110 · United
   States" and "Location: Wailuku, HI, United States". The user decided
   this: Hawaii is the United States. The DXCC number stays 110.
2. **Show the QRZ.com logon.** If the Mac doesn't already, show whether it is
   logged on to QRZ.com where the logon is changed. On Windows the QRZ.com
   button turns light green with a green border and text, a check mark and
   the call (`✓ QRZ.com: W6OP`) once QRZ.com accepts the logon; before that
   it reads `QRZ.com logon…`. It stays green for the run, because the
   session logs on again by itself when its key expires.

**Call lookup on Windows** (a Call lookup… button in Tools, next to the
QRZ.com button) copies the Mac's Callsign Lookup:

- Type a call (upper case as typed) and press Enter or click Look up.
- The result, one line each, leaving out what QRZ.com leaves empty:

      KH6TU
      Grid: BL10rv
      DXCC: 110 · United States
      Location: Wailuku, HI, United States
      QRZ county: Maui
      Hawaii calls file: MAU

  Location is city, state and country, joined with ", ".
- **Hawaii calls file** (grey) appears only when HQP logs are open, so the
  Hawaii call list is loaded, and it lists the call. AA0FO has no such line.
- **Not logged on:** it logs on with the saved logon, or asks for one.
- **While logs load or are checked** it asks to wait, as the analysis uses
  the same QRZ.com session.
- **Unknown call:** "QRZ.com has no record for ZZ9ZZZ."
- **Limited data:** without a QRZ.com XML Data subscription it adds a note
  that the grid and county need one.

Checks for the Mac (2026 HQP logs open, logged on):

1. KH6TU: Grid BL10rv, DXCC 110 · United States, Wailuku, HI, United
   States, QRZ county Maui, Hawaii calls file MAU.
2. AA0FO: Grid EM29ne, DXCC 291 · United States, KANSAS CITY, KS, United
   States, QRZ county Wyandotte, no Hawaii calls file line (this already
   matches).
3. ZZ9ZZZ: no record.

Code on Windows: `CallLookupForm.cs`, and `ShowQrzState` and
`ButtonCallLookup_Click` in `MainForm.cs`.

## CW Open: the operator name (decided 2026-12-20)

Not part of Calls as logged. The contest manager decided on 2026-12-20 how
the CW Open treats the operator name. Windows works this way already, and
nothing needs to change on the Mac if it matches 3.0.19:

1. **A log with no `NAME:` line** (missing, empty, NONE, UNKNOWN or
   [BLANK]) **is only noted**, as in the HQP: the Log status note reads
   `No operator name (NAME:) in the header`, and the log is not held or
   copied to Review. (For a few hours on 2026-12-20 Windows made such a CW
   Open log need review; that was dropped and never released.)
2. **The sent name doesn't have to match `NAME:`.** `NAME:` is usually the
   full name and QSOs send one word, often a nickname (MICHAEL FALK sends
   MIKE). Don't compare them.
3. **The sent name must not change during the session** (the name sent on
   the first QSO, on every QSO, X-QSOs included). A log that breaks this
   needs review.

Check for the Mac (2026 CW Open Session 3, 282 logs): 1 log needs review,
AA3B, whose sent name changes (BUD, and one QSO sent `BUDNT4QX`). Seven
logs show the missing-name note: DL5AXX, G0MFR, G4BFG, K8GB, KM4JEG, N4HAI
and W0ABE.

## CW Open: a QSO with an exact match isn't taken by a looser search (after 3.0.20)

Not part of Calls as logged. A bug found on 2026-12-20 that the Mac may share.

When a station logs the same contact twice (K5ZD logged N3RD on 40 m at 2309,
received 387, and at 2313, received 394) and the other station logs it once
(N3RD at 2313, sent 394, copied right), the QSO with no exact match (K5ZD
2309) went on to the search without serial numbers. That search found N3RD's
2313 QSO, which already matches K5ZD's 2313 QSO exactly, and rejected it as
"69 --> 55".

**What to change on the Mac to match Windows:** in the looser CW Open
searches (without serial numbers, names, band or time), leave out any QSO
in the other log that exactly matches (calls, names, both serial numbers,
band, within 10 minutes) another of the searching log's QSOs with that
station.

Check for the Mac (2026 CW Open Session 3): six logs go up and none down.
N3RD 442 → 443 QSOs, NJ3K 218 → 219 QSOs and 183 → 184 multipliers, VE3CT
107 → 108, K6LL 359 → 360, K3AJ 77 → 79 QSOs and 72 → 74 multipliers,
NM2A 171 → 172. Dupes listed go from 106 to 112.

Code on Windows: `CWOpenAnalyzer.NotExactlyMatchedElsewhere`, called from
`LogAnalyzer.FullParameterSearch`.
