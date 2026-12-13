using ModulesApp.Models.BackgroundServices;
using ModulesApp.Models.BackgroundServices.Servicves;
using ModulesApp.Services.Data;
using Quartz;

namespace ModulesApp.Services;

public class BackgroundServiceManager
{
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly BackgroundServiceRepository _backgroundService;

    public BackgroundServiceManager(ISchedulerFactory schedulerFactory, BackgroundServiceRepository backgroundService)
    {
        _schedulerFactory = schedulerFactory;
        _backgroundService = backgroundService;
    }

    public async Task LaunchAsync()
    {
        var scheduler = await _schedulerFactory.GetScheduler();
        var services = await _backgroundService.GetAllAsync();
        foreach (var s in services)
        {
            if(s.Status == BackgroundServiceStatus.Active)
            {
                await ScheduleJobAsync(s, scheduler);
            }
        }
    }

    private async Task ScheduleJobAsync(DbBackgroundService service, IScheduler? scheduler = null)
    {
        scheduler ??= await _schedulerFactory.GetScheduler();
        if (await scheduler.CheckExists(new JobKey(service.Id.ToString(), "DefaultGroup")))
        {
            return;
        }
        JobBuilder builder = service.Type switch
        {
            BackgroundServiceType.Cron => JobBuilder.Create<CronBackgroundService>(),
            BackgroundServiceType.Goodwe => JobBuilder.Create<GoodweBackgroundService>(),
            BackgroundServiceType.Http => JobBuilder.Create<HttpBackgroundService>(),
            BackgroundServiceType.OteElectricityDam => JobBuilder.Create<OteElectricityDamBacgroundService>(),
            _ => JobBuilder.Create<CronBackgroundService>()
        };
        var newJob = builder.WithIdentity(service.Id.ToString(), "DefaultGroup").Build();

        var neWtrigger = TriggerBuilder.Create()
            .WithIdentity(service.Id.ToString())
            .ForJob(newJob)
            .WithCronSchedule(service.CronExpression, x => x.WithMisfireHandlingInstructionDoNothing())
            .Build();

        await scheduler.ScheduleJob(newJob, neWtrigger);
    }

    public async Task CreateServiceAsync(DbBackgroundService service)
    {
        service.Status = BackgroundServiceStatus.Active;
        await _backgroundService.AddAsync(service);
        await ScheduleJobAsync(service);
    }

    public async Task StartServiceAsync(DbBackgroundService service, IScheduler? scheduler = null)
    {
        scheduler ??= await _schedulerFactory.GetScheduler();
        if (await scheduler.CheckExists(new JobKey(service.Id.ToString(), "DefaultGroup")))
        {
            var state = await scheduler.GetTriggerState(new TriggerKey(service.Id.ToString()));
            if (state == TriggerState.Paused)
            {
                await scheduler.ResumeJob(new JobKey(service.Id.ToString(), "DefaultGroup"));
            }
        }
        else
        {
            await ScheduleJobAsync(service, scheduler);
        }
        service.Status = BackgroundServiceStatus.Active;
        await _backgroundService.UpdateAsync(service);
    }

    public async Task StopServiceAsync(DbBackgroundService service)
    {
        var scheduler = await _schedulerFactory.GetScheduler();
        if (await scheduler.CheckExists(new JobKey(service.Id.ToString(), "DefaultGroup")))
        {
            var key = new JobKey(service.Id.ToString(), "DefaultGroup");
            await scheduler.Interrupt(key);
            await scheduler.PauseJob(key);
        }
        service.Status = BackgroundServiceStatus.Paused;
        await _backgroundService.UpdateAsync(service);
    }

    public async Task DeleteServiceAsync(DbBackgroundService service)
    {
        // unschedule only after the delete succeeds, otherwise an active service would stop running
        await _backgroundService.DeleteAsync(service);
        await DeleteServiceFromSchedulerAsync(service);
    }

    public async Task UpdateServiceAsync(DbBackgroundService service)
    {
        await DeleteServiceFromSchedulerAsync(service);
        service.Status = BackgroundServiceStatus.Paused;
        await _backgroundService.UpdateAsync(service);
    }

    private async Task DeleteServiceFromSchedulerAsync(DbBackgroundService service)
    {
        var scheduler = await _schedulerFactory.GetScheduler();
        if (await scheduler.CheckExists(new JobKey(service.Id.ToString(), "DefaultGroup")))
        {
            var key = new JobKey(service.Id.ToString(), "DefaultGroup");
            await scheduler.Interrupt(key);
            await scheduler.DeleteJob(key);
        }
    }
}
