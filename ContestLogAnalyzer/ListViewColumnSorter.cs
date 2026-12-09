using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Sorts a details ListView by the column whose header was clicked; a second
    /// click on the same column reverses the order. The header shows the sort
    /// arrow. Text columns sort A to Z first, number columns highest first.
    ///
    /// Rows whose Tag is a ListViewColumnSorter.Message (status lines such as
    /// "Log scoring complete.") are not data: they stay above the data rows,
    /// newest first, as they were added.
    /// </summary>
    internal class ListViewColumnSorter : IComparer
    {
        /// <summary>
        /// The Tag of a status line. Sequence orders the lines, newest first.
        /// </summary>
        internal sealed class Message
        {
            private static long next;

            public long Sequence { get; } = ++next;
        }

        private readonly ListView listView;
        private readonly Func<ListViewItem, int, string> sortText;
        private readonly int tieColumn;

        public int Column { get; private set; } = -1;
        public SortOrder Order { get; private set; } = SortOrder.None;

        /// <param name="listView">The list to sort.</param>
        /// <param name="sortText">The text to sort a row by in a column, or null for the cell text.</param>
        /// <param name="tieColumn">The column that orders rows that are equal in the sorted column.</param>
        private ListViewColumnSorter(ListView listView, Func<ListViewItem, int, string> sortText, int tieColumn)
        {
            this.listView = listView;
            this.sortText = sortText;
            this.tieColumn = tieColumn;
        }

        /// <summary>
        /// Make the list sortable by clicking a column header.
        /// </summary>
        public static ListViewColumnSorter Attach(ListView listView, Func<ListViewItem, int, string> sortText = null, int tieColumn = 0)
        {
            ListViewColumnSorter sorter = new ListViewColumnSorter(listView, sortText, tieColumn);
            listView.ColumnClick += sorter.ListView_ColumnClick;
            return sorter;
        }

        private void ListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == Column)
            {
                Order = Order == SortOrder.Ascending ? SortOrder.Descending : SortOrder.Ascending;
            }
            else
            {
                Column = e.Column;
                // numbers read best highest first, text A to Z
                Order = IsNumberColumn(e.Column) ? SortOrder.Descending : SortOrder.Ascending;
            }

            // setting the sorter sorts; rows added later go into place
            if (listView.ListViewItemSorter != this)
            {
                listView.ListViewItemSorter = this;
            }
            else
            {
                listView.Sort();
            }

            ShowSortArrow();
        }

        public int Compare(object x, object y)
        {
            ListViewItem a = (ListViewItem)x;
            ListViewItem b = (ListViewItem)y;

            Message messageA = a.Tag as Message;
            Message messageB = b.Tag as Message;

            if (messageA != null || messageB != null)
            {
                if (messageA == null)
                {
                    return 1;
                }

                if (messageB == null)
                {
                    return -1;
                }

                return messageB.Sequence.CompareTo(messageA.Sequence);
            }

            string textA = TextOf(a, Column);
            string textB = TextOf(b, Column);
            int result;

            if (TryNumber(textA, out double numberA) && TryNumber(textB, out double numberB))
            {
                result = numberA.CompareTo(numberB);
            }
            else
            {
                result = string.Compare(textA, textB, StringComparison.CurrentCultureIgnoreCase);
            }

            if (result == 0 && Column != tieColumn)
            {
                // ties in the order of the tie column, A to Z
                result = string.Compare(TextOf(a, tieColumn), TextOf(b, tieColumn), StringComparison.CurrentCultureIgnoreCase);
                return result;
            }

            return Order == SortOrder.Descending ? -result : result;
        }

        private string TextOf(ListViewItem item, int column)
        {
            if (sortText != null)
            {
                return sortText(item, column) ?? "";
            }

            return column < item.SubItems.Count ? item.SubItems[column].Text : "";
        }

        private static bool TryNumber(string text, out double number)
        {
            return double.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out number);
        }

        /// <summary>
        /// A column is a number column when every data row has a number in it.
        /// </summary>
        private bool IsNumberColumn(int column)
        {
            bool any = false;

            foreach (ListViewItem item in listView.Items)
            {
                if (item.Tag is Message)
                {
                    continue;
                }

                if (!TryNumber(TextOf(item, column), out _))
                {
                    return false;
                }

                any = true;
            }

            return any;
        }

        #region Sort arrow in the header

        private const int LVM_GETHEADER = 0x101F;
        private const int HDM_GETITEM = 0x120B;
        private const int HDM_SETITEM = 0x120C;
        private const int HDI_FORMAT = 0x0004;
        private const int HDF_SORTDOWN = 0x0200;
        private const int HDF_SORTUP = 0x0400;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct HDITEM
        {
            public int mask;
            public int cxy;
            public IntPtr pszText;
            public IntPtr hbm;
            public int cchTextMax;
            public int fmt;
            public IntPtr lParam;
            public int iImage;
            public int iOrder;
            public uint type;
            public IntPtr pvFilter;
            public uint state;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessageItem(IntPtr hWnd, int msg, IntPtr wParam, ref HDITEM lParam);

        private void ShowSortArrow()
        {
            if (!listView.IsHandleCreated)
            {
                return;
            }

            IntPtr header = SendMessage(listView.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);

            for (int i = 0; i < listView.Columns.Count; i++)
            {
                HDITEM item = new HDITEM { mask = HDI_FORMAT };
                SendMessageItem(header, HDM_GETITEM, (IntPtr)i, ref item);

                item.fmt &= ~(HDF_SORTUP | HDF_SORTDOWN);

                if (i == Column)
                {
                    item.fmt |= Order == SortOrder.Ascending ? HDF_SORTUP : HDF_SORTDOWN;
                }

                SendMessageItem(header, HDM_SETITEM, (IntPtr)i, ref item);
            }
        }

        #endregion
    }
}
