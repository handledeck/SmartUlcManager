using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UlcWin.DB
{
  public class ActiveNodeCurrentDto
  {
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public DateTime? CurrentTime { get; set; }
    public string Body { get; set; }
    public int Signal { get; set; }
    public int UnitTypeId { get; set; }
  }
}
