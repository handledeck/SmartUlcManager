using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UlcWin.DB
{
  public class CtrlNodeDto
  {
    public long CtrlId { get; set; }
    public string IpAddress { get; set; }
    public string Name { get; set; }
    public DateTime CurrentTime { get; set; }
    public string Imei { get; set; }
    public int Signal { get; set; }
    public int Cdout { get; set; }
    public int Ras { get; set; }
    public string Techn { get; set; }
    public long Trafc { get; set; }

    public bool Active { get; set; }
    public bool Rs_Stat { get; set; }
    public int UnitTypeId { get; set; }
  }
}
