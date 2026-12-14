# ScoreBench

A test harness for scoring changes. It is not part of the app or the installer, and
no project in the solution builds it.

It loads a folder of logs the way the app does, analyzes and scores them, writes the
reject and review reports and the CSV and PDF score sheets, and writes a dump file
with every log's score, a hash of every report file and every property of every QSO.
Run it with the build before a change and the build after, and compare the two dumps
to see exactly which scores and reports moved.

## Never run it against the original logs

Copy the logs to a scratch folder first, and point the work folder somewhere else.
The harness deletes and recreates the `Inspect`, `Working`, `Report`, `Review` and
`Score` folders inside the work folder.

## Build

1. Build the app in Release (`ContestLogAnalyzer\ContestLogAnalyzer.csproj`).
2. Copy all of `ContestLogAnalyzer\bin\Release` to an empty folder, and copy
   `ScoreBench.cs` into it. (Compile in that folder: csc mishandles some paths.)
3. In that folder, copy `ContestLogAnalyzer.exe.config` to `ScoreBench.exe.config`.
   The harness needs the app's binding redirects; without them it stops with
   "Could not load file or assembly 'Microsoft.Bcl.AsyncInterfaces'".
4. In that folder, with Git Bash:

```
"/c/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe" -nologo -platform:x86 -out:ScoreBench.exe -r:ContestLogAnalyzer.exe -r:System.Windows.Forms.dll -r:AnalysisEngine.dll -r:Cabrillo.dll -r:LogAnalyzerCommon.dll -r:ScoreEngine.dll -r:PrintEngine.dll -r:CallParser.dll -r:DocumentFormat.OpenXml.dll -r:DocumentFormat.OpenXml.Framework.dll "-r:C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8/Facades/netstandard.dll" -r:System.Security.dll ScoreBench.cs
```

The old `Framework\v4.0.30319\csc.exe` can't compile it (it doesn't know `?.`).

## Run

HQP (give the bad call list as a full path; `-` means no bad call list):

```
./ScoreBench.exe HQP <logCopy> <workFolder> <dump.txt> ContestLogAnalyzer.exe <logCopy>/2026BadGood.csv <logCopy>/2026_HiCalls.csv
```

Add `qrz` at the end to log on to QRZ.com with the logon saved by the app (read
through the app's `QrzCredentialStore`; it is never printed), and optionally a
comma-separated list of calls to look up and print.

CW Open (Session 3):

```
./ScoreBench.exe CW_OPEN <logCopy> <workFolder> <dump.txt> ContestLogAnalyzer.exe
```

With `RUNINFO=1` set, it also writes `Run info.txt` in the work folder through the
app's `MainForm.WriteRunInfo`, with the first three log files marked as corrected,
left out and unusable so those lines are exercised.

The contest year (2026) and the CW Open session (3) are fixed in the source.

## Compare two runs

```
norm() { grep -v -E 'FILE.*\.pdf|  ms|analysis [0-9]+ ms' "$1"; }
diff <(norm before.txt) <(norm after.txt)
```

- `SCORE <call> ActualScore=…` lines give each log's score.
- `FILE` lines give each report's size and hash, so a changed report shows up.
  PDFs are listed without a hash, because their bytes change on every run;
  read their text with `pdftotext -layout file.pdf -`.
- A new property on `QSO` adds a column to every QSO line, so compare such builds
  by the `SCORE` and `FILE` lines.
