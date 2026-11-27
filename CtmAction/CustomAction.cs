using DB;
using InterUlc.Db;
using Microsoft.Deployment.WindowsInstaller;
using Npgsql;
using ServiceStack.OrmLite.Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using UlcWin;

namespace CtmAction
{
  public enum EnumRole
  {
    READ = 0,
    READ_WRITE,
    FULL
  }

  public class PSql
  {
    public string db_address { get; set; }
    public int db_port { get; set; }
    public string db_user { get; set; }
    public string db_pwd { get; set; }
  }

  public class CustomActions
  {
    const string DB_NAME = "ctrl_mon_dev";
    const string SCHEMA_FILE = "schema_dump.sql";
    //const string UPDATE_FILE = "update.sql";
    const string INI_FILE_NAME = "UlcSrvSettings.ini";

    // ---------------------------------------------------------------------
    //  Роли и гранты
    // ---------------------------------------------------------------------
    const string __role_read_only =
      "CREATE ROLE ulc_read WITH NOSUPERUSER NOCREATEDB NOCREATEROLE " +
      "NOINHERIT NOLOGIN NOREPLICATION NOBYPASSRLS CONNECTION LIMIT -1;";

    const string __role_read_write =
      "CREATE ROLE ulc_read_write WITH NOSUPERUSER NOCREATEDB NOCREATEROLE " +
      "NOINHERIT NOLOGIN NOREPLICATION NOBYPASSRLS CONNECTION LIMIT -1;";

    const string __read_only =
      "GRANT SELECT,INSERT,UPDATE,DELETE ON ALL TABLES IN SCHEMA public TO ulc_read;" +
      " GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO ulc_read";

    const string __read_write =
      "GRANT SELECT,INSERT,UPDATE,DELETE ON ALL TABLES IN SCHEMA public TO ulc_read_write;" +
      " GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO ulc_read_write";

    public static PSql __pSql = new PSql();

    //[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    //static extern long WritePrivateProfileString(
    //    string section, string key, string value, string filePath);

    // =====================================================================
    //  INI
    // =====================================================================
    //static void WriteOrUpdateIniFile(string appDir, PSql pSql)
    //{
    //  if (string.IsNullOrWhiteSpace(appDir))
    //    throw new Exception("Не задана папка установки (APPDIR)");

    //  string iniPath = Path.Combine(appDir, INI_FILE_NAME);
    //  string dir = Path.GetDirectoryName(iniPath);

    //  // 1. Каталог должен существовать — иначе File.WriteAllText упадёт
    //  if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
    //    Directory.CreateDirectory(dir);

    //  // 2. Если файла нет (например, действие выполнилось раньше InstallFiles),
    //  //    создаём шаблон. Если файл уже поставлен MSI — не трогаем.
    //  if (!File.Exists(iniPath))
    //  {
    //    var sb = new StringBuilder();
    //    sb.AppendLine(";Section Ip address and port  for connection DB");
    //    sb.AppendLine("[DB]");
    //    sb.AppendLine("ip = " + pSql.db_address);
    //    sb.AppendLine("port = " + pSql.db_port);
    //    sb.AppendLine();
    //    sb.AppendLine(";Section for user and password for connection DB");
    //    sb.AppendLine("[DBUser]");
    //    sb.AppendLine("user = " + pSql.db_user);
    //    sb.AppendLine("password = " + pSql.db_pwd);
    //    sb.AppendLine();
    //    sb.AppendLine(";Section for schedule");
    //    sb.AppendLine("[Schedule]");
    //    sb.AppendLine("schedule = 0 1-59/5 * * * ?");

    //    File.WriteAllText(iniPath, sb.ToString(), Encoding.Default);
    //  }

    //  // 3. Обновляем ключи (идемпотентно)
    //  WritePrivateProfileString("DB", "ip", pSql.db_address, iniPath);
    //  WritePrivateProfileString("DB", "port", pSql.db_port.ToString(), iniPath);
    //  WritePrivateProfileString("DBUser", "user", pSql.db_user, iniPath);
    //  WritePrivateProfileString("DBUser", "password", pSql.db_pwd, iniPath);
    //}

