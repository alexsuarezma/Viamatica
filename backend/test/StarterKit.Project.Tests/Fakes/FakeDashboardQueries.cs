using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StarterKit.Project.App.Dashboard;

namespace StarterKit.Project.Tests.Fakes
{
    /// <summary>Sustituye a <c>SqlDashboardQueries</c>: listas configurables y registro de los argumentos recibidos.</summary>
    public class FakeDashboardQueries : IDashboardQueries
    {
        public List<UserIndicatorRow> UserIndicators { get; } = new();

        public List<DeskIndicatorRow> DeskIndicators { get; } = new();

        public List<StaffIndicatorRow> StaffIndicators { get; } = new();

        public DateTime? LastUtcNow { get; private set; }

        public (DateOnly From, DateOnly To)? LastRange { get; private set; }

        public Task<IReadOnlyList<UserIndicatorRow>> GetUserIndicatorsAsync(DateTime utcNow)
        {
            LastUtcNow = utcNow;
            return Task.FromResult<IReadOnlyList<UserIndicatorRow>>(UserIndicators);
        }

        public Task<IReadOnlyList<DeskIndicatorRow>> GetDeskIndicatorsAsync(DateOnly from, DateOnly to)
        {
            LastRange = (from, to);
            return Task.FromResult<IReadOnlyList<DeskIndicatorRow>>(DeskIndicators);
        }

        public Task<IReadOnlyList<StaffIndicatorRow>> GetStaffIndicatorsAsync(DateOnly from, DateOnly to)
        {
            LastRange = (from, to);
            return Task.FromResult<IReadOnlyList<StaffIndicatorRow>>(StaffIndicators);
        }
    }
}
