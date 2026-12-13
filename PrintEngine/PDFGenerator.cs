using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using W6OP.ContestLogAnalyzer;

namespace W6OP.PrintEngine
{
    /// <summary>
    /// Writes the PDF score sheets with PDFsharp and MigraDoc. They are pinned at
    /// 6.2.4, the last MIT version: 6.5.0 and later are AGPL. Don't update them.
    /// </summary>
    public class PDFGenerator
    {
        private string ContestDescription { get; set; }
        public string ScoreFolder { get; set; }
        /// <summary>
        /// Printed at the foot of every page with the page number, for example
        /// "W6OP Contest Log Analyzer 3.0.7.0, scored 2026-12-13 11:39", so a
        /// score sheet that is passed around shows which build made it.
        /// </summary>
        public string FooterText { get; set; }

        private string Message { get; set; }

        private ContestName ActiveContest { get; set; }
        private int ContestYear { get; set; }

        public PDFGenerator(ContestName contestName, int contestYear)
        {
            ActiveContest = contestName;
            ContestYear = contestYear;

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    ContestDescription = " CWO Box Scores Session ";
                    Message = " CW Open Session ";
                    break;
                case ContestName.HQP:
                    ContestDescription = " Hawaii QSO Party ";
                    Message = " Hawaii QSO Party ";
                    break;
            }
        }

        /// <summary>
        /// The CW Open score sheet: one row per log, highest score first.
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintCWOpenPdfScoreSheet(List<ContestLog> contestLogs)
        {
            string year = ContestYear.ToString();

            // sort descending by score
            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            string session = contestLogs[0].Session.ToString();
            string title = year + Message + session;
            string fileName = year + ContestDescription + session + ".pdf";

            string[] headings = { "Call", "Operator", "Station", "Name", "QSOs", "Mults", "Score", "Power", "Assisted" };

            var rows = new List<string[]>();
            foreach (ContestLog contestlog in contestLogs.Where(c => c != null))
            {
                // only count valid QSOs
                int validQsos = contestlog.QSOCollection.Count(q => q.CountsForScore);
                string assisted = contestlog.LogHeader.Assisted == CategoryAssisted.Assisted ? "Y" : "N";

                rows.Add(new[]
                {
                    contestlog.LogOwner,
                    contestlog.Operator,
                    contestlog.Station,
                    contestlog.OperatorName,
                    validQsos.ToString(),
                    contestlog.CWOpenTotalMultipliers.ToString(),
                    contestlog.ActualScore.ToString(),
                    contestlog.LogHeader.Power.ToString(),
                    assisted
                });
            }

            WriteScoreSheet(Path.Combine(ScoreFolder, fileName), title, 14, 10, headings, rows);
        }

        /// <summary>
        /// The HQP score sheet: one row per log, highest score first.
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintHQPPdfScoreSheet(List<ContestLog> contestLogs)
        {
            string year = ContestYear.ToString();
            const double fontSize = 9;

            // sort descending by score
            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            string title = year + Message;
            string fileName = year + ContestDescription + ".pdf";

            string[] headings = { "Call", "Operator", "Station", "Entity", "QSOs", "Mults", "Points", "Score", "Category" };

            var rows = new List<string[]>();
            foreach (ContestLog contestlog in contestLogs.Where(c => c != null))
            {
                // only count valid QSOs
                int validQsos = contestlog.QSOCollection.Count(q => q.CountsForScore);
                string operatorCategory = Utility.GetDescription(contestlog.LogHeader.OperatorCategory);
                string operatorPower = Utility.GetDescription(contestlog.LogHeader.Power);

                rows.Add(new[]
                {
                    contestlog.LogOwner,
                    contestlog.Operator,
                    contestlog.Station,
                    contestlog.QSOCollection[0].OperatorEntity,
                    validQsos.ToString(),
                    contestlog.HQPTotalMultipliers.ToString(),
                    contestlog.TotalPoints.ToString(),
                    contestlog.ActualScore.ToString(),
                    operatorCategory + " " + operatorPower
                });
            }

            WriteScoreSheet(Path.Combine(ScoreFolder, fileName), title, fontSize, fontSize, headings, rows);
        }

        /// <summary>
        /// Writes a score sheet: a title on a grey band, then a table with equal
        /// columns across the page, its heading row repeated on every page.
        /// </summary>
        private void WriteScoreSheet(string path, string title, double titleSize, double cellSize,
            string[] headings, List<string[]> rows)
        {
            const double margin = 36;   // half an inch, in points

            var document = new Document();
            document.Info.Title = title.Trim();
            document.Styles[StyleNames.Normal].Font.Name = "Arial";

            Section section = document.AddSection();
            section.PageSetup = document.DefaultPageSetup.Clone();
            section.PageSetup.PageFormat = PageFormat.A4;
            section.PageSetup.TopMargin = Unit.FromPoint(margin);
            section.PageSetup.BottomMargin = Unit.FromPoint(margin);
            section.PageSetup.LeftMargin = Unit.FromPoint(margin);
            section.PageSetup.RightMargin = Unit.FromPoint(margin);

            // the build and time on the left, the page number on the right
            Paragraph footer = section.Footers.Primary.AddParagraph();
            footer.Format.Font.Size = 7;
            footer.Format.Font.Color = Color.FromRgb(96, 96, 96);
            footer.Format.TabStops.AddTabStop(Unit.FromPoint(595.28 - 2 * margin), TabAlignment.Right);
            footer.AddText(FooterText ?? "");
            footer.AddTab();
            footer.AddText("Page ");
            footer.AddPageField();
            footer.AddText(" of ");
            footer.AddNumPagesField();
            section.PageSetup.FooterDistance = Unit.FromPoint(18);

            Paragraph header = section.AddParagraph(title);
            header.Format.Alignment = ParagraphAlignment.Center;
            header.Format.Font.Size = titleSize;
            header.Format.Shading.Color = Color.FromRgb(192, 192, 192);
            header.Format.SpaceAfter = Unit.FromPoint(6);

            Table table = section.AddTable();
            table.Borders.Width = 0.5;
            table.Borders.Color = Colors.Black;
            table.Format.Font.Size = cellSize;
            table.LeftPadding = Unit.FromPoint(2);
            table.RightPadding = Unit.FromPoint(2);
            table.TopPadding = Unit.FromPoint(1);
            table.BottomPadding = Unit.FromPoint(1);

            // A4 is 595.28 points wide
            double columnWidth = (595.28 - 2 * margin) / headings.Length;
            foreach (string heading in headings)
            {
                table.AddColumn(Unit.FromPoint(columnWidth));
            }

            AddRow(table, headings).HeadingFormat = true;
            foreach (string[] cells in rows)
            {
                AddRow(table, cells);
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var renderer = new PdfDocumentRenderer { Document = document };
            renderer.RenderDocument();
            renderer.PdfDocument.Save(path);
        }

        private static Row AddRow(Table table, string[] cells)
        {
            Row row = table.AddRow();
            for (int i = 0; i < cells.Length; i++)
            {
                row.Cells[i].AddParagraph(cells[i] ?? "");
            }
            return row;
        }

    } // end class
}
