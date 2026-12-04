using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Dashboard.Dto;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;

namespace StarterKit.Project.App.Dashboard
{
    /// <summary>Indicadores del Admin (contrato §7.1). Los cálculos viven en las funciones <c>fn_dashboard_*</c>.</summary>
    [AbpAuthorize(PermissionNames.Pages_Dashboard)]
    public class DashboardAppService : ProjectAppServiceBase, IDashboardAppService
    {
        private readonly IDashboardQueries _queries;
        private readonly IBusinessClock _businessClock;
        private readonly IRepository<Ticket> _ticketRepository;

        public DashboardAppService(IDashboardQueries queries, IBusinessClock businessClock, IRepository<Ticket> ticketRepository)
        {
            _queries = queries;
            _businessClock = businessClock;
            _ticketRepository = ticketRepository;
        }

        public async Task<UserIndicatorsDto> GetUserIndicators()
        {
            var rows = await _queries.GetUserIndicatorsAsync(Clock.Now);
            return new UserIndicatorsDto
            {
                Total = rows.Sum(r => r.Total),
                Active = rows.Sum(r => r.Active),
                Inactive = rows.Sum(r => r.Inactive),
                Pending = rows.Sum(r => r.Pending),
                Rejected = rows.Sum(r => r.Rejected),
                Blocked = rows.Sum(r => r.Blocked),
                LockedOut = rows.Sum(r => r.LockedOut),
                WithActiveSession = rows.Sum(r => r.WithSession),
                WithoutActiveSession = rows.Sum(r => r.WithoutSession),
                ByRole = rows.Select(r => new RoleIndicatorDto
                {
                    RoleName = r.RoleName,
                    Total = r.Total,
                    Active = r.Active,
                    Inactive = r.Inactive,
                    Pending = r.Pending,
                    Rejected = r.Rejected,
                    Blocked = r.Blocked,
                    LockedOut = r.LockedOut,
                    WithActiveSession = r.WithSession
                }).ToList()
            };
        }

        /// <summary>Por punto; el desglose por tipo de atención se calcula aquí (no lo cubre <c>fn_dashboard_desk_indicators</c>).</summary>
        public async Task<ListResultDto<DeskIndicatorDto>> GetDeskIndicators(DateRangeInput input)
        {
            var (from, to) = input.Resolve(_businessClock.Today);
            var rows = await _queries.GetDeskIndicatorsAsync(from, to);
            var byType = await _ticketRepository.GetAll()
                .Where(t => t.BusinessDate >= from && t.BusinessDate <= to)
                .GroupBy(t => new { t.DeskId, t.AttentionTypeId })
                .Select(g => new { g.Key.DeskId, g.Key.AttentionTypeId, Count = g.Count() })
                .ToListAsync();

            return new ListResultDto<DeskIndicatorDto>(rows.Select(r => new DeskIndicatorDto
            {
                DeskId = r.DeskId,
                DeskName = r.DeskName,
                IsActive = r.IsActive,
                AssignedAdvisors = r.AssignedAdvisors,
                HasOpenSession = r.HasOpenSession,
                TicketsIssued = r.TicketsIssued,
                TicketsAttended = r.TicketsAttended,
                TicketsInProgress = r.TicketsInProgress,
                TicketsAnnulled = r.TicketsAnnulled,
                TicketsPending = r.TicketsPending,
                AvgWaitMinutes = r.AvgWaitMinutes,
                AvgAttentionMinutes = r.AvgAttentionMinutes,
                ByAttentionType = byType.Where(b => b.DeskId == r.DeskId)
                    .Select(b => new AttentionTypeCountDto { AttentionTypeId = b.AttentionTypeId, Count = b.Count })
                    .ToList()
            }).ToList());
        }

        public async Task<StaffIndicatorsDto> GetStaffIndicators(DateRangeInput input)
        {
            var (from, to) = input.Resolve(_businessClock.Today);
            var rows = await _queries.GetStaffIndicatorsAsync(from, to);
            return new StaffIndicatorsDto
            {
                Advisors = rows.Where(r => r.RoleName == StaticRoleNames.Tenants.Advisor).Select(r => new AdvisorIndicatorDto
                {
                    UserId = r.UserId,
                    UserName = r.UserName,
                    FullName = r.FullName,
                    StatusId = r.StatusId,
                    DeskName = r.DeskName,
                    HasActiveSession = r.HasActiveSession,
                    AttentionsCompleted = r.AttentionsCompleted,
                    AttentionsAnnulled = r.AttentionsAnnulled,
                    AvgAttentionMinutes = r.AvgAttentionMinutes
                }).ToList(),
                Supervisors = rows.Where(r => r.RoleName == StaticRoleNames.Tenants.Supervisor).Select(r => new SupervisorIndicatorDto
                {
                    UserId = r.UserId,
                    UserName = r.UserName,
                    FullName = r.FullName,
                    StatusId = r.StatusId,
                    HasActiveSession = r.HasActiveSession,
                    TicketsIssued = r.TicketsIssued,
                    UsersCreated = r.UsersCreated,
                    UsersPending = r.UsersPending
                }).ToList()
            };
        }
    }
}
