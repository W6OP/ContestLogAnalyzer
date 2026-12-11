using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using W6OP.CallParser;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Asks for the QRZ.com user name and password and logs on with them.
    /// The dialog closes with OK only when QRZ.com accepts the logon. With
    /// "Remember" checked, the logon is saved in Windows Credential Manager
    /// (QrzCredentialStore); unchecked, any saved logon is removed.
    ///
    /// Built in code, so it has no designer file. Sizes are given in 96 DPI
    /// pixels and converted with S() for the monitor the dialog opens on;
    /// fonts are in points, so Windows scales them itself.
    /// </summary>
    internal class QrzLogonForm : Form
    {
        // the width of the text and the fields, in 96 DPI pixels
        private const int ContentWidth = 400;

        private static readonly Color AccentHover = ColorTranslator.FromHtml("#1975C5");
        private static readonly Color AccentPressed = ColorTranslator.FromHtml("#005BA9");

        private readonly QrzSession qrzSession;

        private readonly TextBox TextBoxUserId = new TextBox();
        private readonly TextBox TextBoxPassword = new TextBox();
        private readonly CheckBox CheckBoxRemember = new CheckBox();
        private readonly Label LabelMessage = new Label();
        private readonly Button ButtonLogon = new Button();
        private readonly Button ButtonCancel = new Button();

        /// <summary>
        /// The user name QRZ.com accepted.
        /// </summary>
        public string UserId { get; private set; }

        /// <param name="qrzSession">The session to log on with.</param>
        /// <param name="userId">The user name to show, or null.</param>
        /// <param name="message">A problem to show when the dialog opens (a failed saved logon), or null.</param>
        public QrzLogonForm(QrzSession qrzSession, string userId, string message)
        {
            this.qrzSession = qrzSession;

            SuspendLayout();

            Text = "QRZ.com";
            Icon = Program.AppIcon;
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Theme.CardBack;

            TableLayoutPanel root = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            root.Controls.Add(BuildContent(userId, message), 0, 0);

            // a hairline between the content and the buttons
            root.Controls.Add(new Panel
            {
                BackColor = Theme.CardBorder,
                Dock = DockStyle.Fill,
                Height = Math.Max(1, S(1)),
                Margin = new Padding(0)
            }, 0, 1);

            root.Controls.Add(BuildButtons(), 0, 2);

            Controls.Add(root);

            AcceptButton = ButtonLogon;
            CancelButton = ButtonCancel;

            ResumeLayout(true);
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        // the DPI the sizes are built for; see S()
        private int dpi;

        /// <summary>
        /// A length in 96 DPI pixels for the monitor the dialog is on.
        /// </summary>
        private int S(int logical)
        {
            if (dpi == 0)
            {
                // DeviceDpi still says 96 while the dialog is being built, so ask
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

        private Control BuildContent(string userId, string message)
        {
            TableLayoutPanel content = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(S(24), S(20), S(24), S(12)),
                BackColor = Theme.CardBack
            };

            content.Controls.Add(new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 13F),
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, S(6)),
                Text = "Log on to QRZ.com"
            });

            content.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(S(ContentWidth), 0),
                ForeColor = Theme.TextSecondary,
                Margin = new Padding(0, 0, 0, S(18)),
                Text = "The analyzer looks up stations on QRZ.com, so it needs your QRZ.com logon. "
                    + "An XML Data subscription gives the most information."
            });

            content.Controls.Add(FieldLabel("User name"));
            StyleField(TextBoxUserId);
            // QRZ.com user names are call signs
            TextBoxUserId.CharacterCasing = CharacterCasing.Upper;
            TextBoxUserId.Text = (userId ?? "").ToUpperInvariant();
            content.Controls.Add(TextBoxUserId);

            content.Controls.Add(FieldLabel("Password"));
            StyleField(TextBoxPassword);
            TextBoxPassword.UseSystemPasswordChar = true;
            content.Controls.Add(TextBoxPassword);

            CheckBoxRemember.AutoSize = true;
            CheckBoxRemember.Checked = true;
            CheckBoxRemember.ForeColor = Theme.Text;
            CheckBoxRemember.Margin = new Padding(0, S(2), 0, 0);
            CheckBoxRemember.Text = "Remember on this computer";
            content.Controls.Add(CheckBoxRemember);

            content.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(S(ContentWidth), 0),
                Font = new Font("Segoe UI", 8.25F),
                ForeColor = Theme.TextMuted,
                // line up with the check box text
                Margin = new Padding(S(18), S(2), 0, S(8)),
                Text = "Saved in Windows Credential Manager, for your Windows account only."
            });

            LabelMessage.AutoSize = true;
            LabelMessage.MaximumSize = new Size(S(ContentWidth), 0);
            LabelMessage.Margin = new Padding(0, S(4), 0, S(4));
            LabelMessage.ForeColor = Theme.Error;
            LabelMessage.Text = message ?? "";
            LabelMessage.Visible = !string.IsNullOrEmpty(message);
            content.Controls.Add(LabelMessage);

            return content;
        }

        private Control BuildButtons()
        {
            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Theme.WindowBack,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0),
                Padding = new Padding(S(24), S(14), S(24), S(14)),
                WrapContents = false
            };

            StyleButton(ButtonCancel, "Cancel", primary: false);
            ButtonCancel.DialogResult = DialogResult.Cancel;
            ButtonCancel.Margin = new Padding(S(8), 0, 0, 0);

            StyleButton(ButtonLogon, "Log on", primary: true);
            ButtonLogon.Margin = new Padding(0);
            ButtonLogon.Click += ButtonLogon_Click;

            buttons.Controls.Add(ButtonCancel);
            buttons.Controls.Add(ButtonLogon);
            return buttons;
        }

        private Label FieldLabel(string text)
        {
            return new Label
            {
                AutoSize = true,
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, S(4)),
                Text = text
            };
        }

        private void StyleField(TextBox textBox)
        {
            textBox.Font = new Font("Segoe UI", 10.5F);
            textBox.Width = S(ContentWidth);
            textBox.Margin = new Padding(0, 0, 0, S(14));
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

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (TextBoxUserId.Text.Length > 0)
            {
                TextBoxPassword.Focus();
            }
            else
            {
                TextBoxUserId.Focus();
            }
        }

        private async void ButtonLogon_Click(object sender, EventArgs e)
        {
            string userId = TextBoxUserId.Text.Trim().ToUpperInvariant();
            string password = TextBoxPassword.Text;

            if (userId.Length == 0 || password.Length == 0)
            {
                ShowMessage("Enter your QRZ.com user name and password.");
                return;
            }

            SetBusy(true);
            ShowMessage("Logging on…", Theme.TextSecondary);

            try
            {
                await Task.Run(() => qrzSession.Logon(userId, password));
            }
            catch (QrzException ex)
            {
                SetBusy(false);
                ShowMessage(DescribeError(ex));
                TextBoxPassword.SelectAll();
                TextBoxPassword.Focus();
                return;
            }

            try
            {
                if (CheckBoxRemember.Checked)
                {
                    QrzCredentialStore.Save(userId, password);
                }
                else
                {
                    QrzCredentialStore.Delete();
                }
            }
            catch (Win32Exception ex)
            {
                // the logon worked; only remembering it failed
                MessageBox.Show(this, "You are logged on to QRZ.com, but the logon could not be saved in Windows Credential Manager: "
                    + ex.Message, "QRZ.com", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            UserId = userId;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SetBusy(bool busy)
        {
            UseWaitCursor = busy;
            TextBoxUserId.Enabled = !busy;
            TextBoxPassword.Enabled = !busy;
            CheckBoxRemember.Enabled = !busy;
            ButtonLogon.Enabled = !busy;
        }

        private void ShowMessage(string message)
        {
            ShowMessage(message, Theme.Error);
        }

        private void ShowMessage(string message, Color color)
        {
            LabelMessage.ForeColor = color;
            LabelMessage.Text = message;
            LabelMessage.Visible = true;
        }

        /// <summary>
        /// A plain message for a failed QRZ.com logon.
        /// </summary>
        public static string DescribeError(QrzException ex)
        {
            switch (ex.Kind)
            {
                case QrzErrorKind.InvalidCredentials:
                    return "QRZ.com did not accept that user name and password.";
                case QrzErrorKind.NetworkUnavailable:
                    return "QRZ.com could not be reached. Check the internet connection and try again.";
                case QrzErrorKind.Lockout:
                    return "QRZ.com refused service to this account: " + ex.Message;
                case QrzErrorKind.TooManyRequests:
                    return "QRZ.com says there were too many requests. Wait a minute and try again.";
                default:
                    return "QRZ.com: " + ex.Message;
            }
        }
    }
}
