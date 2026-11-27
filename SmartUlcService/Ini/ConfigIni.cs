using IniParser.Parser;
using Quartz;                    // >>> ДОБАВЛЕНО: для CronExpression.IsValidExpression
using SmartUlcService.NLogs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace SmartUlcService.ini
{
  public class ConfigIni
  {
    const string __ini_file = "UlcSrvSettings.ini";
    string __ini_path_file = string.Empty;

    // >>> ДОБАВЛЕНО: дефолты вынесены в константы,
    //     чтобы "0 0/10 * * * ?" не дублировалось в нескольких местах
    private const string DEFAULT_SCHEDULE_CRON = "0 0/10 * * * ?";
    private const int DEFAULT_SCHEDULE_MIN = 10;
    private const int DEFAULT_DEEP_ARCH_MIN = 30;

    public string IpDb { get; set; }
    public int Port { get; set; }
    public string UserDb { get; set; }
    public string UserPwdDb { get; set; }
    public string Scheduler { get; set; }
    public string DeepArch{ get; set; }

    public static string AssemblyDirectory
    {
      get
      {
        string codeBase = Assembly.GetExecutingAssembly().CodeBase;
        UriBuilder uri = new UriBuilder(codeBase);
        string path = Uri.UnescapeDataString(uri.Path);
        return Path.GetDirectoryName(path);
      }
    }

    public ConfigIni()
    {
      this.__ini_path_file = AssemblyDirectory + "\\" + __ini_file;
      ReadIniFile();
    }

    void ReadIniFile()
    {
      try
      {
        if (!File.Exists(this.__ini_path_file))
        {
          UlcSrvLog.Logger.Error(string.Format(
            "Не найден файл настройки {0}. Создаю новый по умолчанию.", this.__ini_path_file));
          WriteIniSrv(this.__ini_path_file);
        }
        else
        {
          StreamReader s = new StreamReader(this.__ini_path_file, false);
          IniDataParser p = new IniDataParser();
          IniParser.FileIniDataParser fileIniDataParser = new IniParser.FileIniDataParser();
          var iData = fileIniDataParser.ReadData(s);
          this.IpDb = iData["DB"]?.GetKeyData("ip")?.Value;
          this.Port = int.Parse(iData["DB"]?.GetKeyData("port")?.Value);
          this.UserDb = iData["DBUser"]?.GetKeyData("user")?.Value;
          this.UserPwdDb = iData["DBUser"].GetKeyData("password")?.Value;
          this.DeepArch = iData["Schedule"].GetKeyData("deep_arch")?.Value==null? "30": this.DeepArch = iData["Schedule"].GetKeyData("deep_arch")?.Value;
          // >>> ИЗМЕНЕНО: читаем сырое значение и нормализуем в cron
          string rawSchedule = iData["Schedule"]?.GetKeyData("schedule")?.Value;
          this.Scheduler = NormalizeSchedule(rawSchedule);
          s.Close();
        }
      }
      catch (Exception exc)
      {
        UlcSrvLog.Logger.Error(exc.Message);

        // >>> ДОБАВЛЕНО: гарантируем валидный Scheduler даже при ошибке чтения,
        //     иначе UlcScheduleJob получит null и упадёт
        if (string.IsNullOrWhiteSpace(this.Scheduler))
          this.Scheduler = DEFAULT_SCHEDULE_CRON;
      }
    }

    /// <summary>
    /// Приводит значение из ini к валидному cron-выражению Quartz.
    /// Поддерживает:
    ///   "10"               -> "0 0/10 * * * ?"   (каждые 10 минут)
    ///   "5"                -> "0 0/5 * * * ?"    (каждые 5 минут)
    ///   "0 0/10 * * * ?"   -> без изменений
    ///   "0 0 3 * * ?"      -> без изменений      (ежедневно в 03:00)
    /// Пустое / вне 1..59 / невалидный cron -> DEFAULT_SCHEDULE_CRON.
    /// </summary>
    private static string NormalizeSchedule(string raw)
    {
      if (string.IsNullOrWhiteSpace(raw))
      {
        UlcSrvLog.Logger.Warn(
          $"[Schedule] schedule не задан, используется по умолчанию: {DEFAULT_SCHEDULE_CRON}");
        return DEFAULT_SCHEDULE_CRON;
      }

      raw = raw.Trim();

      // Вариант «просто число минут»
      if (int.TryParse(raw, out int minutes))
      {
        if (minutes < 1 || minutes > 59)
        {
          UlcSrvLog.Logger.Error(
            $"[Schedule] schedule='{raw}' вне диапазона 1..59 минут, " +
            $"используется дефолт: {DEFAULT_SCHEDULE_CRON}");
          return DEFAULT_SCHEDULE_CRON;
        }

        string cron = $"0 0/{minutes} * * * ?";
        UlcSrvLog.Logger.Info(
          $"[Schedule] schedule='{minutes}' интерпретирован как '{cron}' (каждые {minutes} мин)");
        return cron;
      }

      // Вариант «полное cron-выражение»
      if (CronExpression.IsValidExpression(raw))
        return raw;

      UlcSrvLog.Logger.Error(
        $"[Schedule] некорректное значение schedule='{raw}', " +
        $"используется дефолт: {DEFAULT_SCHEDULE_CRON}");
      return DEFAULT_SCHEDULE_CRON;
    }

    void WriteIniSrv(string pathFPath)
    {
      StreamWriter s = new StreamWriter(pathFPath, false);
      IniParser.Model.SectionData db = new IniParser.Model.SectionData("DB");
      IniParser.Model.IniData iniDb = new IniParser.Model.IniData();
      db.Comments.Add("Section Ip address and port  for connection DB");
      db.Keys.AddKey("ip", "127.0.0.1");
      db.Keys.AddKey("port", "5432");
      iniDb.Sections.Add(db);

      IniParser.Model.SectionData dbUser = new IniParser.Model.SectionData("DBUser");
      IniParser.Model.IniData iniUser = new IniParser.Model.IniData();
      dbUser.Comments.Add("Section for user and password for connection DB");
      dbUser.Keys.AddKey("user", "postgres");
      dbUser.Keys.AddKey("password", "root");
      iniDb.Sections.Add(dbUser);

      IniParser.Model.SectionData schedule = new IniParser.Model.SectionData("Schedule");
      // >>> ИЗМЕНЕНО: подсказка пользователю + дефолт в минутах, а не в cron
      schedule.Comments.Add("Section for schedule");
      schedule.Comments.Add("schedule = интервал опроса в минутах (число 1..59),");
      schedule.Comments.Add("           либо полное cron-выражение Quartz");
      schedule.Comments.Add("           (например: 0 0 3 * * ? — ежедневно в 03:00).");
      schedule.Comments.Add("           Пусто/ошибка -> дефолт 10 минут.");
      schedule.Keys.AddKey("schedule", DEFAULT_SCHEDULE_MIN.ToString());
      schedule.Keys.AddKey("deep_arch", DEFAULT_DEEP_ARCH_MIN.ToString());
      iniDb.Sections.Add(schedule);

      IniParser.FileIniDataParser fileIniDataParser = new IniParser.FileIniDataParser();
      fileIniDataParser.WriteData(s, iniDb);
      s.Flush();
      s.Close();
    }
  }
}