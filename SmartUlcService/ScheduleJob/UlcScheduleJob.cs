using Quartz;
using Quartz.Impl;
using Quartz.Logging;
using SmartUlcService.ini;
using SmartUlcService.NLogs;
using SmartUlcService.Service;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WindowsService1;
using WorkerService1;

namespace SmartUlcService.ScheduleJob
{
  public class UlcScheduleJob
  {
    private const string DEFAULT_SCHEDULE_CRON = "0 0/10 * * * ?";

    ISchedulerFactory __schedulerFactory = null;
    IScheduler __scheduler = null;
    public IJobDetail __jDtCron = null;
    public ITrigger __tgrCron = null;
    public string __schedule;
    public bool __first_time_running = false;
    public CancellationToken __stoppingToken;
    public InterviewService __interviewService;

    public UlcScheduleJob(string schedule, CancellationToken stoppingToken)
    {
      // >>> ИЗМЕНЕНО: если из ConfigIni пришёл null — не падаем,
      //     а подставляем дефолт (NormalizeSchedule в ConfigIni обычно
      //     уже это делает, но защита не помешает).
      this.__schedule = string.IsNullOrWhiteSpace(schedule)
        ? DEFAULT_SCHEDULE_CRON
        : schedule;

      __stoppingToken = stoppingToken;
      __interviewService = new InterviewService(Program.__configIni);
    }

    public void Stop()
    {
      Program.__service_run = false;
      __scheduler.Shutdown(false);
    }

    public async Task Start()
    {
      LogProvider.IsDisabled = true;
      __schedulerFactory = new StdSchedulerFactory();
      __scheduler = await __schedulerFactory.GetScheduler();

      var jobDataMap = new JobDataMap((IDictionary<string, object>)new Dictionary<string, object>
      {
        { "scheduler", this }
      });

      // --- Первичный (one-shot) джоб ---
      IJobDetail jDtIm = JobBuilder.Create<UlcScedilerJob>()
          .WithIdentity("jDtIm")
          .SetJobData(jobDataMap)
          .Build();

      ITrigger tgrIm = TriggerBuilder.Create()
          .WithIdentity("tgrIm")
          .StartNow()
          .WithSimpleSchedule(x => x.WithRepeatCount(0))
          .Build();

      await __scheduler.ScheduleJob(jDtIm, tgrIm);

      // --- Периодический джоб по cron ---
      __jDtCron = JobBuilder.Create<UlcScedilerJob>()
          .SetJobData(jobDataMap)
          .WithIdentity("jDtCron")
          .Build();

      // >>> ИЗМЕНЕНО: __schedule уже нормализован в ConfigIni (10 -> 0 0/10 * * * ?).
      //     Здесь — только страховка на случай прямого вызова конструктора
      //     в обход ConfigIni (например, в тестах).
      if (string.IsNullOrWhiteSpace(__schedule))
      {
        __schedule = DEFAULT_SCHEDULE_CRON;
        UlcSrvLog.Logger.Warn($"[Schedule] schedule пуст, используется дефолт: {__schedule}");
      }
      __schedule = __schedule.Trim();

      if (!CronExpression.IsValidExpression(__schedule))
      {
        UlcSrvLog.Logger.Error(
          $"Некорректное cron-выражение: '{__schedule}', используется дефолт");
        __schedule = DEFAULT_SCHEDULE_CRON;
      }

      __tgrCron = TriggerBuilder.Create()
          .ForJob(__jDtCron)
          .WithIdentity("UlcTrigger")
          .WithCronSchedule(__schedule, x => x
              .WithMisfireHandlingInstructionDoNothing())
          .Build();

      Program.__service_run = true;

      await __scheduler.Start();
    }

    internal class UlcScedilerJob : IJob
    {
      async Task IJob.Execute(IJobExecutionContext context)
      {
        try
        {
          UlcScheduleJob c = (UlcScheduleJob)context.MergedJobDataMap["scheduler"];

          if (Program.__intWait > 0)
          {
            UlcSrvLog.Logger.Info("Ожидание окончания опроса");
            return;
          }
          else if (c.__first_time_running)
          {
            UlcSrvLog.Logger.Info("Опрос устройств по расписанию");
          }

          Program.__cout_request = 0;
          Interlocked.Increment(ref Program.__intWait);
          UlcSrvLog.Logger.Info("...............Старт расписания опроса...................");

          if (!c.__first_time_running)
          {
            UlcSrvLog.Logger.Info("Первичный опрос устройств");
          }

          Task t = new Task(() =>
          {
            c.__interviewService.RunService(c.__stoppingToken);
            Interlocked.Decrement(ref Program.__intWait);
          });
          t.Start();

          if (!c.__first_time_running)
          {
            c.__first_time_running = true;
            await context.Scheduler.Clear();
            await context.Scheduler.ScheduleJob(c.__jDtCron, c.__tgrCron);
          }
        }
        catch (Exception q)
        {
          UlcSrvLog.Logger.Info(q, "Ошибка службы");
        }
      }
    }
  }
}