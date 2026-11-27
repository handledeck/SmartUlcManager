using InterUlc.CurCfg;
using InterUlc.Db;
using InterUlc.Drivers;
using InterUlc.Logs;
using InterUlc.UlcCfg;
using ServiceStack.OrmLite;
using SmartUlcService.ini;
using SmartUlcService.NLogs;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Net.Sockets;
using System.Runtime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UlcWin.Drivers;
using WindowsService1;

namespace SmartUlcService.Service
{
  public class InterviewService
  {
    ConfigIni __configIni;
    public InterviewService(ConfigIni configIni)
    {
      __configIni = configIni;

    }

    public void RunService(CancellationToken stoppingToken)
    {
      try
      {

        DbReader db = new DbReader(__configIni.IpDb, __configIni.UserDb, __configIni.UserPwdDb);// uset.DbIp, uset.DbUser, uset.Db
        UlcSrvLog.Logger.Info("Начало опроса {0}", DateTime.Now);
        db.ServiceDbData();
        //db.CheckRvpForStatistics();
        //List<DbReqestNotTrue> lltest = ReadEvent();
        //GetNotTrueItems(lltest, db);
        
        //db.DeactivateStaleMeters();
        List<DbReqestNotTrue> ll = db.ReadNotTrueItems(__configIni.DeepArch);
        if (ll != null)
        {
          UlcSrvLog.Logger.Info("Недоставерных данных по устройствам: {0}", ll.Count);
          GetNotTrueItems(ll, db);
          UlcSrvLog.Logger.Info("Успешно опрошено по устройствам: {0}", Program.__cout_ulc_request);
        }
        List<MeterValue> meterValues = db.GetNotTrueMeters();
        if (meterValues != null)
        {
          UlcSrvLog.Logger.Info("Недоставерных данных по счетчикам: {0}", meterValues.Count);
          GetNotTrueItemsMeters(meterValues, db);
          UlcSrvLog.Logger.Info("Успешно опрошено по счетчикам: {0}", Program.__cout_ulc_meters);
        }
        //List<RsNotTrue> lst_rs = db.GetNotTruerRS485();
        //if (lst_rs != null)
        //{
        //  UlcSrvLog.Logger.Info("Недоставерных данных по RS-485: {0}", lst_rs.Count);
        //  GetNotTrueItemsRs(lst_rs, db);
        //  UlcSrvLog.Logger.Info("Успешно опрошено по RS-485: {0}", Program.__cout_ulc_rs485);
        //}

        ////UlcSrvLog.Logger.Info(string.Format("Опрошено:{0}", Worker.__cout_request.ToString()));

        ////GetNotTrueItemsRs(rsNotTrueDatas, db);
        ////GetNotTrueItems(ll, db, uset, cowr);
        UlcSrvLog.Logger.Info("Окончание опроса:{0}", DateTime.Now);
      }
      catch (Exception exp)
      {
        UlcSrvLog.Logger.Error(exp.Message);
      }
    }

    static List<DbReqestNotTrue> ReadEvent()
    {
      ///select* from main_ctrlevent mc where mc.ctrl_id = 15456 and mc.event_time > '2023-01-06' order by mc.event_time
      //TcpClient client = GetConnection("172.22.130.143", 10251);
      //    Exception exp;
      DbReqestNotTrue dbReqestNotTrue = new DbReqestNotTrue();
      dbReqestNotTrue.ip_address = "172.22.133.136"; //15482
      dbReqestNotTrue.id = 15327;
      dbReqestNotTrue.unit_type_id = 1;
      List<DbReqestNotTrue> lstDevice = new List<DbReqestNotTrue>();
      lstDevice.Add(dbReqestNotTrue);
      //dbReqestNotTrue = new DbReqestNotTrue();
      //dbReqestNotTrue.ip_address = "172.22.133.8"; //15482
      //dbReqestNotTrue.id = 15456;
      //dbReqestNotTrue.unit_type_id = 1;
      //lstDevice.Add(dbReqestNotTrue);
      return lstDevice;
      //List<Log> log = ParceLog.GetLogIP(client.GetStream(), out exp);

      //if (log != null)
      //{
      //lstDevice.Add(new DbReqestNotTrue() { ID = 14667,Logs=log });
      //db.WriteEventMessage(lstDevice);
      //item.Logs = log;

      //}
    }

    static List<Task> LstUncomp = null;
    static void RemoveTask(Task tsk)
    {
      lock (__lstTaskUpdate)
      {
        try
        {
          if (!__lstTaskUpdate.Remove(tsk))
          {
            if (LstUncomp == null)
              LstUncomp = new List<Task>();
            LstUncomp.Add(tsk);
          }
        }
        catch (Exception exp)
        {

        }
      }
    }

