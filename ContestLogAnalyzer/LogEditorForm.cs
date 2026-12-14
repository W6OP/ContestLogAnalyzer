using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Shows a log so the contest manager can correct it. "Save and check" writes
    /// the text to the file the caller gives and closes with OK; the caller then
    /// checks the log again. Cancel, Esc or closing the window leaves the file as
    /// it was (after asking, when there are changes).
    ///
    /// Made with no file to save to, it only shows the log: the text can't be
    /// changed, there is no Save, and Close (or Esc) closes it. Compare logs opens
    /// logs this way, without a dialog, so two can be open side by side.
    ///
    /// The text keeps the file's encoding: UTF-8 when the file is valid UTF-8,
    /// otherwise the Windows code page, which older loggers write.
    ///
    /// Built in code, like QrzLogonForm. Sizes are given in 96 DPI pixels and
    /// converted with S() for the monitor the window opens on; fonts are in points.
    /// </summary>
    internal class LogEditorForm : Form
    {
        private static readonly Color AccentHover = ColorTranslator.FromHtml("#1975C5");
        private static readonly Color AccentPressed = ColorTranslator.FromHtml("#005BA9");

        private readonly string savePath;
        private readonly Encoding encoding;
        private readonly string originalText;
        private readonly IReadOnlyList<string> findFirst;
        // read only: no file to save to
        private readonly bool readOnly;
        private readonly string note;
        private readonly string findText;

        private readonly TextBox TextBoxLog = new TextBox();
        private readonly Label LabelPosition = new Label();
        private readonly Button ButtonSave = new Button();
        private readonly Button ButtonCancel = new Button();
        private readonly TextBox TextBoxFind = new TextBox();
        private readonly Button ButtonFindPrevious = new Button();
        private readonly Button ButtonFindNext = new Button();
        private readonly Label LabelFind = new Label();

        private bool saved;

        /// <param name="title">The window title, for example "Correct KE8FT.log".</param>
        /// <param name="readPath">The file to show.</param>
        /// <param name="savePath">The file "Save and check" writes; its folder is created if needed.</param>
        /// <param name="problems">What is wrong with the log, shown above the text, or null.</param>
        /// <param name="findFirst">Text to look for at the start of a line; the first line found is selected.</param>
        public LogEditorForm(string title, string readPath, string savePath, string problems, IReadOnlyList<string> findFirst)
            : this(title, readPath, savePath, problems, findFirst, null, null)
        {
        }

        /// <summary>
        /// Show a log read only.
        /// </summary>
        /// <param name="title">The window title, for example "KH6KB.log".</param>
        /// <param name="readPath">The file to show.</param>
        /// <param name="note">Shown above the text: where the file is.</param>
        /// <param name="findText">Put in Find when the window opens, so its first match is selected, or null.</param>
        public static LogEditorForm ReadOnlyView(string title, string readPath, string note, string findText)
        {
            return new LogEditorForm(title, readPath, null, null, null, note, findText);
        }

        private LogEditorForm(string title, string readPath, string savePath, string problems, IReadOnlyList<string> findFirst, string note, string findText)
        {
            this.savePath = savePath;
            this.findFirst = findFirst ?? new string[0];
            readOnly = savePath == null;
            this.note = note;
            this.findText = findText;

            byte[] bytes = File.ReadAllBytes(readPath);
            encoding = DetectEncoding(bytes);
            // a TextBox needs CR LF line ends
            originalText = NormalizeLineEnds(encoding.GetString(StripPreamble(bytes, encoding)));

            SuspendLayout();

            Text = title;
            Icon = Program.AppIcon;
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.CardBack;
            KeyPreview = true;
            Size = new Size(S(960), S(680));
            MinimumSize = new Size(S(560), S(360));

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            root.Controls.Add(BuildHeader(title, problems), 0, 0);
            root.Controls.Add(BuildFindBar(), 0, 1);
            root.Controls.Add(BuildEditor(), 0, 2);

            // a hairline between the text and the buttons
            root.Controls.Add(new Panel
            {
                BackColor = Theme.CardBorder,
                Dock = DockStyle.Fill,
                Height = Math.Max(1, S(1)),
                Margin = new Padding(0)
            }, 0, 3);

            root.Controls.Add(BuildButtons(), 0, 4);

            Controls.Add(root);

            CancelButton = ButtonCancel;

            ResumeLayout(true);
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        // the DPI the sizes are built for; see S()
        private int dpi;

        /// <summary>
        /// A length in 96 DPI pixels for the monitor the window is on.
        /// </summary>
        private int S(int logical)
        {
            if (dpi == 0)
            {
                // DeviceDpi still says 96 while the window is being built, so ask
                // Windows for the window's DPI (this creates the window handle)
                try
                {
                    dpi = (int)GetDpiForWindow(Handle);
                }
                catch (EntryPointNotFoundException)
                {
                    // before Windows 10 version 1607
                }

                if (dpi <= 0)
                {
                    using (Graphics graphics = CreateGraphics())
                    {
                        dpi = (int)graphics.DpiX;
                    }
                }
            }

            return (int)Math.Round(logical * dpi / 96f);
        }

        private Control BuildHeader(string title, string problems)
        {
            TableLayoutPanel header = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(S(20), S(16), S(20), S(10)),
                BackColor = Theme.CardBack
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            header.Controls.Add(new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 13F),
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, S(6)),
                Text = title
            });

            if (!string.IsNullOrWhiteSpace(problems))
            {
                header.Controls.Add(new WrapLabel
                {
                    Dock = DockStyle.Fill,
                    ForeColor = Theme.Error,
                    Margin = new Padding(0, 0, 0, S(6)),
                    Text = problems
                });
            }

            header.Controls.Add(new WrapLabel
            {
                Dock = DockStyle.Fill,
                ForeColor = Theme.TextSecondary,
                Margin = new Padding(0),
                Text = readOnly
                    ? (note ?? "Read only.")
                    : "Save and check saves the corrected copy in " + Path.GetDirectoryName(savePath)
                        + " and checks the log again. The original in the log folder is not changed."
            });

            return header;
        }

        /// <summary>
        /// Find: type a term, then Enter or Next for the next match and Shift+Enter
        /// or Previous for the one before. The search ignores case and wraps around.
        /// </summary>
        private Control BuildFindBar()
        {
            TableLayoutPanel bar = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                Margin = new Padding(S(20), 0, S(20), S(8)),
                Padding = new Padding(0),
                BackColor = Theme.CardBack
            };
            for (int i = 0; i < 4; i++)
            {
                bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            Label label = new Label
            {
                Anchor = AnchorStyles.Left,
                AutoSize = true,
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, S(8), 0),
                Text = "Find"
            };

            TextBoxFind.Anchor = AnchorStyles.Left;
            TextBoxFind.Width = S(240);
            TextBoxFind.Margin = new Padding(0, 0, S(8), 0);
            TextBoxFind.TextChanged += (sender, e) => Find(forward: true, fromSelectionStart: true);
            TextBoxFind.KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Find(forward: !e.Shift);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            StyleButton(ButtonFindPrevious, "Previous", primary: false);
            StyleButton(ButtonFindNext, "Next", primary: false);
            foreach (Button button in new[] { ButtonFindPrevious, ButtonFindNext })
            {
                button.Anchor = AnchorStyles.Left;
                button.MinimumSize = new Size(S(72), S(26));
                button.Margin = new Padding(0, 0, S(6), 0);
                button.Padding = new Padding(S(6), 0, S(6), 0);
            }
            ButtonFindPrevious.Click += (sender, e) => Find(forward: false);
            ButtonFindNext.Click += (sender, e) => Find(forward: true);

            LabelFind.Anchor = AnchorStyles.Left;
            LabelFind.AutoSize = true;
            LabelFind.ForeColor = Theme.TextSecondary;
            LabelFind.Margin = new Padding(S(4), 0, 0, 0);

            bar.Controls.Add(label, 0, 0);
            bar.Controls.Add(TextBoxFind, 1, 0);
            bar.Controls.Add(ButtonFindPrevious, 2, 0);
            bar.Controls.Add(ButtonFindNext, 3, 0);
            bar.Controls.Add(LabelFind, 4, 0);
            return bar;
        }

        /// <summary>
        /// Select the next (or previous) match of the find term, wrapping around the
        /// end of the log, and show which match it is.
        /// </summary>
        /// <param name="fromSelectionStart">Search from the start of the selection, so
        /// typing more of the term keeps the match it is on.</param>
        private void Find(bool forward, bool fromSelectionStart = false)
        {
            string term = TextBoxFind.Text;

            if (term.Length == 0)
            {
                LabelFind.Text = "";
                return;
            }

            string text = TextBoxLog.Text;
            List<int> matches = new List<int>();

            for (int at = text.IndexOf(term, StringComparison.OrdinalIgnoreCase); at >= 0;
                 at = at + 1 < text.Length ? text.IndexOf(term, at + 1, StringComparison.OrdinalIgnoreCase) : -1)
            {
                matches.Add(at);
            }

            if (matches.Count == 0)
            {
                LabelFind.ForeColor = Theme.Error;
                LabelFind.Text = "Not found";
                return;
            }

            int selection = TextBoxLog.SelectionStart;
            int index;

            if (forward)
            {
                // the first match after the current one, or at the selection when typing
                int from = fromSelectionStart ? selection : selection + 1;
                index = matches.FindIndex(m => m >= from);
                if (index < 0)
                {
                    index = 0;
                }
            }
            else
            {
                index = matches.FindLastIndex(m => m < selection);
                if (index < 0)
                {
                    index = matches.Count - 1;
                }
            }

            TextBoxLog.Select(matches[index], term.Length);
            TextBoxLog.ScrollToCaret();
            UpdatePosition();

            LabelFind.ForeColor = Theme.TextSecondary;
            LabelFind.Text = (index + 1).ToString() + " of " + matches.Count.ToString();
        }

        private Control BuildEditor()
        {
            Panel border = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(S(20), 0, S(20), S(4)),
                Padding = new Padding(1),
                BackColor = Theme.ControlBorder
            };

            TextBoxLog.Multiline = true;
            TextBoxLog.AcceptsReturn = true;
            TextBoxLog.AcceptsTab = true;
            TextBoxLog.WordWrap = false;
            TextBoxLog.ScrollBars = ScrollBars.Both;
            TextBoxLog.BorderStyle = BorderStyle.None;
            TextBoxLog.Dock = DockStyle.Fill;
            TextBoxLog.Font = new Font("Consolas", 10F);
            TextBoxLog.HideSelection = false;
            TextBoxLog.MaxLength = 0;
            TextBoxLog.Text = originalText;
            if (readOnly)
            {
                // a read-only TextBox turns grey; keep it white, with the caret for Find
                TextBoxLog.ReadOnly = true;
                TextBoxLog.BackColor = SystemColors.Window;
            }
            TextBoxLog.TextChanged += (sender, e) => UpdateState();
            TextBoxLog.KeyUp += (sender, e) => UpdatePosition();
            TextBoxLog.MouseUp += (sender, e) => UpdatePosition();

            border.Controls.Add(TextBoxLog);
            return border;
        }

        private Control BuildButtons()
        {
            TableLayoutPanel bar = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Theme.WindowBack,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(S(20), S(12), S(20), S(12))
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            LabelPosition.Anchor = AnchorStyles.Left;
            LabelPosition.AutoSize = true;
            LabelPosition.ForeColor = Theme.TextSecondary;
            LabelPosition.Margin = new Padding(0);

            bar.Controls.Add(LabelPosition, 0, 0);

            if (readOnly)
            {
                StyleButton(ButtonCancel, "Close", primary: true);
                ButtonCancel.Margin = new Padding(0);
                ButtonCancel.Click += (sender, e) => Close();
                bar.Controls.Add(ButtonCancel, 2, 0);
                return bar;
            }

            StyleButton(ButtonSave, "Save and check", primary: true);
            ButtonSave.Margin = new Padding(0);
            ButtonSave.Click += (sender, e) => Save();

            StyleButton(ButtonCancel, "Cancel", primary: false);
            ButtonCancel.DialogResult = DialogResult.Cancel;
            ButtonCancel.Margin = new Padding(S(8), 0, 0, 0);

            bar.Controls.Add(ButtonSave, 1, 0);
            bar.Controls.Add(ButtonCancel, 2, 0);
            return bar;
        }

        private void StyleButton(Button button, string text, bool primary)
        {
            button.Text = text;
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(S(96), S(32));
            button.Padding = new Padding(S(10), 0, S(10), 0);
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;

            if (primary)
            {
                button.BackColor = Theme.Accent;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = Theme.Accent;
                button.FlatAppearance.MouseOverBackColor = AccentHover;
                button.FlatAppearance.MouseDownBackColor = AccentPressed;
            }
            else
            {
                button.BackColor = Theme.CardBack;
                button.ForeColor = Theme.Text;
                button.FlatAppearance.BorderColor = Theme.ControlBorder;
                button.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#F6F6F6");
                button.FlatAppearance.MouseDownBackColor = ColorTranslator.FromHtml("#EDEDED");
            }
        }

        private bool Changed => TextBoxLog.Text != originalText;

        private void UpdateState()
        {
            Text = Text.TrimEnd('*', ' ') + (Changed ? " *" : "");
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            int index = TextBoxLog.SelectionStart;
            int line = TextBoxLog.GetLineFromCharIndex(index);
            int column = index - TextBoxLog.GetFirstCharIndexFromLine(line);
            LabelPosition.Text = "Line " + (line + 1).ToString() + ", column " + (column + 1).ToString()
                + (Changed ? "   Not saved" : "");
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            TextBoxLog.Focus();
            SelectFirstProblem();

            // selects the first match, from the top of the log
            if (!string.IsNullOrEmpty(findText))
            {
                TextBoxFind.Text = findText;
            }

            UpdatePosition();
        }

        /// <summary>
        /// Select the first line that starts with one of the texts to find, and
        /// scroll so it is in view.
        /// </summary>
        private void SelectFirstProblem()
        {
            string[] lines = TextBoxLog.Lines;

            foreach (string find in findFirst)
            {
                if (string.IsNullOrWhiteSpace(find))
                {
                    continue;
                }

                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].TrimStart().StartsWith(find.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        int start = TextBoxLog.GetFirstCharIndexFromLine(i);
                        TextBoxLog.Select(start, lines[i].Length);
                        TextBoxLog.ScrollToCaret();
                        return;
                    }
                }
            }

            TextBoxLog.Select(0, 0);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                if (!readOnly)
                {
                    Save();
                }
                return true;
            }

            if (keyData == (Keys.Control | Keys.A))
            {
                (TextBoxFind.Focused ? TextBoxFind : TextBoxLog).SelectAll();
                return true;
            }

            if (keyData == (Keys.Control | Keys.F))
            {
                // start with the selected text, if it is on one line
                string selected = TextBoxLog.Focused ? TextBoxLog.SelectedText : "";
                if (selected.Length > 0 && selected.Length < 100 && selected.IndexOf('\n') < 0)
                {
                    TextBoxFind.Text = selected;
                }

                TextBoxFind.Focus();
                TextBoxFind.SelectAll();
                return true;
            }

            if (keyData == Keys.F3 || keyData == (Keys.Shift | Keys.F3))
            {
                Find(forward: keyData == Keys.F3);
                return true;
            }

            // Esc in Find goes back to the log; Esc in the log is Cancel (Close when read only)
            if (keyData == Keys.Escape && TextBoxFind.Focused)
            {
                TextBoxLog.Focus();
                return true;
            }

            if (keyData == Keys.Escape && readOnly)
            {
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));
                File.WriteAllText(savePath, TextBoxLog.Text, encoding);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Unable to save the log", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!saved && Changed && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult answer = MessageBox.Show(this,
                    "Save your changes and check the log again?",
                    Text.TrimEnd('*', ' '), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (answer == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }

                if (answer == DialogResult.Yes)
                {
                    e.Cancel = true;
                    // Save closes the window when it works
                    BeginInvoke(new Action(Save));
                    return;
                }

                DialogResult = DialogResult.Cancel;
            }

            base.OnFormClosing(e);
        }

        /// <summary>
        /// UTF-8 when the bytes are valid UTF-8 (or have its byte order mark),
        /// otherwise the Windows code page. A byte order mark is written back.
        /// </summary>
        private static Encoding DetectEncoding(byte[] bytes)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return new UnicodeEncoding(false, true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return new UnicodeEncoding(true, true);
            }

            bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;

            try
            {
                new UTF8Encoding(false, true).GetString(bytes);
                return new UTF8Encoding(bom);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.Default;
            }
        }

        private static byte[] StripPreamble(byte[] bytes, Encoding encoding)
        {
            byte[] preamble = encoding.GetPreamble();

            if (preamble.Length == 0 || bytes.Length < preamble.Length)
            {
                return bytes;
            }

            for (int i = 0; i < preamble.Length; i++)
            {
                if (bytes[i] != preamble[i])
                {
                    return bytes;
                }
            }

            byte[] rest = new byte[bytes.Length - preamble.Length];
            Array.Copy(bytes, preamble.Length, rest, 0, rest.Length);
            return rest;
        }

        private static string NormalizeLineEnds(string text)
        {
            return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
        }
    }
}
