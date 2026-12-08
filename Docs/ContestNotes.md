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
   - opens the copy in the Review folder, corrects one or more entries, copies
     the corrected log into the input folder and clicks the **Reload** button
     (the circular arrow next to Load logs).
4. **Start log analysis**, then **Score contest logs**.

### Output folder (2026-12-08)

The contest manager chooses where results are saved. The app asks the first
time logs are loaded, and again if the saved folder no longer exists. The choice
is saved between runs. **Output folder** in Contest details shows it; click it to
change it. Changing it while logs are loaded loads them again, so analysis and
scoring must be run again.

Results go to `<output folder>\<CONTEST>_<Year>`, with a `<Session>` folder
below that for CW Open, for example `D:\Contests\CW_OPEN_2026\Session 3`.
Before 3.0 they went to `Documents\W6OP\LogAnalyser\<CONTEST>_<Year>`; results
already there are not moved.

The Working, Inspect, Report, Review and Score folders in that folder are
deleted and recreated every time logs are loaded, so corrected logs belong in
the input folder, not in those folders.

## CW Open

### Sent name must not change during a session (2026-12-07)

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
  manager unchecks it, or corrects it and reloads.

Code: `LogProcessor.CheckSentNameConsistency()` (AnalysisEngine),
`ContestLog.NeedsReview` (Cabrillo), `MainForm.SentNameNote()` and
`MainForm.CopyLogToReviewFolder()`.