    public static TcpClient GetConnection(string host, int port)
    {
      TcpClient client = new TcpClient();
      IAsyncResult result = client.BeginConnect(host, port, null, null);
      bool state = result.AsyncWaitHandle.WaitOne(5000);
      if (!state)
        return null;
      else return client;
    }

    static List<Task> __lstTaskUpdate = null;
    static List<Task> __lstTaskRunner = null;
    void GetNotTrueItems(List<DbReqestNotTrue> lstDevice, DbReader db)
    {
      try
      {
        Program.__cout_ulc_request = 0;
        LstUncomp = null;

        const int maxParallel = 200;

        using (var semaphore = new SemaphoreSlim(maxParallel, maxParallel))
        {
          var tasks = new List<Task>(lstDevice.Count);

          foreach (var item in lstDevice)
          {
            var captured = item;
            tasks.Add(Task.Run(async () =>
            {
              await semaphore.WaitAsync().ConfigureAwait(false);
              TcpClient client = null;
              try
              {
                client = GetConnection(captured.ip_address, 10251);
                if (client == null)
                  throw new Exception($"Error connect to:{captured.ip_address}");

                var cfg = new CurrentCfg();
                string msg;
                bool result = cfg.GetConfigIP(client, captured.ip_address, out msg);
                if (result)
                {
                  captured.message = msg;
                  //captured.UlcCnfg = UlcCfg.TryExtarctFromMsg(msg);
                  Interlocked.Increment(ref Program.__cout_ulc_request);
                  Console.WriteLine(Program.__cout_ulc_request);
                  // UlcSrvLog.Logger.Info($"Опрошено норм {Program.__cout_ulc_request}");
                  //System.Diagnostics.Debug.WriteLine(Program.__cout_ulc_request.ToString());
                }

                //if (captured.unit_type_id == 1 && captured.UlcCnfg != null &&
                //    captured.UlcCnfg.LOGSLVL != EnumLogs.LOG_LVL.logNONE)
                //{
                //  NetworkStream stream = client.GetStream();
                //  stream.ReadTimeout = 3000;
                //  List<Log> log = ParceLog.GetLogIP(stream, captured.id, out Exception exp);
                //  if (log != null)
                //    captured.logs = log;
                //}

              }
              catch (Exception exp)
              {
                //UlcSrvLog.Logger.Error(exp);
              }
              finally
              {
                client?.Close();
                semaphore.Release();
              }
            }

            ));
          }

          Task.WaitAll(tasks.ToArray());
        }

        UlcSrvLog.Logger.Info("Обновление базы данных контроллеров");
        //db.InsertCfgMsg(lstDevice);
        db.BulkInsert(lstDevice);
        UlcSrvLog.Logger.Info("Обновление базы данных статистики");
        db.WriteStatistic();
        //db.SeptStatictics();
      }
      catch (Exception exp)
      {
        UlcSrvLog.Logger.Error(exp);
      }
    }

    //void GetNotTrueItemsRs(List<RsNotTrueData> lstDevice, DbReader db)
    //{
    //  Program.__cout_ulc_rs485 = 0;
    //  try
    //  {
    //    LstUncomp = null;
    //    int all = lstDevice.Count;
    //    __lstTaskUpdate = new List<Task>();
    //    __lstTaskRunner = new List<Task>();
    //    var iner = Task.Factory.StartNew(() =>
    //    {
    //      foreach (var item in lstDevice)
    //      {
    //        item.EvtItemRunComplite = RemoveTask;
    //        Task tsk = new Task(() =>
    //        {
    //          TcpClient client = null;
    //          try
    //          {
    //            client = GetConnection(item.ip_address, 10251);
    //            if (client == null)
    //              throw new Exception(string.Format("Error connect to:{0}", item.ip_address));
    //            CurrentCfg cfg = null;
    //            cfg = new CurrentCfg();
    //            string msg = string.Empty;
    //            bool result = false;
    //            result = cfg.GetConfigIP(client, item.ip_address, out msg);
    //            if (result)
    //            {
    //              item.Message = msg;
    //              item.UlcCnfg = UlcCfg.TryExtarctFromMsg(msg);
    //              if (item.UlcCnfg!=null) {
    //                if ((item.UlcCnfg.CDIN >> 7) == 1)
    //                {
    //                  item.is_true = true;
    //                  Interlocked.Increment(ref Program.__cout_ulc_rs485);
    //                }
    //              }
    //            }
    //            //Interlocked.Increment(ref Worker.__cout_request);
    //          }
    //          catch (Exception exp)
    //          {
    //          }
    //          finally
    //          {
    //            if (client != null)
    //            {
    //              client.Close();
    //            }
    //            item.EvtItemRunComplite(item.OwnerTask);
    //          }
    //        });
    //        item.OwnerTask = tsk;
    //        __lstTaskRunner.Add(tsk);
    //      }
    //      for (int i = 0; i < __lstTaskRunner.Count; i++)
    //      {
    //        if (!Program.__service_run)
    //          return;
    //        if (__lstTaskUpdate.Count < 100)
    //        {
    //          lock (__lstTaskUpdate)
    //          {
    //            __lstTaskUpdate.Add(__lstTaskRunner[i]);
    //            __lstTaskRunner[i].Start();

