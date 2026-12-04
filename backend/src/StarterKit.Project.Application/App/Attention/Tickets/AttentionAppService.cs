using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets.Dto;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>Atención al socio (tabla <c>attention</c>), sólo Asesor. Las escrituras exigen sesión de punto activa (S-27).</summary>
    [AbpAuthorize(PermissionNames.Pages_Attention_Attentions)]
    public class AttentionAppService : ProjectAppServiceBase, IAttentionAppService
    {
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly IRepository<Attention> _attentionRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;
        private readonly IRepository<AttentionType, string> _typeRepository;
        private readonly AttentionManager _attentionManager;
        private readonly TicketManager _ticketManager;
        private readonly TicketReadModel _readModel;
        private readonly IBusinessClock _businessClock;

        public AttentionAppService(
            IRepository<Ticket> ticketRepository,
            IRepository<Attention> attentionRepository,
            IRepository<UserDesk> userDeskRepository,
            IRepository<AttentionType, string> typeRepository,
            AttentionManager attentionManager,
            TicketManager ticketManager,
            TicketReadModel readModel,
            IBusinessClock businessClock)
        {
            _ticketRepository = ticketRepository;
            _attentionRepository = attentionRepository;
            _userDeskRepository = userDeskRepository;
            _typeRepository = typeRepository;
            _attentionManager = attentionManager;
            _ticketManager = ticketManager;
            _readModel = readModel;
            _businessClock = businessClock;
        }

        /// <summary>Turnos pendientes de hoy en el punto del asesor, por orden de emisión (S-32).</summary>
        public async Task<ListResultDto<QueueItemDto>> GetMyQueue()
        {
            var userId = AbpSession.GetUserId();
            var assignment = await _userDeskRepository.FirstOrDefaultAsync(ud => ud.UserId == userId);
            if (assignment == null)
            {
                return new ListResultDto<QueueItemDto>();
            }

            var today = _businessClock.Today;
            var now = Clock.Now;
            var types = await _typeRepository.GetAll().ToDictionaryAsync(t => t.Id, t => t.Description);
            var tickets = await _ticketRepository.GetAll()
                .Where(t => t.DeskId == assignment.DeskId && t.BusinessDate == today &&
                            t.Attentions.All(a => a.StatusId == AttentionStatusIds.Pending))
                .OrderBy(t => t.IssuedTime)
                .ToListAsync();

            return new ListResultDto<QueueItemDto>(tickets.Select(t => new QueueItemDto
            {
                TicketId = t.Id,
                Code = t.Code,
                AttentionTypeId = t.AttentionTypeId,
                AttentionTypeDescription = types.GetValueOrDefault(t.AttentionTypeId),
                IssuedTime = t.IssuedTime,
                WaitingMinutes = (int)Math.Max(0, (now - t.IssuedTime).TotalMinutes)
            }).ToList());
        }

        /// <summary>Turno que el asesor tiene en atención, o null.</summary>
        public async Task<TicketDetailDto> GetCurrent()
        {
            var userId = AbpSession.GetUserId();
            var current = await _attentionRepository.FirstOrDefaultAsync(a =>
                a.AdvisorUserId == userId && a.StatusId == AttentionStatusIds.InProgress);
            return current == null ? null : await TicketDtoAsync(current.TicketId);
        }

        public async Task<PagedResultDto<AttentionDto>> GetAll(GetAttentionsInput input)
        {
            var userId = AbpSession.GetUserId();
            var fromDate = input.From ?? _businessClock.Today;
            var toDate = input.To ?? fromDate;

            var query = from a in _attentionRepository.GetAll()
                        join t in _ticketRepository.GetAll() on a.TicketId equals t.Id
                        where a.AdvisorUserId == userId && t.BusinessDate >= fromDate && t.BusinessDate <= toDate
                        select new { Attention = a, t.Code, t.IssuedTime };
            query = query
                .WhereIf(input.MemberId.HasValue, x => x.Attention.MemberId == input.MemberId)
                .WhereIf(input.StatusId.HasValue, x => x.Attention.StatusId == input.StatusId)
                .WhereIf(!string.IsNullOrWhiteSpace(input.AttentionTypeId), x => x.Attention.AttentionTypeId == input.AttentionTypeId);

            var total = await query.CountAsync();
            var rows = await query.OrderByDescending(x => x.IssuedTime).PageBy(input).ToListAsync();
            var codes = rows.GroupBy(r => r.Attention.TicketId).ToDictionary(g => g.Key, g => g.First().Code);
            return new PagedResultDto<AttentionDto>(total, await _readModel.ToDtosAsync(rows.Select(r => r.Attention).ToList(), codes));
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Attentions_Create)]
        public async Task<AttentionDto> Start(StartAttentionInput input)
        {
            var attention = await _attentionManager.StartAsync(input.TicketId, AbpSession.GetUserId());
            return await SavedAsync(input.TicketId, attention.Id);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Attentions_Edit)]
        public async Task<AttentionDto> IdentifyMember(IdentifyMemberInput input)
        {
            var ticketId = await TicketIdOfAsync(input.AttentionId);
            await _attentionManager.IdentifyMemberAsync(ticketId, input.AttentionId, AbpSession.GetUserId(), input.MemberId);
            return await SavedAsync(ticketId, input.AttentionId);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Attentions_Create)]
        public async Task<AttentionDto> AddProcess(AddProcessInput input)
        {
            var attention = await _attentionManager.AddProcessAsync(input.TicketId, input.AttentionTypeId, AbpSession.GetUserId());
            return await SavedAsync(input.TicketId, attention);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Attentions_Edit)]
        public async Task<AttentionDto> Complete(EntityDto<int> input)
        {
            var ticketId = await TicketIdOfAsync(input.Id);
            await _attentionManager.CompleteAsync(ticketId, input.Id, AbpSession.GetUserId());
            return await SavedAsync(ticketId, input.Id);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Attentions_Edit)]
        public async Task<AttentionDto> Annul(AnnulAttentionInput input)
        {
            var ticketId = await TicketIdOfAsync(input.AttentionId);
            await _attentionManager.AnnulAsync(ticketId, input.AttentionId, AbpSession.GetUserId(), input.Reason);
            return await SavedAsync(ticketId, input.AttentionId);
        }

        private async Task<int> TicketIdOfAsync(int attentionId) => (await _attentionRepository.GetAsync(attentionId)).TicketId;

        private async Task<AttentionDto> SavedAsync(int ticketId, int attentionId)
        {
            await CurrentUnitOfWork.SaveChangesAsync();
            return (await TicketDtoAsync(ticketId)).Attentions.Single(a => a.Id == attentionId);
        }

        private async Task<AttentionDto> SavedAsync(int ticketId, Attention created)
        {
            await CurrentUnitOfWork.SaveChangesAsync();
            return await SavedAsync(ticketId, created.Id);
        }

        private async Task<TicketDetailDto> TicketDtoAsync(int ticketId)
        {
            var ticket = await _ticketManager.GetWithAttentionsAsync(ticketId);
            return (await _readModel.ToDtosAsync(new[] { ticket })).Single();
        }
    }
}
