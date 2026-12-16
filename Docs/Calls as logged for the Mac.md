# Calls as logged: a specification for the Mac version

This describes what the Windows Contest Log Analyzer does when the **Calls as
logged** button is clicked, closely enough to reproduce it. Until 3.0.14 it
was called the **Pre-analysis report**; the name was misleading, because it
can be made before or after analysis and it reports what was logged, not what
the analysis found. Use the new names below.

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

Windows (since 2026-12-16, after 3.0.15) shows the list in a tab before
anything is written, as the Mac already does:

- A heading, **Calls as logged**, and a line under it: "The locations (CW
  Open: names) other stations logged for each call, and how many times.
  Every QSO counts, dupes and rejected QSOs included."
- A search box ("Search calls or values") and an **Export spreadsheet**
  button beside it.
- A line "<shown> of <all> calls", e.g. "1,861 of 1,861 calls".
- The list, one row per call, sorted by call, with three columns:
  - **Call**;
  - **Total**: how many QSOs have the call;
  - **Locations** (CW Open: **Names**): each value with its count, in
    first-met order, separated by commas, e.g. `KON (14), HI (5), VOL (1),
    HIL (3), KOH (1), WHN (1)`. An empty value shows as `(blank)`.
- The search keeps the calls whose call or any value contains the text,
  ignoring case, as you type. It filters the list only.
- **Export spreadsheet** asks where to save, starting in the Report folder
  with the name below, and writes **every** call, whatever the search. The
  status line then says "Calls as logged is in <file>".

## What Export spreadsheet writes

One Excel workbook (.xlsx), usually in the **Report** folder of the contest's
output folder, with the name below. Any existing
file with the same name is replaced.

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

The rows are in the same order as sheet 1, one per pair. For each call, the
Counts add up to the Total. The cells in A and B are left empty on the second
and later rows of a call, so each call reads as a block.

Example from the 2026 HQP logs (Windows 3.0.14, 1,896 pairs):

| Call Sign | Total | Location | Count |
|---|---:|---|---:|
| AH6WP | 25 | KON | 14 |
| | | HI | 5 |
| | | VOL | 1 |
| | | HIL | 3 |
| | | KOH | 1 |
| | | WHN | 1 |
| AH7RF | 219 | KOH | 219 |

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
