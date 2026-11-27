using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UlcWin.Controls
{
  public class BufferedListView : ListView
  {
    public BufferedListView()
    {
      DoubleBuffered = true;
      SetStyle(ControlStyles.OptimizedDoubleBuffer
             | ControlStyles.AllPaintingInWmPaint, true);
    }
  }
}
