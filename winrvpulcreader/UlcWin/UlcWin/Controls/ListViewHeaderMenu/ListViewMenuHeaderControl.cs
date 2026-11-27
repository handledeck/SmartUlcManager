using BrightIdeasSoftware;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UlcWin.Controls.ListViewHeaderMenu
{
  public delegate void ColumnRightClickEvent(object sender, ColumnHeader e, Point point);
  public delegate void ListViewRightClickEvent(object sender);

  public partial class ListViewMenuHeaderControl : ListView
  {
    private readonly Dictionary<int, Rectangle> columns = new Dictionary<int, Rectangle>();
    public event ColumnRightClickEvent ColumnRightClick;
    public event ListViewRightClickEvent ListViewMouseRightClick;

    public ListViewMenuHeaderControl()
    {
      InitializeComponent();
      //OwnerDraw = true;

      DoubleBuffered = true;
      
      UpdateStyles();
      
    }

    protected override void OnHandleCreated(EventArgs e)
    {
      Debug.WriteLine($"SmallImageList: count={this.SmallImageList?.Images.Count ?? -1}, " +
                 $"size={this.SmallImageList?.ImageSize}, " +
                 $"StateImageList={(this.StateImageList == null ? "null" : "set")}");
      base.OnHandleCreated(e);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
      Debug.WriteLine($"[LstViewItm] OnHandleDestroyed hwnd={Handle}");
      Debug.WriteLine(Environment.StackTrace);   // ← стек вызовов
      base.OnHandleDestroyed(e);
    }

    public void BeginBulkUpdate()
    {
      if (!IsHandleCreated) CreateControl();
      //NativeMethods.SetRedraw(Handle, false);
      BeginUpdate();
    }

    public void EndBulkUpdate()
    {
      EndUpdate();
      //NativeMethods.SetRedraw(Handle, true);
      Invalidate();
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e)
    {
      e.DrawDefault = true;
      base.OnDrawItem(e);
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
      e.DrawDefault = true;
      base.OnDrawSubItem(e);
    }

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
      columns[e.ColumnIndex] = RectangleToScreen(e.Bounds);
      e.DrawDefault = true;
      base.OnDrawColumnHeader(e);
    }

    protected override void WndProc(ref Message m)
    {
      if (m.Msg == 0x7b) // WM_CONTEXTMENU
      {
        int lp = m.LParam.ToInt32();
        int x = (short)(lp & 0xFFFF);
        int y = (short)((lp >> 16) & 0xFFFF);
        if (x != -1 || y != -1)
        {
          foreach (var p in columns)
          {
            if (p.Value.Contains(new Point(x, y)))
            {
              ColumnRightClick?.Invoke(this, Columns[p.Key], new Point(x, y));
              break;
            }
          }
        }
      }
      else if (m.Msg == 0x204 || m.Msg == 0x205)
      {
        ListViewMouseRightClick?.Invoke(this);
      }
      base.WndProc(ref m);
    }

    public ListViewMenuHeaderControl(IContainer container) : this()
    {
      container.Add(this);
    }
  }

  // === Win32 для WM_SETREDRAW ===
  internal static class NativeMethods
  {
    public const int WM_SETREDRAW = 0x000B;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public static void SetRedraw(IntPtr hWnd, bool enable)
        => SendMessage(hWnd, WM_SETREDRAW,
                       enable ? new IntPtr(1) : IntPtr.Zero,
                       IntPtr.Zero);
  }

  // === Ваш исходный ListViewExtensions — восстановлен как был ===
  internal static class ListViewExtensions
  {
    [StructLayout(LayoutKind.Sequential)]
    public struct HDITEM
    {
      public int mask;
      public int cxy;
      [MarshalAs(UnmanagedType.LPTStr)]
      public string pszText;
      public IntPtr hbm;
      public int cchTextMax;
      public int fmt;
      public IntPtr lParam;
      public int iImage;
      public int iOrder;
      public uint type;
      public IntPtr pvFilter;
      public uint state;

      [Flags]
      public enum Mask
      {
        Format = 0x4,
      };

      [Flags]
      public enum Format
      {
        SortDown = 0x200,
        SortUp = 0x400,
      };
    };

    private const int HDM_FIRST = 0x1200;
    private const int LVM_FIRST = 0x1000;
    private const int HDM_GETITEMCOUNT = (HDM_FIRST + 0);
    private const int HDM_SETITEM = (HDM_FIRST + 4);
    private const int LVM_GETHEADER = (LVM_FIRST + 31);
    private const int HDM_GETITEM = (HDM_FIRST + 3);

    [DllImport("user32.dll", EntryPoint = "SendMessageA")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int wMsg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessage")]
    public static extern IntPtr SendMessageHDITEM(IntPtr hWnd, uint Msg, IntPtr wParam, ref HDITEM hdItem);

    public static void SetSortIcon(this ListView ListViewControl, int ColumnIndex, SortOrder Order)
    {
      IntPtr ColumnHeader = SendMessage(ListViewControl.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
      for (int ColumnNumber = 0; ColumnNumber <= ListViewControl.Columns.Count - 1; ColumnNumber++)
      {
        IntPtr ColumnPtr = new IntPtr(ColumnNumber);
        HDITEM item = new HDITEM();
        item.mask = (int)HDITEM.Mask.Format;
        SendMessageHDITEM(ColumnHeader, HDM_GETITEM, ColumnPtr, ref item);

        if (!(Order == SortOrder.None) && ColumnNumber == ColumnIndex)
        {
          switch (Order)
          {
            case SortOrder.Ascending:
              item.fmt &= ~(int)HDITEM.Format.SortDown;
              item.fmt |= (int)HDITEM.Format.SortUp;
              break;
            case SortOrder.Descending:
              item.fmt &= ~(int)HDITEM.Format.SortUp;
              item.fmt |= (int)HDITEM.Format.SortDown;
              break;
          }
        }
        else
        {
          item.fmt &= ~(int)HDITEM.Format.SortDown & ~(int)HDITEM.Format.SortUp;
        }

        SendMessageHDITEM(ColumnHeader, HDM_SETITEM, ColumnPtr, ref item);
      }
    }
  }
}