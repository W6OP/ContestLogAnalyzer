using iText.IO.Font;
using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using W6OP.ContestLogAnalyzer;

namespace W6OP.PrintEngine
{
    public class PDFGenerator
    {
        private string ContestDescription { get; set; }
        public string ScoreFolder { get; set; }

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
        /// 
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintCWOpenPdfScoreSheet(List<ContestLog> contestLogs)
        {
            string reportFileName = null;
            string fileName = null;
            string session = null;
            string year = ContestYear.ToString();
            string message = null;
            ContestLog contestlog;
            string assisted = null;
            List<QSO> validQsoList;

            // sort ascending by score
            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            session = contestLogs[0].Session.ToString();
            message = year + Message + session;
            fileName = year + ContestDescription + session + ".pdf";
            reportFileName = Path.Combine(ScoreFolder, fileName);

            if (File.Exists(reportFileName))
            {
                File.Delete(reportFileName);
            }

            Document document = new Document(new PdfDocument(new PdfWriter(reportFileName)));

            Paragraph header = new Paragraph(message)
                .SetFont(PdfFontFactory.CreateFont(StandardFonts.HELVETICA))
                .SetFontSize(14)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetBackgroundColor(ColorConstants.LIGHT_GRAY);

            document.Add(header);

            Table table = new Table(UnitValue.CreatePercentArray(9)).UseAllAvailableWidth();

            table.AddHeaderCell("Call");
            table.AddHeaderCell("Operator");
            table.AddHeaderCell("Station");
            table.AddHeaderCell("Name");
            table.AddHeaderCell("QSOs");
            table.AddHeaderCell("Mults");
            table.AddHeaderCell("Score");
            table.AddHeaderCell("Power");
            table.AddHeaderCell("Assisted");

            for (int i = 0; i < contestLogs.Count; i++)
            {
                contestlog = contestLogs[i];
                assisted = "N";

                if (contestlog.LogHeader.Assisted == CategoryAssisted.Assisted)
                {
                    assisted = "Y";
                }

                if (contestlog != null)
                {
                    // only look at valid QSOs
                    validQsoList = contestlog.QSOCollection.Where(q => q.Status == QSOStatus.ValidQSO || q.Status == QSOStatus.ReviewQSO).ToList();
                    table.AddCell(contestlog.LogOwner).SetFontSize(10);
                    table.AddCell(contestlog.Operator).SetFontSize(10);
                    table.AddCell(contestlog.Station).SetFontSize(10);
                    table.AddCell(contestlog.OperatorName).SetFontSize(10);
                    table.AddCell(validQsoList.Count.ToString()).SetFontSize(10);
                    table.AddCell(contestlog.CWOpenTotalMultipliers.ToString()).SetFontSize(10);
                    table.AddCell(contestlog.ActualScore.ToString()).SetFontSize(10);
                    table.AddCell(contestlog.LogHeader.Power.ToString()).SetFontSize(10);
                    table.AddCell(assisted).SetFontSize(10);
                }
            }

            document.Add(table);

            document.Close();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintHQPPdfScoreSheet(List<ContestLog> contestLogs)
        {
            string reportFileName = null;
            string fileName = null;
            string session = null;
            string year = ContestYear.ToString();
            string message = null;
            int columnFontSize = 9;
            ContestLog contestlog;
            List<QSO> validQsoList;

            // sort ascending by score
            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            message = year + Message;
            session = contestLogs[0].Session.ToString();
            fileName = year + ContestDescription + ".pdf"; // later convert to PDF
            reportFileName = Path.Combine(ScoreFolder, fileName);

            if (File.Exists(reportFileName))
            {
                File.Delete(reportFileName);
            }

            Document document = new Document(new PdfDocument(new PdfWriter(reportFileName)));

            Paragraph header = new Paragraph(message)
               .SetFont(PdfFontFactory.CreateFont(StandardFonts.HELVETICA))
               .SetFontSize(columnFontSize)
               .SetTextAlignment(TextAlignment.CENTER)
               .SetBackgroundColor(ColorConstants.LIGHT_GRAY);
            
            document.Add(header);

            Table table = new Table(UnitValue.CreatePercentArray(9)).UseAllAvailableWidth();

            table.AddHeaderCell("Call");
            table.AddHeaderCell("Operator");
            table.AddHeaderCell("Station");
            table.AddHeaderCell("Entity");
            table.AddHeaderCell("QSOs");
            table.AddHeaderCell("Mults");
            table.AddHeaderCell("Points");
            table.AddHeaderCell("Score");
            table.AddHeaderCell("Category");

            for (int i = 0; i < contestLogs.Count; i++)
            {
                contestlog = contestLogs[i];
                if (contestlog != null)
                {
                    // only look at valid QSOs
                    validQsoList = contestlog.QSOCollection.Where(q => q.Status == QSOStatus.ValidQSO || q.Status == QSOStatus.ReviewQSO).ToList();
                    table.AddCell(contestlog.LogOwner).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.Operator).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.Station).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.QSOCollection[0].OperatorEntity).SetFontSize(columnFontSize);
                    table.AddCell(validQsoList.Count.ToString()).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.HQPTotalMultipliers.ToString()).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.TotalPoints.ToString()).SetFontSize(columnFontSize);
                    table.AddCell(contestlog.ActualScore.ToString()).SetFontSize(columnFontSize);

                    string operatorCategory = Utility.GetDescription(contestlog.LogHeader.OperatorCategory);
                    string operatorPower = Utility.GetDescription(contestlog.LogHeader.Power);
                    table.AddCell(operatorCategory + " " + operatorPower).SetFontSize(columnFontSize);
                }
            }

            document.Add(table);

            document.Close();
        }

    } // end class
}
