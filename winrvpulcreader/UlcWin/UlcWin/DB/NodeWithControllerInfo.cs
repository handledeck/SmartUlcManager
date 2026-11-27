using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UlcWin.DB
{
  using System;
  using Dapper;

  public class NodeWithControllerInfo
  {
    public int Id { get; set; }
    public string Name { get; set; }
    public int? ParentId { get; set; }
    public double? Light { get; set; }
    public double? Letit { get; set; }
    public double? Longit { get; set; }
    public string Comments { get; set; }
    public string IpAddress { get; set; }
    public string PhoneNum { get; set; }
    public DateTime? CurrentTime { get; set; }
    public string Body { get; set; }
    public int? UnitTypeId { get; set; }
    public int? Rs_stat { get; set; }
    public UlcCfg UlcConfig { get; set; }
  }

}