    // =====================================================================
    //  MSI entry point
    // =====================================================================
    [CustomAction]
    public static ActionResult ActionInstallDB(Session session)
    {
      var path = session["APPDIR"];
      //Debugger.Launch();
      try
      {
        session.Log("Begin CustomAction1");
        __pSql = new PSql();
        int port = 0;
        if (!int.TryParse(session["DB_PORT"], out port))
          throw new Exception("Неправильный номер порта");

        __pSql.db_address = session["DB_ADDRESS"];
        __pSql.db_user = session["DB_USER"];
        __pSql.db_port = port;
        __pSql.db_pwd = session["DB_PWD"];

        Exception exp = null;
        if (!string.IsNullOrEmpty(session["DB_TEST"]))
        {
          if (session["DB_TEST"] == "1")
          {
            if (CheckDb(out exp) == 1) throw exp;
            MessageBox.Show("Соединение с БД успешно", "Информация",
              MessageBoxButtons.OK, MessageBoxIcon.Information);
          }
          else if (session["DB_TEST"] == "0")
          {
            if (CreateDb(session, out exp) == 1) throw exp;

            MessageBox.Show("БД успешно создана", "Информация",
              MessageBoxButtons.OK, MessageBoxIcon.Information);
            session["DB_RESULT"] = "1";

            //WriteOrUpdateIniFile(path, __pSql);
          }
        }
      }
      catch (Exception exp)
      {
        MessageBox.Show(exp.Message, "Ошибка",
          MessageBoxButtons.OK, MessageBoxIcon.Error);
        session["DB_RESULT"] = "0";
        return ActionResult.Failure;
      }

      return ActionResult.Success;
    }

    static int CheckDb(out Exception e)
    {
      e = null;
      return TryConnectDb(out e);
    }

    static int CreateDb(Session session, out Exception e)
    {
      e = null;
      return TryCreateDb(session, out e);
    }

    // =====================================================================
    //  Connection
    // =====================================================================
    static string BuildConnString(string database)
    {
      var csb = new NpgsqlConnectionStringBuilder
      {
        Host = __pSql.db_address,
        Port = __pSql.db_port,
        Username = __pSql.db_user,
        Password = __pSql.db_pwd,
        Database = database,
        Timeout = 15
      };
      return csb.ConnectionString;
    }

    static int TryConnectDb(out Exception exception)
    {
      exception = null;
      try
      {
        using (var conn = new NpgsqlConnection(BuildConnString("postgres")))
        {
          conn.Open();
          conn.ExecuteScalar<int>("SELECT 1");
          return 0;
        }
      }
      catch (Exception exp)
      {
        exception = exp;
        return 1;
      }
    }

    // =====================================================================
    //  Create / upgrade — MSI-версия (тонкая обёртка)
    // =====================================================================
    public static int TryCreateDb(Session session, out Exception exception)
    {
      return TryCreateDb(session["APPDIR"], out exception);
    }

