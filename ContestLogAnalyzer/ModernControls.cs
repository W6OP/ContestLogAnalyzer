using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Colours and helpers shared by the main window's controls.
    /// </summary>
    internal static class Theme
    {
        public static readonly Color Accent = ColorTranslator.FromHtml("#0067C0");
        public static readonly Color AccentLight = ColorTranslator.FromHtml("#DCEBFA");
        public static readonly Color WindowBack = ColorTranslator.FromHtml("#F3F3F3");
        public static readonly Color CardBack = Color.White;
        public static readonly Color CardBorder = ColorTranslator.FromHtml("#E5E5E5");
        public static readonly Color ControlBorder = ColorTranslator.FromHtml("#D1D1D1");
        public static readonly Color Text = ColorTranslator.FromHtml("#1B1B1B");
        public static readonly Color TextSecondary = ColorTranslator.FromHtml("#5C5C5C");
        public static readonly Color TextMuted = ColorTranslator.FromHtml("#6B6B6B");
        public static readonly Color Warning = ColorTranslator.FromHtml("#8A4B00");
        public static readonly Color Error = ColorTranslator.FromHtml("#B3261E");
        public static readonly Color Success = ColorTranslator.FromHtml("#0F7B0F");
        public static readonly Color BannerBack = ColorTranslator.FromHtml("#FFF4CE");
        public static readonly Color BannerBorder = ColorTranslator.FromHtml("#F2D48A");
        public static readonly Color BannerText = ColorTranslator.FromHtml("#4D3300");
        public static readonly Color BannerIcon = ColorTranslator.FromHtml("#C27C0E");
        public static readonly Color ExcludedRowBack = ColorTranslator.FromHtml("#FAFAFA");

        /// <summary>
        /// The window font size the controls' own fonts were designed against.
        /// </summary>
        private const float DesignFontPoints = 9f;

        /// <summary>
        /// A font for a custom control, sized relative to the control's Font so it
        /// follows the window font when Windows rescales it for another monitor.
        /// </summary>
        public static Font ControlFont(Font baseFont, string family, float designPoints, FontStyle style = FontStyle.Regular)
        {
            return new Font(family, baseFont.SizeInPoints * designPoints / DesignFontPoints, style);
        }

        /// <summary>
        /// A length in 96 DPI pixels converted to the control's current monitor.
        /// </summary>
        public static float Scale(Control control, float logical)
        {
            return logical * control.DeviceDpi / 96f;
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawWarningIcon(Graphics g, Rectangle r, Color fill)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPolygon(brush, new[]
                {
                    new PointF(r.X + r.Width / 2f, r.Y + 1),
                    new PointF(r.Right, r.Bottom - 1),
                    new PointF(r.X, r.Bottom - 1)
                });
            }
            using (Pen pen = new Pen(Color.White, 1.5f * r.Width / 16f))
            {
                float cx = r.X + r.Width / 2f;
                g.DrawLine(pen, cx, r.Y + r.Height * 0.38f, cx, r.Y + r.Height * 0.64f);
                g.DrawLine(pen, cx, r.Y + r.Height * 0.73f, cx, r.Y + r.Height * 0.8f);
            }
            g.SmoothingMode = old;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string partList);

        /// <summary>
        /// Give a ListView the Windows Explorer look: flat headers and soft selection.
        /// </summary>
        public static void UseExplorerStyle(ListView listView)
        {
            void apply(object s, EventArgs e) => SetWindowTheme(listView.Handle, "Explorer", null);

            if (listView.IsHandleCreated)
            {
                apply(listView, EventArgs.Empty);
            }
            listView.HandleCreated += apply;
        }
    }

    /// <summary>
    /// A ListView with check boxes where a double-click does not flip the check box,
    /// so Include only changes when the user clicks the box or presses Space.
    /// A double-click on a row outside its check box raises ItemDoubleClick.
    /// </summary>
    public class CheckListView : ListView
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;

        /// <summary>
        /// A row was double-clicked outside its check box.
        /// </summary>
        public event EventHandler<ItemDoubleClickEventArgs> ItemDoubleClick;

        public CheckListView()
        {
            DoubleBuffered = true;
        }

        protected override void WndProc(ref Message m)
        {
            ListViewItem doubleClicked = null;

            if (m.Msg == WM_LBUTTONDBLCLK)
            {
                long lParam = m.LParam.ToInt64();
                Point point = new Point((short)(lParam & 0xFFFF), (short)((lParam >> 16) & 0xFFFF));
                ListViewHitTestInfo hit = HitTest(point);

                if (hit.Item != null && hit.Location != ListViewHitTestLocations.StateImage)
                {
                    doubleClicked = hit.Item;
                }

                m.Msg = WM_LBUTTONDOWN;
            }

            base.WndProc(ref m);

            if (doubleClicked != null)
            {
                ItemDoubleClick?.Invoke(this, new ItemDoubleClickEventArgs(doubleClicked));
            }
        }
    }

    public class ItemDoubleClickEventArgs : EventArgs
    {
        public ItemDoubleClickEventArgs(ListViewItem item)
        {
            Item = item;
        }

        public ListViewItem Item { get; }
    }

    /// <summary>
    /// A white panel with a thin border.
    /// </summary>
    public class CardPanel : Panel
    {
        public CardPanel()
        {
            BackColor = Theme.CardBack;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.CardBorder))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    /// <summary>
    /// A label that wraps its text and asks its container for the height the text needs.
    /// </summary>
    public class WrapLabel : Label
    {
        public WrapLabel()
        {
            AutoSize = false;
        }

        protected virtual TextFormatFlags TextFlags =>
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;

        protected virtual Size MeasureContent(int width)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return Size.Empty;
            }

            return TextRenderer.MeasureText(Text, Font, new Size(Math.Max(1, width), int.MaxValue), TextFlags);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 1 && proposedSize.Width < int.MaxValue ? proposedSize.Width : Width;

            // in a table the cell width is what the text has to fit in
            if (Parent is TableLayoutPanel table)
            {
                int[] widths = table.GetColumnWidths();
                int column = table.GetColumn(this);
                int span = Math.Max(1, table.GetColumnSpan(this));
                if (column >= 0 && column + span <= widths.Length)
                {
                    int cell = 0;
                    for (int i = column; i < column + span; i++)
                    {
                        cell += widths[i];
                    }
                    cell -= Margin.Horizontal;
                    if (cell > 1)
                    {
                        width = Math.Min(width, cell);
                    }
                }
            }

            Size content = MeasureContent(width - Padding.Horizontal);
            return new Size(width, content.Height + Padding.Vertical);
        }

        private int lastWidth;

        /// <summary>
        /// Make the label exactly as tall as its text needs at its current width.
        /// A table row sized to its contents then follows the label.
        /// </summary>
        private void FitHeight()
        {
            if (IsDisposed || Width <= 1)
            {
                return;
            }

            int height = GetPreferredSize(new Size(Width, 0)).Height;
            if (height > 0 && height != Height)
            {
                Height = height;
            }
        }

        protected void FitHeightLater()
        {
            if (IsHandleCreated)
            {
                BeginInvoke(new Action(FitHeight));
            }
            else
            {
                FitHeight();
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);

            // a new width can need a different number of lines
            if (Width != lastWidth)
            {
                lastWidth = Width;
                FitHeightLater();
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            FitHeightLater();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            FitHeightLater();
        }

        protected override void OnPaddingChanged(EventArgs e)
        {
            base.OnPaddingChanged(e);
            FitHeightLater();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = new Rectangle(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical);
            TextRenderer.DrawText(e.Graphics, Text, Font, r, ForeColor, TextFlags);
        }
    }

    /// <summary>
    /// The yellow "Analysis can't start yet" message.
    /// </summary>
    public class NoticeBanner : WrapLabel
    {
        private string lead = "Analysis can’t start yet.";

        public NoticeBanner()
        {
            BackColor = Theme.BannerBack;
            ForeColor = Theme.BannerText;
            Padding = new Padding(36, 9, 14, 10);
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        }

        [DefaultValue("Analysis can’t start yet.")]
        public string Lead
        {
            get => lead;
            set { lead = value; Invalidate(); FitHeightLater(); }
        }

        private Font BoldFont => new Font(Font, FontStyle.Bold);

        protected override Size MeasureContent(int width)
        {
            using (Font bold = BoldFont)
            {
                Size leadSize = TextRenderer.MeasureText(Lead, bold, new Size(Math.Max(1, width), int.MaxValue), TextFlags);
                Size body = base.MeasureContent(width);
                return new Size(Math.Max(leadSize.Width, body.Width), leadSize.Height + LogicalToDeviceUnits(2) + body.Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            using (Pen pen = new Pen(Theme.BannerBorder))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            Theme.DrawWarningIcon(g, new Rectangle(LogicalToDeviceUnits(12), Padding.Top + LogicalToDeviceUnits(1),
                LogicalToDeviceUnits(16), LogicalToDeviceUnits(15)), Theme.BannerIcon);

            int width = Width - Padding.Horizontal;
            using (Font bold = BoldFont)
            {
                Rectangle leadRect = new Rectangle(Padding.Left, Padding.Top, width, Height);
                TextRenderer.DrawText(g, Lead, bold, leadRect, ForeColor, TextFlags);
                int leadHeight = TextRenderer.MeasureText(Lead, bold, new Size(Math.Max(1, width), int.MaxValue), TextFlags).Height;
                int gap = LogicalToDeviceUnits(2);
                Rectangle bodyRect = new Rectangle(Padding.Left, Padding.Top + leadHeight + gap, width, Height - Padding.Top - leadHeight - gap);
                TextRenderer.DrawText(g, Text, Font, bodyRect, ForeColor, TextFlags);
            }
        }
    }

    public enum FactStyle
    {
        Normal,
        NotSet,
        Warning
    }

    /// <summary>
    /// A small upper case caption with a value underneath, e.g. CONTEST / Hawaii QSO Party.
    /// </summary>
    public class FactView : Control
    {
        private string caption = "Caption";
        private string value = "";
        private FactStyle style = FactStyle.NotSet;
        private Font captionFont;
        private Font valueFont;

        public FactView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            CreateFonts();
        }

        private void CreateFonts()
        {
            captionFont?.Dispose();
            valueFont?.Dispose();
            captionFont = Theme.ControlFont(Font, "Segoe UI", 7.5f);
            valueFont = Theme.ControlFont(Font, "Segoe UI Semibold", 9.75f);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            CreateFonts();
            base.OnFontChanged(e);
            Parent?.PerformLayout(this, "Font");
        }

        [DefaultValue("Caption")]
        public string Caption
        {
            get => caption;
            set { caption = value; Invalidate(); }
        }

        [DefaultValue("")]
        public string Value
        {
            get => value;
            set { this.value = value ?? ""; Invalidate(); }
        }

        [DefaultValue(FactStyle.NotSet)]
        public FactStyle Style
        {
            get => style;
            set { style = value; Invalidate(); }
        }

        /// <summary>
        /// Shorten a long value in the middle, for folder paths.
        /// </summary>
        [DefaultValue(false)]
        public bool PathEllipsis { get; set; }

        public void Set(string newValue, FactStyle newStyle)
        {
            value = newValue ?? "";
            style = newStyle;
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int height = TextRenderer.MeasureText("A", captionFont).Height + TextRenderer.MeasureText("A", valueFont).Height;
            return new Size(Math.Max(LogicalToDeviceUnits(60), proposedSize.Width), height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int captionHeight = TextRenderer.MeasureText("A", captionFont).Height;
            Color valueColor = style == FactStyle.Warning ? Theme.Warning : style == FactStyle.NotSet ? Theme.TextMuted : Theme.Text;
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine
                | (PathEllipsis ? TextFormatFlags.PathEllipsis : TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(e.Graphics, caption.ToUpperInvariant(), captionFont,
                new Rectangle(0, 0, Width, captionHeight), Theme.TextSecondary, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, value, valueFont,
                new Rectangle(0, captionHeight, Width, Height - captionHeight), valueColor, flags);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                captionFont.Dispose();
                valueFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// The dashed "Drop a log folder here" box. Click it to browse instead.
    /// </summary>
    public class DropZone : Control
    {
        private bool dragOver;
        private bool hasFolder;
        private bool hover;
        private Font titleFont;

        public event EventHandler<string> FolderDropped;
        public event EventHandler BrowseRequested;

        public DropZone()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AllowDrop = true;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = "Drop a log folder here, or press Enter to browse";
            titleFont = Theme.ControlFont(Font, "Segoe UI Semibold", 10f);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            titleFont?.Dispose();
            titleFont = Theme.ControlFont(Font, "Segoe UI Semibold", 10f);
            base.OnFontChanged(e);
        }

        /// <summary>
        /// True once logs are loaded: the box then offers to replace them.
        /// </summary>
        [DefaultValue(false)]
        public bool HasFolder
        {
            get => hasFolder;
            set { hasFolder = value; Invalidate(); }
        }

        private static string DroppedFolder(IDataObject data)
        {
            if (data == null || !data.GetDataPresent(DataFormats.FileDrop))
            {
                return null;
            }

            if (!(data.GetData(DataFormats.FileDrop) is string[] paths) || paths.Length == 0)
            {
                return null;
            }

            string path = paths[0];

            if (Directory.Exists(path))
            {
                return path;
            }

            // a dropped log file means its folder
            return File.Exists(path) ? Path.GetDirectoryName(path) : null;
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            e.Effect = DroppedFolder(e.Data) != null ? DragDropEffects.Copy : DragDropEffects.None;
            dragOver = e.Effect != DragDropEffects.None;
            Invalidate();
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            dragOver = false;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            dragOver = false;
            Invalidate();

            string folder = DroppedFolder(e.Data);
            if (folder != null)
            {
                FolderDropped?.Invoke(this, folder);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            BrowseRequested?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                BrowseRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.WindowBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float penWidth = Theme.Scale(this, 1.5f);
            int inset = (int)Math.Ceiling(penWidth / 2);
            Rectangle box = new Rectangle(inset, inset, Width - 2 * inset - 1, Height - 2 * inset - 1);
            Color back = dragOver ? ColorTranslator.FromHtml("#E5F1FB")
                : hover ? ColorTranslator.FromHtml("#F0F6FC")
                : hasFolder ? Color.White : ColorTranslator.FromHtml("#F7FAFD");

            using (GraphicsPath path = Theme.RoundedRect(box, LogicalToDeviceUnits(8)))
            using (SolidBrush brush = new SolidBrush(back))
            using (Pen pen = new Pen(dragOver || Focused ? Theme.Accent : hasFolder ? ColorTranslator.FromHtml("#C8D9EC") : ColorTranslator.FromHtml("#8A8A8A"), penWidth))
            {
                if (!hasFolder && !dragOver && !Focused)
                {
                    pen.DashStyle = DashStyle.Dash;
                }
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            string title = dragOver ? "Drop to load these logs" : hasFolder ? "Drop another folder" : "Drop a log folder here";
            string subtitle = hasFolder ? "to replace these logs" : "or click to browse";

            Size titleSize = TextRenderer.MeasureText(title, titleFont);
            Size subSize = TextRenderer.MeasureText(subtitle, Font);
            int iconSize = LogicalToDeviceUnits(40);
            int gap = LogicalToDeviceUnits(6);
            int total = iconSize + gap + titleSize.Height + subSize.Height;
            int top = (Height - total) / 2;

            DrawFolderIcon(g, new Point((Width - iconSize) / 2, top), iconSize / 40f);

            TextRenderer.DrawText(g, title, titleFont, new Rectangle(0, top + iconSize + gap, Width, titleSize.Height),
                Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, subtitle, Font, new Rectangle(0, top + iconSize + gap + titleSize.Height, Width, subSize.Height),
                ColorTranslator.FromHtml("#4A4A4A"), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }

        /// <summary>
        /// Draw the folder with a down arrow. It is laid out on a 40 by 40 grid and drawn at the given scale.
        /// </summary>
        private static void DrawFolderIcon(Graphics g, Point origin, float scale)
        {
            PointF P(float x, float y) => new PointF(origin.X + x * scale, origin.Y + y * scale);

            using (GraphicsPath folder = new GraphicsPath())
            {
                folder.AddPolygon(new[] { P(4, 9), P(6, 8), P(15, 8), P(18, 12), P(34, 12), P(36, 14), P(36, 32), P(34, 34), P(6, 34), P(4, 32) });
                using (SolidBrush brush = new SolidBrush(Theme.AccentLight))
                using (Pen pen = new Pen(Theme.Accent, 1.5f * scale))
                {
                    g.FillPath(brush, folder);
                    g.DrawPath(pen, folder);
                }
            }

            using (Pen arrow = new Pen(Theme.Accent, 1.6f * scale))
            {
                g.DrawLine(arrow, P(20, 17), P(20, 27));
                g.DrawLines(arrow, new[] { P(15.5f, 22.5f), P(20, 27), P(24.5f, 22.5f) });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public enum StepState
    {
        Available,
        Current,
        Done,
        Locked
    }

    /// <summary>
    /// A workflow step: a numbered badge with a title and a short description.
    /// </summary>
    public class StepButton : Button
    {
        private int number = 1;
        private string title = "Step";
        private string subtitle = "";
        private StepState state = StepState.Available;
        private bool hover;
        private Font titleFont;
        private Font subtitleFont;
        private Font badgeFont;

        public StepButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            CreateFonts();
        }

        private void CreateFonts()
        {
            titleFont?.Dispose();
            subtitleFont?.Dispose();
            badgeFont?.Dispose();
            titleFont = Theme.ControlFont(Font, "Segoe UI Semibold", 9.25f);
            subtitleFont = Theme.ControlFont(Font, "Segoe UI", 7.75f);
            badgeFont = Theme.ControlFont(Font, "Segoe UI Semibold", 8.5f);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            CreateFonts();
            base.OnFontChanged(e);
            AdjustSize();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            AdjustSize();
        }

        [DefaultValue(1)]
        public int Number
        {
            get => number;
            set { number = value; Invalidate(); }
        }

        [DefaultValue("Step")]
        public string Title
        {
            get => title;
            set { title = value; Text = value; AdjustSize(); Invalidate(); }
        }

        [DefaultValue("")]
        public string Subtitle
        {
            get => subtitle;
            set { subtitle = value ?? ""; AccessibleDescription = subtitle; AdjustSize(); Invalidate(); }
        }

        [DefaultValue(StepState.Available)]
        public StepState State
        {
            get => state;
            set
            {
                state = value;
                Enabled = value != StepState.Locked;
                Cursor = Enabled ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void AdjustSize()
        {
            if (AutoSize)
            {
                Size = GetPreferredSize(Size.Empty);
            }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int textWidth = Math.Max(TextRenderer.MeasureText(title, titleFont).Width, TextRenderer.MeasureText(subtitle, subtitleFont).Width);
            return new Size(LogicalToDeviceUnits(12 + 26 + 12) + textWidth + LogicalToDeviceUnits(14), LogicalToDeviceUnits(48));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.WindowBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color back, border, fore;
            switch (state)
            {
                case StepState.Current:
                    back = hover ? ColorTranslator.FromHtml("#1975C5") : Theme.Accent;
                    border = back;
                    fore = Color.White;
                    break;
                case StepState.Locked:
                    back = ColorTranslator.FromHtml("#F5F5F5");
                    border = ColorTranslator.FromHtml("#E0E0E0");
                    fore = Theme.TextMuted;
                    break;
                default:
                    back = hover ? ColorTranslator.FromHtml("#F5F9FD") : Color.White;
                    border = Theme.ControlBorder;
                    fore = Theme.Text;
                    break;
            }

            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(box, LogicalToDeviceUnits(6)))
            using (SolidBrush brush = new SolidBrush(back))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (Focused && ShowFocusCues)
            {
                int focusInset = LogicalToDeviceUnits(3);
                using (Pen focus = new Pen(state == StepState.Current ? Color.White : Theme.Accent, Theme.Scale(this, 1.5f)) { DashStyle = DashStyle.Dot })
                using (GraphicsPath path = Theme.RoundedRect(Rectangle.Inflate(box, -focusInset, -focusInset), LogicalToDeviceUnits(4)))
                {
                    g.DrawPath(focus, path);
                }
            }

            // the badge and its check mark are laid out for 26 pixels at 96 DPI
            int badgeSize = LogicalToDeviceUnits(26);
            float unit = badgeSize / 26f;
            Rectangle badge = new Rectangle(LogicalToDeviceUnits(12), (Height - badgeSize) / 2, badgeSize, badgeSize);
            using (Pen pen = new Pen(fore, 1.5f * unit))
            {
                g.DrawEllipse(pen, badge);

                if (state == StepState.Done)
                {
                    pen.Width = 1.8f * unit;
                    g.DrawLines(pen, new[]
                    {
                        new PointF(badge.X + 8 * unit, badge.Y + 13.5f * unit),
                        new PointF(badge.X + 11.5f * unit, badge.Y + 17 * unit),
                        new PointF(badge.X + 18.5f * unit, badge.Y + 9 * unit)
                    });
                }
            }

            if (state != StepState.Done)
            {
                TextRenderer.DrawText(g, number.ToString(), badgeFont, badge, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            int textLeft = badge.Right + LogicalToDeviceUnits(12);
            int textWidth = Width - textLeft - LogicalToDeviceUnits(6);
            int titleHeight = TextRenderer.MeasureText(title, titleFont).Height;
            int subHeight = TextRenderer.MeasureText("A", subtitleFont).Height;
            int top = (Height - titleHeight - subHeight) / 2;
            Color subColor = state == StepState.Current ? ColorTranslator.FromHtml("#E1ECF7") : state == StepState.Locked ? Theme.TextMuted : Theme.TextSecondary;

            TextRenderer.DrawText(g, title, titleFont, new Rectangle(textLeft, top, textWidth, titleHeight), fore,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, subtitle, subtitleFont, new Rectangle(textLeft, top + titleHeight, textWidth, subHeight), subColor,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                subtitleFont.Dispose();
                badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// A square button showing one Segoe MDL2 Assets glyph, styled like a StepButton.
    /// Text is used only as the accessible name.
    /// </summary>
    public class IconButton : Button
    {
        private const string IconFontFamily = "Segoe MDL2 Assets";

        private string glyph = ""; // Refresh
        private bool hover;
        private Font glyphFont;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            CreateFonts();
        }

        private void CreateFonts()
        {
            glyphFont?.Dispose();
            glyphFont = Theme.ControlFont(Font, IconFontFamily, 13f);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            CreateFonts();
            base.OnFontChanged(e);
        }

        [DefaultValue("")]
        public string Glyph
        {
            get => glyph;
            set { glyph = value ?? ""; Invalidate(); }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.WindowBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color back, border, fore;
            if (!Enabled)
            {
                back = ColorTranslator.FromHtml("#F5F5F5");
                border = ColorTranslator.FromHtml("#E0E0E0");
                fore = Theme.TextMuted;
            }
            else
            {
                back = hover ? ColorTranslator.FromHtml("#F5F9FD") : Color.White;
                border = Theme.ControlBorder;
                fore = Theme.Text;
            }

            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(box, LogicalToDeviceUnits(6)))
            using (SolidBrush brush = new SolidBrush(back))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (Focused && ShowFocusCues)
            {
                int focusInset = LogicalToDeviceUnits(3);
                using (Pen focus = new Pen(Theme.Accent, Theme.Scale(this, 1.5f)) { DashStyle = DashStyle.Dot })
                using (GraphicsPath path = Theme.RoundedRect(Rectangle.Inflate(box, -focusInset, -focusInset), LogicalToDeviceUnits(4)))
                {
                    g.DrawPath(focus, path);
                }
            }

            TextRenderer.DrawText(g, glyph, glyphFont, ClientRectangle, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                glyphFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// One page of a PageView. Its Text is the tab title.
    /// </summary>
    public class ViewPage : Panel
    {
        public ViewPage()
        {
            BackColor = Color.White;
        }

        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override string Text
        {
            get => base.Text;
            set { base.Text = value; Parent?.Invalidate(true); }
        }
    }

    /// <summary>
    /// A white card with flat, underlined tabs across the top. Add ViewPage controls to it.
    /// </summary>
    public class PageView : Panel
    {
        private readonly PageStrip strip;

        public event EventHandler SelectedIndexChanged;

        public PageView()
        {
            BackColor = Color.White;
            Padding = new Padding(1);
            DoubleBuffered = true;
            ResizeRedraw = true;

            strip = new PageStrip(this) { Dock = DockStyle.Top };
            Controls.Add(strip);
        }

        internal List<ViewPage> Pages { get; } = new List<ViewPage>();

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ViewPage SelectedPage { get; private set; }

        public void SelectTab(ViewPage page)
        {
            if (page == null || !Pages.Contains(page))
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action<ViewPage>(SelectTab), page);
                return;
            }

            bool changed = SelectedPage != page;
            SelectedPage = page;

            foreach (ViewPage p in Pages)
            {
                p.Visible = p == page;
            }

            strip.Invalidate();

            if (changed)
            {
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);

            if (e.Control is ViewPage page)
            {
                page.Dock = DockStyle.Fill;
                Pages.Add(page);
                page.Visible = SelectedPage == null;
                if (SelectedPage == null)
                {
                    SelectedPage = page;
                }

                // the strip must be docked before the pages fill the rest
                strip.SendToBack();
                strip.Invalidate();
            }
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            if (e.Control is ViewPage page)
            {
                Pages.Remove(page);
                strip.Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.CardBorder))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        /// <summary>
        /// The row of tab titles.
        /// </summary>
        private class PageStrip : Control
        {
            private readonly PageView owner;
            private Font selectedFont;
            private Font normalFont;
            private int hoverIndex = -1;

            public PageStrip(PageView owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                TabStop = true;
                BackColor = Color.White;
                AccessibleRole = AccessibleRole.PageTabList;
                CreateFonts();
                UpdateHeight();
            }

            private void CreateFonts()
            {
                selectedFont?.Dispose();
                normalFont?.Dispose();
                selectedFont = Theme.ControlFont(Font, "Segoe UI Semibold", 9.75f);
                normalFont = Theme.ControlFont(Font, "Segoe UI", 9.75f);
            }

            /// <summary>
            /// 42 pixels at 96 DPI. Set from the font, not by autoscaling, so it is right
            /// whether or not the window has been scaled yet.
            /// </summary>
            private void UpdateHeight()
            {
                Height = TextRenderer.MeasureText("Ag", selectedFont).Height + LogicalToDeviceUnits(24);
            }

            protected override void OnFontChanged(EventArgs e)
            {
                CreateFonts();
                base.OnFontChanged(e);
                UpdateHeight();
            }

            protected override void OnDpiChangedAfterParent(EventArgs e)
            {
                base.OnDpiChangedAfterParent(e);
                UpdateHeight();
            }

            protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
            {
                // the height comes from UpdateHeight
                base.ScaleControl(factor, specified & ~BoundsSpecified.Height);
                UpdateHeight();
            }

            private List<Rectangle> TabBounds()
            {
                List<Rectangle> bounds = new List<Rectangle>();
                int x = LogicalToDeviceUnits(8);
                int padding = LogicalToDeviceUnits(24);
                int gap = LogicalToDeviceUnits(4);
                foreach (ViewPage page in owner.Pages)
                {
                    int w = TextRenderer.MeasureText(page.Text ?? "", selectedFont).Width + padding;
                    bounds.Add(new Rectangle(x, 0, w, Height - 1));
                    x += w + gap;
                }
                return bounds;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int index = TabBounds().FindIndex(r => r.Contains(e.Location));
                if (index != hoverIndex)
                {
                    hoverIndex = index;
                    Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hoverIndex = -1;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                int index = TabBounds().FindIndex(r => r.Contains(e.Location));
                if (index >= 0)
                {
                    owner.SelectTab(owner.Pages[index]);
                }
            }

            protected override bool IsInputKey(Keys keyData)
            {
                return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                int index = owner.Pages.IndexOf(owner.SelectedPage);
                if (e.KeyCode == Keys.Right && index < owner.Pages.Count - 1)
                {
                    owner.SelectTab(owner.Pages[index + 1]);
                }
                else if (e.KeyCode == Keys.Left && index > 0)
                {
                    owner.SelectTab(owner.Pages[index - 1]);
                }
            }

            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);
                Invalidate();
            }

            protected override void OnLostFocus(EventArgs e)
            {
                base.OnLostFocus(e);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(BackColor);

                using (Pen line = new Pen(Theme.CardBorder))
                {
                    g.DrawLine(line, 0, Height - 1, Width, Height - 1);
                }

                List<Rectangle> bounds = TabBounds();
                for (int i = 0; i < owner.Pages.Count; i++)
                {
                    ViewPage page = owner.Pages[i];
                    bool selected = page == owner.SelectedPage;
                    Rectangle r = bounds[i];

                    if (i == hoverIndex && !selected)
                    {
                        using (SolidBrush hover = new SolidBrush(ColorTranslator.FromHtml("#F5F5F5")))
                        {
                            int inset = LogicalToDeviceUnits(4);
                            g.FillRectangle(hover, r.X, r.Y + inset, r.Width, r.Height - 2 * inset);
                        }
                    }

                    TextRenderer.DrawText(g, page.Text, selected ? selectedFont : normalFont, r,
                        selected ? Theme.Text : Theme.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                    if (selected)
                    {
                        using (SolidBrush accent = new SolidBrush(Theme.Accent))
                        {
                            int side = LogicalToDeviceUnits(6);
                            int thickness = LogicalToDeviceUnits(3);
                            g.FillRectangle(accent, r.X + side, r.Bottom + 1 - thickness, r.Width - 2 * side, thickness);
                        }

                        if (Focused && ShowFocusCues)
                        {
                            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(r, -LogicalToDeviceUnits(2), -LogicalToDeviceUnits(6)));
                        }
                    }
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    selectedFont.Dispose();
                    normalFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
