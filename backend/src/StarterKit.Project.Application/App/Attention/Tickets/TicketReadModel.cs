using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets.Dto;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>Arma los DTO de turnos y atenciones con sus nombres en lote (lo comparten Ticket y Attention AppService).</summary>
    public class TicketReadModel : ITransientDependency
    {
        private readonly IRepository<AttentionType, string> _typeRepository;
        private readonly IRepository<AttentionStatus> _statusRepository;
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Member> _memberRepository;

        public TicketReadModel(
            IRepository<AttentionType, string> typeRepository,
            IRepository<AttentionStatus> statusRepository,
            IRepository<FrontDesk> deskRepository,
            IRepository<User, long> userRepository,
            IRepository<Member> memberRepository)
        {
            _typeRepository = typeRepository;
            _statusRepository = statusRepository;
            _deskRepository = deskRepository;
            _userRepository = userRepository;
            _memberRepository = memberRepository;
        }

        public async Task<List<TicketDetailDto>> ToDtosAsync(IReadOnlyCollection<Ticket> tickets)
        {
            var lookups = await LoadAsync(tickets.SelectMany(t => t.Attentions).ToList(), tickets);
            return tickets.Select(t =>
            {
                var attentions = t.Attentions.OrderBy(a => a.Id).Select(a => ToDto(a, t.Code, lookups)).ToList();
                var lastWithAdvisor = attentions.LastOrDefault(a => a.AdvisorUserId.HasValue);
                return new TicketDetailDto
                {
                    Id = t.Id,
                    Code = t.Code,
                    BusinessDate = t.BusinessDate,
                    IssuedTime = t.IssuedTime,
                    AttentionTypeId = t.AttentionTypeId,
                    AttentionTypeDescription = lookups.Types.GetValueOrDefault(t.AttentionTypeId),
                    DeskId = t.DeskId,
                    DeskName = lookups.Desks.GetValueOrDefault(t.DeskId),
                    SupervisorUserId = t.SupervisorUserId,
                    SupervisorName = lookups.Users.GetValueOrDefault(t.SupervisorUserId),
                    Status = TicketStatusCodes.From(t.GetStatus()),
                    AdvisorName = lastWithAdvisor?.AdvisorName,
                    MemberFullName = attentions.LastOrDefault(a => a.MemberFullName != null)?.MemberFullName,
                    Attentions = attentions
                };
            }).ToList();
        }

        public async Task<List<AttentionDto>> ToDtosAsync(IReadOnlyCollection<Attention> attentions, IReadOnlyDictionary<int, string> ticketCodes)
        {
            var lookups = await LoadAsync(attentions, Array.Empty<Ticket>());
            return attentions.Select(a => ToDto(a, ticketCodes.GetValueOrDefault(a.TicketId), lookups)).ToList();
        }

        private static AttentionDto ToDto(Attention a, string ticketCode, Lookups lookups)
        {
            lookups.Statuses.TryGetValue(a.StatusId, out var status);
            return new AttentionDto
            {
                Id = a.Id,
                TicketId = a.TicketId,
                TicketCode = ticketCode,
                AttentionTypeId = a.AttentionTypeId,
                AttentionTypeDescription = lookups.Types.GetValueOrDefault(a.AttentionTypeId),
                StatusId = a.StatusId,
                StatusCode = status?.Code,
                StatusDescription = status?.Description,
                MemberId = a.MemberId,
                MemberFullName = a.MemberId.HasValue ? lookups.Members.GetValueOrDefault(a.MemberId.Value) : null,
                AdvisorUserId = a.AdvisorUserId,
                AdvisorName = a.AdvisorUserId.HasValue ? lookups.Users.GetValueOrDefault(a.AdvisorUserId.Value) : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                AnnulmentReason = a.AnnulmentReason
            };
        }

        private async Task<Lookups> LoadAsync(IReadOnlyCollection<Attention> attentions, IReadOnlyCollection<Ticket> tickets)
        {
            var userIds = attentions.Where(a => a.AdvisorUserId.HasValue).Select(a => a.AdvisorUserId.Value)
                .Concat(tickets.Select(t => t.SupervisorUserId)).Distinct().ToList();
            var memberIds = attentions.Where(a => a.MemberId.HasValue).Select(a => a.MemberId.Value).Distinct().ToList();
            var deskIds = tickets.Select(t => t.DeskId).Distinct().ToList();

            return new Lookups
            {
                Types = await _typeRepository.GetAll().ToDictionaryAsync(t => t.Id, t => t.Description),
                Statuses = await _statusRepository.GetAll().ToDictionaryAsync(s => s.Id),
                Desks = await _deskRepository.GetAll().Where(d => deskIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name),
                Users = await _userRepository.GetAll().Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.Name + " " + u.Surname),
                Members = await _memberRepository.GetAll().Where(m => memberIds.Contains(m.Id))
                    .ToDictionaryAsync(m => m.Id, m => m.FirstName + " " + m.LastName)
            };
        }

        private sealed class Lookups
        {
            public Dictionary<string, string> Types { get; init; }
            public Dictionary<int, AttentionStatus> Statuses { get; init; }
            public Dictionary<int, string> Desks { get; init; }
            public Dictionary<long, string> Users { get; init; }
            public Dictionary<int, string> Members { get; init; }
        }
    }
}