    // =====================================================================
    //  Create / upgrade — основная (консоль / отладка / INI)
    // =====================================================================
    public static int TryCreateDb(string appDir, out Exception exception)
    {
      exception = null;
      try
      {
        // ---- 1. Создать БД, если её нет ----
        bool dbExists;
        using (var master = new NpgsqlConnection(BuildConnString("postgres")))
        {
          master.Open();
          dbExists = master.ExecuteScalar<bool>(
            "SELECT EXISTS(SELECT 1 FROM pg_database WHERE datname = @n)",
            new { n = DB_NAME });

          if (!dbExists)
            master.Execute("CREATE DATABASE \"" + DB_NAME + "\"");
        }

        // ---- 2. Схема (новая БД) или дельты (существующая) ----
        using (var db = new NpgsqlConnection(BuildConnString(DB_NAME)))
        {
          db.Open();
          using (var tx = db.BeginTransaction())
          {
            if (!dbExists)
            {
              string dump = LoadScriptFrom(appDir, SCHEMA_FILE);
              if (string.IsNullOrWhiteSpace(dump))
                throw new Exception("Не найден файл " + SCHEMA_FILE);
              db.Execute(dump, transaction: tx);
              tx.Commit();
            }
            //else
            //{
            //  string upd = LoadScriptFrom(appDir, UPDATE_FILE);
            //  if (!string.IsNullOrWhiteSpace(upd))
            //    db.Execute(upd, transaction: tx);
            //}
            
          }

          EnsureDefaultUser(db);
          CheckForRole("ulc_read", EnumRole.READ, db);
          CheckForRole("ulc_read_write", EnumRole.READ_WRITE, db);
        }

        EnsureUpdateFileExists(appDir);
        return 0;
      }
      catch (Exception ec)
      {
        exception = ec;
        return 1;
      }
    }

    static void EnsureDefaultUser(NpgsqlConnection db)
    {
      var mainUser = new MainUser
      {
        usr = "postgres",
        level = -1,
        comment = "общая запись",
        items = ""
      };
      mainUser.pwd = DBAuthUtils.Encrypt(mainUser.level.ToString(), mainUser.usr);

      int cnt = db.ExecuteScalar<int>(
        "SELECT count(*) FROM main_user WHERE usr = @u",
        new { u = __pSql.db_user });

      if (cnt == 0)
      {
        db.Execute(
          "INSERT INTO main_user(usr, pwd, items, comment, level) " +
          "VALUES(@usr, @pwd, @items, @comment, @level)", mainUser);
      }
    }

    static bool CheckForRole(string name, EnumRole role, NpgsqlConnection db)
    {
      bool exists = db.ExecuteScalar<bool>(
        "SELECT EXISTS(SELECT 1 FROM pg_catalog.pg_roles WHERE rolname = @n)",
        new { n = name });

      if (!exists)
        db.Execute(role == EnumRole.READ ? __role_read_only : __role_read_write);

      // GRANT — всегда (идемпотентно, догоняет новые таблицы)
      db.Execute(role == EnumRole.READ ? __read_only : __read_write);

      return !exists;
    }

    // =====================================================================
    //  Scripts
    // =====================================================================
    static string LoadScriptFrom(string appDir, string name)
    {
      var asm = Assembly.GetExecutingAssembly();

      // Точное совпадение по последнему сегменту имени: ".name"
      string resName = asm.GetManifestResourceNames()
        .FirstOrDefault(n => n.EndsWith("." + name, StringComparison.OrdinalIgnoreCase));

      string text = null;
      if (resName != null)
      {
        using (var s = asm.GetManifestResourceStream(resName))
        using (var r = new StreamReader(s))
          text = r.ReadToEnd();
      }
      else
      {
        string path = Path.Combine(appDir ?? ".", name);
        if (File.Exists(path))
          text = File.ReadAllText(path);
      }

      return CleanupSql(text ?? string.Empty);
    }

    /// <summary>
    /// Убирает psql-метакоманды и то, что Npgsql не понимает
    /// или что конфликтует с автоматически созданными объектами.
    /// </summary>
    static string CleanupSql(string sql)
    {
      if (string.IsNullOrEmpty(sql)) return string.Empty;
      var lines = sql.Replace("\r\n", "\n").Split('\n');
      var sb = new StringBuilder();
      foreach (var line in lines)
      {
        string t = line.TrimStart();

        if (t.StartsWith("\\restrict")) continue;
        if (t.StartsWith("\\unrestrict")) continue;
        if (t.StartsWith("SELECT pg_catalog.set_config")) continue;
        if (t.StartsWith("SET transaction_timeout")) continue;

        // public создаётся автоматически вместе с БД
        if (t.Equals("CREATE SCHEMA public;", StringComparison.OrdinalIgnoreCase)) continue;
        if (t.StartsWith("COMMENT ON SCHEMA public")) continue;

        sb.AppendLine(line);
      }
      return sb.ToString();
    }

