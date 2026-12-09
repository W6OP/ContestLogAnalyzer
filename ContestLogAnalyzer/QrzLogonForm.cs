using System;
using System.ComponentModel;
using System.Drawing;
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
    /// Built in code, so it has no designer file.
    /// </summary>
    internal class QrzLogonForm : Form
    {
        private readonly QrzSession qrzSession;

        private readonly Label LabelIntro = new Label();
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

            Text = "Log on to QRZ.com";
            Font = new Font("Segoe UI", 9F);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Theme.CardBack;
            Padding = new Padding(16);

            TableLayoutPanel table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            LabelIntro.AutoSize = true;
            LabelIntro.MaximumSize = new Size(380, 0);
            LabelIntro.Margin = new Padding(0, 0, 0, 12);
            LabelIntro.ForeColor = Theme.Text;
            LabelIntro.Text = "The analyzer looks up stations on QRZ.com, so it needs your QRZ.com logon. "
                + "An XML Data subscription gives the most information.";
            table.Controls.Add(LabelIntro, 0, 0);
            table.SetColumnSpan(LabelIntro, 2);

            table.Controls.Add(FieldLabel("User name"), 0, 1);
            TextBoxUserId.Width = 240;
            TextBoxUserId.Margin = new Padding(0, 0, 0, 8);
            TextBoxUserId.Text = userId ?? "";
            table.Controls.Add(TextBoxUserId, 1, 1);

            table.Controls.Add(FieldLabel("Password"), 0, 2);
            TextBoxPassword.Width = 240;
            TextBoxPassword.Margin = new Padding(0, 0, 0, 8);
            TextBoxPassword.UseSystemPasswordChar = true;
            table.Controls.Add(TextBoxPassword, 1, 2);

            CheckBoxRemember.AutoSize = true;
            CheckBoxRemember.Checked = true;
            CheckBoxRemember.Margin = new Padding(0, 0, 0, 8);
            CheckBoxRemember.Text = "Remember on this computer (Windows Credential Manager)";
            table.Controls.Add(CheckBoxRemember, 0, 3);
            table.SetColumnSpan(CheckBoxRemember, 2);

            LabelMessage.AutoSize = true;
            LabelMessage.MaximumSize = new Size(380, 0);
            LabelMessage.Margin = new Padding(0, 0, 0, 8);
            LabelMessage.ForeColor = Theme.Error;
            LabelMessage.Text = message ?? "";
            LabelMessage.Visible = !string.IsNullOrEmpty(message);
            table.Controls.Add(LabelMessage, 0, 4);
            table.SetColumnSpan(LabelMessage, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 0, 0),
                WrapContents = false
            };

            ButtonCancel.Text = "Cancel";
            ButtonCancel.AutoSize = true;
            ButtonCancel.MinimumSize = new Size(88, 30);
            ButtonCancel.Margin = new Padding(8, 0, 0, 0);
            ButtonCancel.DialogResult = DialogResult.Cancel;

            ButtonLogon.Text = "Log on";
            ButtonLogon.AutoSize = true;
            ButtonLogon.MinimumSize = new Size(88, 30);
            ButtonLogon.Margin = new Padding(0);
            ButtonLogon.Click += ButtonLogon_Click;

            buttons.Controls.Add(ButtonCancel);
            buttons.Controls.Add(ButtonLogon);
            table.Controls.Add(buttons, 0, 5);
            table.SetColumnSpan(buttons, 2);

            Controls.Add(table);

            AcceptButton = ButtonLogon;
            CancelButton = ButtonCancel;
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

        private static Label FieldLabel(string text)
        {
            return new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 12, 8),
                ForeColor = Theme.TextSecondary,
                Text = text
            };
        }

        private async void ButtonLogon_Click(object sender, EventArgs e)
        {
            string userId = TextBoxUserId.Text.Trim();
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
