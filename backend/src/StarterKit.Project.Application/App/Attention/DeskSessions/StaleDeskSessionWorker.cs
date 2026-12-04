using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.Threading.BackgroundWorkers;
using Abp.Threading.Timers;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    /// <summary>
    /// Cada 5 min cierra las sesiones de punto sin heartbeat por más de 15 min (<c>sp_close_stale_desk_sessions</c>, S-26).
    /// El <c>UPDATE</c> del procedimiento no pasa por el interceptor de auditoría, así que el cierre se registra aquí.
    /// </summary>
    public class StaleDeskSessionWorker : PeriodicBackgroundWorkerBase, ISingletonDependency
    {
        public const int PeriodMilliseconds = 5 * 60 * 1000;

        private readonly IIocResolver _iocResolver;

        public StaleDeskSessionWorker(AbpTimer timer, IIocResolver iocResolver)
            : base(timer)
        {
            _iocResolver = iocResolver;
            Timer.Period = PeriodMilliseconds;
        }

        [UnitOfWork]
        protected override void DoWork()
        {
            using var maintenance = _iocResolver.ResolveAsDisposable<IDeskSessionMaintenance>();
            Abp.Threading.AsyncHelper.RunSync(() =>
                maintenance.Object.CloseStaleAsync((int)DeskSession.AbandonedAfter.TotalMinutes));
            Logger.Info("Cierre periódico de sesiones de punto abandonadas ejecutado");
        }
    }
}