    // =====================================================================
    //  update.sql — создаём с инструкцией
    // =====================================================================
    const string UPDATE_TEMPLATE =
@"-- ============================================================================
--  update.sql — ДЕЛЬТЫ СХЕМЫ БД
-- ============================================================================
--
--  НАЗНАЧЕНИЕ
--  ----------
--  Применяется установщиком ТОЛЬКО когда БД ctrl_mon_dev уже существует
--  (обновление), а не при первой установке.
--
--  Для ЧИСТОЙ установки используется schema_dump.sql (полный дамп).
--  Этот файл — только РАЗНИЦА между старой и новой схемой.
--
--  ПРАВИЛА
--  -------
--  1. Все команды должны быть ИДЕМПОТЕНТНЫМИ. Пример:
--         ALTER TABLE ... ADD COLUMN IF NOT EXISTS ...
--         CREATE INDEX IF NOT EXISTS ...
--         CREATE OR REPLACE FUNCTION ...
--         DROP TRIGGER IF EXISTS ...; CREATE TRIGGER ...
--         DO $$ BEGIN IF NOT EXISTS (...) THEN ... END IF; END $$;
--
--  2. Файл выполняется ПРИ КАЖДОЙ установке поверх существующей БД.
--     Поэтому команды должны быть безопасны при повторе.
--
--  3. Пустой файл (или только комментарии) = изменений нет.
--
--  4. После изменения схемы:
--       - пересоздай schema_dump.sql (полный дамп новой схемы);
--       - допиши сюда идемпотентную команду для изменения.
--
-- ============================================================================

-- ↓↓↓↓  ДЕЛЬТЫ НИЖЕ. ПУСТО = ИЗМЕНЕНИЙ НЕТ.  ↓↓↓↓
";

    static void EnsureUpdateFileExists(string appDir)
    {
      //if (string.IsNullOrWhiteSpace(appDir)) return;
      //string path = Path.Combine(appDir, UPDATE_FILE);
      //if (!File.Exists(path))
      //  File.WriteAllText(path, UPDATE_TEMPLATE, Encoding.UTF8);
    }

    // =====================================================================
    //  Отладка в консоли (без аргументов)
    // =====================================================================
    static void Main()
    {
      __pSql = new PSql
      {
        db_address = "localhost",
        db_user = "postgres",
        db_port = 5432,
        db_pwd = "pgp@ssdb"
      };

      string appDir = AppDomain.CurrentDomain.BaseDirectory;

      Console.WriteLine("Host = {0}", __pSql.db_address);
      Console.WriteLine("Port = {0}", __pSql.db_port);
      Console.WriteLine("User = {0}", __pSql.db_user);
      Console.WriteLine("DB   = {0}", DB_NAME);
      Console.WriteLine("Dir  = {0}", appDir);
      Console.WriteLine();

      Exception exp = null;

      Console.WriteLine("=== Проверка соединения ===");
      if (TryConnectDb(out exp) == 0)
      {
        Console.WriteLine("OK: соединение установлено");
      }
      else
      {
        Console.WriteLine("ОШИБКА: " + exp?.Message);
        Console.WriteLine(exp);
        Pause();
        return;
      }

      Console.WriteLine();
      Console.WriteLine("=== Создание/обновление БД ===");
      if (TryCreateDb(appDir, out exp) == 1)
      {
        Console.WriteLine("OK: БД создана/обновлена");
      }
      else
      {
        Console.WriteLine("ОШИБКА: " + exp?.Message);
        Console.WriteLine(exp);
        Pause();
        return;
      }

      Console.WriteLine();
      Console.WriteLine("Готово.");
      Pause();
    }

    static void Pause()
    {
      Console.WriteLine();
      Console.WriteLine("Нажмите Enter...");
      Console.ReadLine();
    }
  }
}