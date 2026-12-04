using System.Threading.Tasks;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    /// <summary>
    /// Puerto: cierre masivo de sesiones de punto abandonadas (sin heartbeat durante más de
    /// <paramref name="maxIdleMinutes"/>; S-26). La implementación (<c>SqlDeskSessionMaintenance</c>) hace
    /// <c>CALL sp_close_stale_desk_sessions</c>. Lo usa el worker periódico.
    /// </summary>
    public interface IDeskSessionMaintenance
    {
        Task CloseStaleAsync(int maxIdleMinutes);
    }
}
