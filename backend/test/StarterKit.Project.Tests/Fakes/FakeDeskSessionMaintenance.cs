using System.Collections.Generic;
using System.Threading.Tasks;
using StarterKit.Project.App.Attention.DeskSessions;

namespace StarterKit.Project.Tests.Fakes
{
    /// <summary>Sustituye a <c>SqlDeskSessionMaintenance</c>: sólo registra las llamadas (el cierre real es SQL).</summary>
    public class FakeDeskSessionMaintenance : IDeskSessionMaintenance
    {
        public List<int> Calls { get; } = new();

        public Task CloseStaleAsync(int maxIdleMinutes)
        {
            Calls.Add(maxIdleMinutes);
            return Task.CompletedTask;
        }
    }
}