    //          }
    //        }
    //        while (__lstTaskUpdate.Count == 100)
    //        {
    //          Thread.Sleep(1);
    //        }
    //      }
    //      while (__lstTaskUpdate.Count != 0)
    //      {
    //        Thread.Sleep(100);
    //      }
    //    });
    //    iner.Wait();
    //    UlcSrvLog.Logger.Info("Обновление базы данных по RS-485");
    //    db.UpdateMsgRs(lstDevice);
    //  }

    //  catch (Exception exp)
    //  {
    //    UlcSrvLog.Logger.Error(exp);
    //  }
    //}



    void GetNotTrueItemsMeters(List<MeterValue> lstDevice, DbReader db)
    {
      Program.__cout_ulc_meters = 0;

      // ограничиваем реальную конкурентность: 10 одновременных TCP-сессий
      const int MAX_CONCURRENCY = 100;

      try
      {
        LstUncomp = null;

        using (var semaphore = new SemaphoreSlim(MAX_CONCURRENCY, MAX_CONCURRENCY))
        {
          var tasks = new List<Task>(lstDevice.Count);

          foreach (var item in lstDevice)
          {
            var localItem = item; // защита от захвата переменной цикла

            tasks.Add(Task.Run(async () =>
            {
              await semaphore.WaitAsync().ConfigureAwait(false);
              TcpClient client = null;
              try
              {
                if (!Program.__service_run)
                  return;

                client = GetConnection(localItem.ip, 10250);
                if (client == null)
                  throw new Exception(string.Format("Error connect to:{0}", localItem.ip));

                MeterAllValues meterAllValues = null;

                if (localItem.meter_type.Contains("СЕ102") || localItem.meter_type.Contains("CE102"))
                  meterAllValues = EnMera102.GetSumAllValue(localItem.meter_factory, client);
                else if (localItem.meter_type.Contains("МЭС-3"))
                  meterAllValues = Mes3.GetSumAllValue(localItem.meter_factory, client);
                else if (localItem.meter_type.Contains("Аист-3-W32"))
                  meterAllValues = Aist2W3.GetSumAllValue(localItem.meter_factory, client);
                else if (localItem.meter_type.Contains("СС"))
                  meterAllValues = Granelectro.GetSumAllValue(localItem.meter_factory, client);
                else if (localItem.meter_type.Contains("СЕ318") || localItem.meter_type.Contains("CE318") ||
                         localItem.meter_type.Contains("СЕ208") || localItem.meter_type.Contains("CE208"))
                  meterAllValues = EnMera318BY.GetSumAllValue(localItem.meter_factory, client);
                else if (localItem.meter_type.Contains("СЕ301") || localItem.meter_type.Contains("CE301"))
                  meterAllValues = EnMera301BY.GetSumAllValue(localItem.meter_factory, client);
                else
                  throw new Exception("неизвестный тип счётчика: " + localItem.meter_type);

                if (meterAllValues == null)
                  throw new Exception("ошибка получения данных");

                localItem.value = Math.Round(meterAllValues.EnergySumDay.Value, 2);
                localItem.value_month = Math.Round(meterAllValues.EnergySumMonth.Value, 2);
                localItem.is_true = true;
                localItem.date_time = DateTime.Now;

                Interlocked.Increment(ref Program.__cout_ulc_meters);
                Console.WriteLine($"{Program.__cout_ulc_meters}");
              }
              catch (Exception exp)
              {
                // не глотаем молча — логируем хотя бы на Debug/Info
                //UlcSrvLog.Logger.Debug($"Опрос {localItem.ip} ({localItem.meter_type}): {exp.Message}");
                localItem.is_true = false;
              }
              finally
              {
                if (client != null)
                  client.Close();
                semaphore.Release();
              }
            }));
          }

          // ждём все задачи (не блокируя поток синхронно внутри Task)
          Task.WaitAll(tasks.ToArray());
        }

        UlcSrvLog.Logger.Info("Обновление базы данных по счетчикам");
        //db.UpdateMetersValue(lstDevice);
        db.BulkInsertMeter(lstDevice);
      }
      catch (Exception exp)
      {
        //UlcSrvLog.Logger.Error(exp);
      }
    }
  }
}
