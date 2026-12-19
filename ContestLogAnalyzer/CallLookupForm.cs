using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using W6OP.CallParser;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Looks one call sign up on QRZ.com and shows a short summary: grid, DXCC
    /// number and country, location and county, and the district in the Hawaii call list when
    /// one is loaded and lists the call. Opened from Tools; it stays open for more
    /// lookups until it is closed (Esc).
    ///
    /// Built in code, so it has no designer file. Sizes are given in 96 DPI pixels
    /// and converted with S(), as in QrzLogonForm.
    /// </summary>
    internal class CallLookupForm : Form
    {
        // the width of the content, in 96 DPI pixels
        private const int ContentWidth = 360;

        // Windows (Fluent) sizes: 32 pixel text boxes and buttons, 14 pixel (10.5 point) body text
        private const int ControlHeight = 32;
        private const int ButtonWidth = 96;
        private static readonly Font BodyFont = new Font("Segoe UI", 10.5F);

        private static readonly Color AccentHover = ColorTranslator.FromHtml("#1975C5");
        private static readonly Color AccentPressed = ColorTranslator.FromHtml("#005BA9");

        private readonly QrzSession qrzSession;
        private readonly Func<bool> ensureLogon;
        private readonly Func<bool> isBusy;
        private readonly Func<string, string> hawaiiDistrict;

        private readonly TextBox TextBoxCall = new TextBox();
        private FieldBox FieldCall;
        private readonly Button ButtonLookUp = new Button();
        private readonly Label LabelCall = new Label();
        private readonly Label LabelDetails = new Label();
        private readonly Label LabelHawaii = new Label();
        private readonly Label LabelMessage = new Label();
        private bool lookingUp;

        /// <param name="qrzSession">The session to look calls up with.</param>
        /// <param name="ensureLogon">Logs on to QRZ.com if needed; false if there is no logon.</param>
        /// <param name="isBusy">True while the analyzer is loading or checking logs (it uses the session then).</param>
        /// <param name="hawaiiDistrict">The district the Hawaii call list gives a call, or null.</param>
        public CallLookupForm(QrzSession qrzSession, Func<bool> ensureLogon, Func<bool> isBusy, Func<string, string> hawaiiDistrict)
        {
            this.qrzSession = qrzSession;
            this.ensureLogon = ensureLogon;
            this.isBusy = isBusy;
            this.hawaiiDistrict = hawaiiDistrict;

            SuspendLayout();

            Text = "Call sign lookup";
            Icon = Program.AppIcon;
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Theme.CardBack;
            KeyPreview = true;

            Controls.Add(BuildContent());
            AcceptButton = ButtonLookUp;

            ResumeLayout(true);
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        private int dpi;

        /// <summary>
        /// A length in 96 DPI pixels for the monitor the window is on.
        /// </summary>
        private int S(int logical)
        {
            if (dpi == 0)
            {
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

        private Control BuildContent()
        {
            TableLayoutPanel content = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(S(24)),
                BackColor = Theme.CardBack
            };

            content.Controls.Add(new Label
            {
                AutoSize = true,
                Font = BodyFont,
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, S(8)),
                Text = "Call sign"
            });

            // the call box and the Look up button on one line, both 32 pixels high
            // (the Windows standard for text boxes and buttons)
            TableLayoutPanel entry = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Margin = new Padding(0, 0, 0, S(20)),
                Padding = new Padding(0)
            };

            FieldCall = new FieldBox(TextBoxCall)
            {
                Size = new Size(S(ContentWidth - ButtonWidth - 8), S(ControlHeight)),
                Margin = new Padding(0, 0, S(8), 0)
            };
            TextBoxCall.Font = BodyFont;
            TextBoxCall.CharacterCasing = CharacterCasing.Upper;
            FieldCall.LayOut(S(10), S(1));
            entry.Controls.Add(FieldCall, 0, 0);

            ButtonLookUp.Text = "Look up";
            ButtonLookUp.Font = BodyFont;
            ButtonLookUp.AutoSize = false;
            ButtonLookUp.Size = new Size(S(ButtonWidth), S(ControlHeight));
            ButtonLookUp.FlatStyle = FlatStyle.Flat;
            ButtonLookUp.UseVisualStyleBackColor = false;
            ButtonLookUp.Cursor = Cursors.Hand;
            ButtonLookUp.BackColor = Theme.Accent;
            ButtonLookUp.ForeColor = Color.White;
            ButtonLookUp.FlatAppearance.BorderColor = Theme.Accent;
            ButtonLookUp.FlatAppearance.MouseOverBackColor = AccentHover;
            ButtonLookUp.FlatAppearance.MouseDownBackColor = AccentPressed;
            ButtonLookUp.Margin = new Padding(0);
            ButtonLookUp.Click += ButtonLookUp_Click;
            entry.Controls.Add(ButtonLookUp, 1, 0);

            content.Controls.Add(entry);

            // a hairline above the result
            content.Controls.Add(new Panel
            {
                BackColor = Theme.CardBorder,
                Height = Math.Max(1, S(1)),
                Width = S(ContentWidth),
                Margin = new Padding(0, 0, 0, S(16))
            });

            LabelCall.AutoSize = true;
            LabelCall.Font = new Font("Segoe UI Semibold", 12F);
            LabelCall.ForeColor = Theme.Text;
            LabelCall.Margin = new Padding(0, 0, 0, S(4));
            content.Controls.Add(LabelCall);

            LabelDetails.AutoSize = true;
            LabelDetails.MaximumSize = new Size(S(ContentWidth), 0);
            LabelDetails.Font = BodyFont;
            LabelDetails.ForeColor = Theme.Text;
            LabelDetails.Margin = new Padding(0);
            content.Controls.Add(LabelDetails);

            LabelHawaii.AutoSize = true;
            LabelHawaii.Font = BodyFont;
            LabelHawaii.ForeColor = Theme.TextSecondary;
            LabelHawaii.Margin = new Padding(0);
            content.Controls.Add(LabelHawaii);

            LabelMessage.AutoSize = true;
            LabelMessage.MaximumSize = new Size(S(ContentWidth), 0);
            LabelMessage.Font = BodyFont;
            LabelMessage.ForeColor = Theme.TextSecondary;
            LabelMessage.Margin = new Padding(0, S(8), 0, 0);
            LabelMessage.Text = "Type a call sign and press Enter.";
            content.Controls.Add(LabelMessage);

            ShowResult(null, null);
            return content;
        }

        /// <summary>
        /// Open the window centered on the main window, or bring it forward if it is open.
        /// </summary>
        public void ShowOver(Form owner)
        {
            if (!Visible)
            {
                Show(owner);
                Location = new Point(
                    owner.Left + Math.Max(0, (owner.Width - Width) / 2),
                    owner.Top + Math.Max(0, (owner.Height - Height) / 3));
            }

            Activate();
            TextBoxCall.SelectAll();
            TextBoxCall.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                Close();
            }
        }

        private async void ButtonLookUp_Click(object sender, EventArgs e)
        {
            string call = TextBoxCall.Text.Trim().ToUpperInvariant();

            if (lookingUp)
            {
                return;
            }

            if (call.Length == 0)
            {
                ShowResult(null, null);
                ShowMessage("Type a call sign and press Enter.", Theme.TextSecondary);
                return;
            }

            if (isBusy())
            {
                ShowMessage("Wait for the current step to finish, then look the call up.", Theme.Warning);
                return;
            }

            if (!ensureLogon())
            {
                ShowMessage("Not logged on to QRZ.com. Log on with the QRZ.com button in Tools.", Theme.Error);
                return;
            }

            lookingUp = true;
            ButtonLookUp.Enabled = false;
            ShowMessage("Looking up " + call + "…", Theme.TextSecondary);

            try
            {
                QrzRecord record = await Task.Run(() => qrzSession.LookUp(call));

                if (record == null)
                {
                    ShowResult(null, null);
                    ShowMessage("QRZ.com has no record for " + call + ".", Theme.Error);
                }
                else
                {
                    ShowResult(record, call);
                }
            }
            catch (QrzException ex)
            {
                ShowResult(null, null);
                ShowMessage(ex.Kind == QrzErrorKind.NotFound
                    ? "QRZ.com has no record for " + call + "."
                    : QrzLogonForm.DescribeError(ex), Theme.Error);
            }
            finally
            {
                lookingUp = false;
                ButtonLookUp.Enabled = true;
                TextBoxCall.SelectAll();
                TextBoxCall.Focus();
            }
        }

        private void ShowResult(QrzRecord record, string typed)
        {
            if (record == null)
            {
                LabelCall.Text = "";
                LabelDetails.Text = "";
                LabelHawaii.Text = "";
                LabelCall.Visible = LabelDetails.Visible = LabelHawaii.Visible = false;
                return;
            }

            string call = string.IsNullOrWhiteSpace(record.CallSign) ? typed : record.CallSign.ToUpperInvariant();

            // the country as QRZ.com gives it (United States for KH6 and KL7 stations)
            string country = record.Country;

            List<string> lines = new List<string>();
            AddLine(lines, "Grid", record.Grid);

            if (record.Dxcc > 0 || !string.IsNullOrWhiteSpace(country))
            {
                AddLine(lines, "DXCC", string.Join(" · ", new[] { record.Dxcc > 0 ? record.Dxcc.ToString() : null, country }
                    .Where(p => !string.IsNullOrWhiteSpace(p))));
            }

            AddLine(lines, "Location", string.Join(", ", new[] { record.City, record.State, country }
                .Where(p => !string.IsNullOrWhiteSpace(p))));
            AddLine(lines, "QRZ county", record.County);

            LabelCall.Text = call;
            LabelDetails.Text = string.Join(Environment.NewLine, lines);

            // the Hawaii call list is only there once HQP logs have been opened
            string district = hawaiiDistrict(typed) ?? (call != typed ? hawaiiDistrict(call) : null);
            LabelHawaii.Text = district == null ? "" : "Hawaii calls file: " + district;

            LabelCall.Visible = true;
            LabelDetails.Visible = lines.Count > 0;
            LabelHawaii.Visible = district != null;

            ShowMessage(record.IsSubscriptionLimited
                ? "QRZ.com gave limited information: the grid and county need an XML Data subscription."
                : "", Theme.TextSecondary);
        }

        private static void AddLine(List<string> lines, string name, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                lines.Add(name + ": " + value.Trim());
            }
        }

        private void ShowMessage(string text, Color color)
        {
            LabelMessage.Text = text;
            LabelMessage.ForeColor = color;
            LabelMessage.Visible = text.Length > 0;
        }

        /// <summary>
        /// A text box drawn the Windows 11 way: a borderless TextBox inside a white
        /// box with a light border and a darker bottom edge, which turns into a
        /// two-pixel accent line while it has focus. A plain TextBox can't be made
        /// 32 pixels high without its text sitting at the top.
        /// </summary>
        private class FieldBox : Panel
        {
            private static readonly Color BottomEdge = ColorTranslator.FromHtml("#8A8A8A");
            private readonly TextBox textBox;

            public FieldBox(TextBox textBox)
            {
                this.textBox = textBox;
                BackColor = Color.White;
                Cursor = Cursors.IBeam;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);

                textBox.BorderStyle = BorderStyle.None;
                textBox.BackColor = Color.White;
                textBox.GotFocus += (s, e) => Invalidate();
                textBox.LostFocus += (s, e) => Invalidate();
                Controls.Add(textBox);
                Click += (s, e) => textBox.Focus();
            }

            /// <summary>
            /// Put the text box in the middle of the field, inset from the sides.
            /// </summary>
            public void LayOut(int inset, int border)
            {
                textBox.Width = Width - 2 * inset;
                textBox.Location = new Point(inset, Math.Max(border, (Height - textBox.Height) / 2));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                int line = Math.Max(1, DeviceDpi / 96);
                using (Pen border = new Pen(Theme.ControlBorder, line))
                {
                    e.Graphics.DrawRectangle(border, line / 2, line / 2, Width - line, Height - line);
                }

                bool focused = textBox.Focused;
                int bottom = focused ? 2 * line : line;
                using (SolidBrush edge = new SolidBrush(focused ? Theme.Accent : BottomEdge))
                {
                    e.Graphics.FillRectangle(edge, 0, Height - bottom, Width, bottom);
                }
            }
        }
    }
}
