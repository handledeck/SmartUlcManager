using ServiceStack.DataAnnotations;
using System;
using UlcWin;

public class NodeControlDto
{
  // main_nodes mn
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
  public int? ParentId { get; set; }
  public bool Active { get; set; }

  // main_ctrlinfo mi
  public string IpAddress { get; set; }
  public int? UnitTypeId { get; set; }
  public string PhoneNum { get; set; }
  public int RS_Stat { get; set; }
  public string Comments { get; set; }
  public int IsLights { get; set; }
  public double Letit { get; set; }
  public double Longit { get; set; }
  // main_nodes p (parent)
  public string ParentName { get; set; }

  // main_ctrlcurrent mc
  public DateTime? CurrentTime { get; set; }
  public string Body { get; set; }

  [Ignore]
  public UlcCfg UlcConfig { get; set; }

  // COUNT(*) OVER()
  public long TotalCount { get; set; }
}