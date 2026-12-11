# W6OP Contest Log Analyzer

A Windows app that checks and scores amateur radio contest logs in Cabrillo
format. It handles two contests:

- **CW Open**, run by CWops, one session at a time.
- **Hawaii QSO Party (HQP)**.

Drop a folder of logs on the window. The analyzer works out the contest, year
and session from the logs, checks each log, matches every QSO against the other
station's log, and scores the contest. It writes a score sheet (CSV and PDF)
and a report for each log of the QSOs it rejected and why.

## Download

Get the installer from the
[latest release](https://github.com/W6OP/ContestLogAnalyzer/releases/latest).
It needs Windows and .NET Framework 4.8, and it replaces any earlier version.

## Documents

In the [Docs](Docs) folder:

- **What's new in 3.0.docx**: what 3.0 adds over 2.x.
- **HQP log checking.docx**: every step the analyzer takes to check and score
  HQP logs, for review by the HQP manager.
- **CW Open log checking.docx**: the same for CW Open logs, including where the
  analyzer differs from the published rules.
- **ContestNotes.md**: working notes for whoever maintains the analyzer: design
  decisions, test results and open questions.

## Building

Open `ContestLogAnalyzer.sln` in Visual Studio 2026 with the .NET desktop
workload. NuGet restores the packages, including the WiX Toolset used by the
installer project.

- The app is `ContestLogAnalyzer`; the checks are in `AnalysisEngine`, scoring
  in `ScoreEngine`, the reports in `PrintEngine` and log reading in `Cabrillo`.
- Call sign lookups use `Support\CallParser.dll`, built from a separate
  project.
- A Release build of `ContestLogAnalyzerSetup` writes the installer to
  `Setup\ContestLogAnalyzerSetup.msi`. `Setup` and `Deploy` are build output
  and are not committed.
- The three Word documents are written by programs in `Docs\Generators`, and
  the app icon by `ContestLogAnalyzer\Icon\MakeIcon.cs`. Change those, not the
  output files. If PowerShell refuses to run their scripts, use
  `powershell -ExecutionPolicy Bypass -File <script>`.

How to make a release is in [ContestNotes.md](Docs/ContestNotes.md), under
"Releases".

## License

The source code is under the [MIT License](LICENSE). The app uses other
libraries under their own licenses, all of them permissive. The PDF score
sheets are written with PDFsharp and MigraDoc, pinned at 6.2.4: later versions
are under the AGPL, so don't update them.
