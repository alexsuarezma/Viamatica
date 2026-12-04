using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Members.Members.Dto;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Members.Members
{
    /// <summary>Socios (tabla <c>member</c>), sólo Asesor. La identificación es única, cifrada e inmutable (S-36, S-39).</summary>
    [AbpAuthorize(PermissionNames.Pages_Members_Members)]
    public class MemberAppService : ProjectAppServiceBase, IMemberAppService
    {
        private static readonly Regex IdentificationPattern = new("^[0-9]{10,13}$");

        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IRepository<Plan> _planRepository;
        private readonly IRepository<Payment> _paymentRepository;
        private readonly IRepository<MembershipPaymentMethodChange> _changeRepository;
        private readonly IRepository<Attention.Tickets.Attention> _attentionRepository;
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly MemberManager _memberManager;
        private readonly MembershipManager _membershipManager;
        private readonly MembershipReadModel _membershipReadModel;
        private readonly TicketReadModel _ticketReadModel;

        public MemberAppService(
            IRepository<Member> memberRepository,
            IRepository<Membership> membershipRepository,
            IRepository<Plan> planRepository,
            IRepository<Payment> paymentRepository,
            IRepository<MembershipPaymentMethodChange> changeRepository,
            IRepository<Attention.Tickets.Attention> attentionRepository,
            IRepository<Ticket> ticketRepository,
            MemberManager memberManager,
            MembershipManager membershipManager,
            MembershipReadModel membershipReadModel,
            TicketReadModel ticketReadModel)
        {
            _memberRepository = memberRepository;
            _membershipRepository = membershipRepository;
            _planRepository = planRepository;
            _paymentRepository = paymentRepository;
            _changeRepository = changeRepository;
            _attentionRepository = attentionRepository;
            _ticketRepository = ticketRepository;
            _memberManager = memberManager;
            _membershipManager = membershipManager;
            _membershipReadModel = membershipReadModel;
            _ticketReadModel = ticketReadModel;
        }

        /// <summary>Filtro: contiene en nombres; si son 10–13 dígitos, igualdad sobre la identificación cifrada.</summary>
        public async Task<PagedResultDto<MemberListDto>> GetAll(GetMembersInput input)
        {
            var query = _memberRepository.GetAll().WhereIf(input.IsActive.HasValue, m => m.IsActive == input.IsActive);
            var filter = input.Filter?.Trim();
            if (!string.IsNullOrEmpty(filter))
            {
                if (IdentificationPattern.IsMatch(filter))
                {
                    var identification = Identification.Create(filter);
                    query = query.Where(m => m.Identification == identification);
                }
                else
                {
                    var lower = filter.ToLower();
                    query = query.Where(m => m.FirstName.ToLower().Contains(lower) || m.LastName.ToLower().Contains(lower));
                }
            }

            var total = await query.CountAsync();
            var members = await query.OrderBy(m => m.LastName).ThenBy(m => m.FirstName).PageBy(input).ToListAsync();
            var ids = members.Select(m => m.Id).ToList();
            var current = await (from ms in _membershipRepository.GetAll()
                                 join p in _planRepository.GetAll() on ms.PlanId equals p.Id
                                 where ids.Contains(ms.MemberId) &&
                                       (ms.StatusId == MembershipStatusIds.Active || ms.StatusId == MembershipStatusIds.PlanChange)
                                 select new { ms.MemberId, p.Name, ms.StatusId, ms.EndDate }).ToListAsync();

            return new PagedResultDto<MemberListDto>(total, members.Select(m =>
            {
                var c = current.FirstOrDefault(x => x.MemberId == m.Id);
                return new MemberListDto
                {
                    Id = m.Id,
                    FullName = m.FirstName + " " + m.LastName,
                    FirstName = m.FirstName,
                    LastName = m.LastName,
                    Identification = m.Identification.Value,
                    Email = m.Email,
                    Phone = m.Phone.Value,
                    IsActive = m.IsActive,
                    CurrentPlanName = c?.Name,
                    CurrentMembershipStatusId = c?.StatusId,
                    CurrentMembershipEndDate = c?.EndDate
                };
            }).ToList());
        }

        public async Task<CreateOrEditMemberDto> GetForEdit(EntityDto<int> input) =>
            ToEditDto(await _memberRepository.GetAsync(input.Id), new CreateOrEditMemberDto());

        public async Task<MemberDto> GetByIdentification(GetByIdentificationInput input)
        {
            if (!Identification.IsValid(input.Identification))
            {
                return null;
            }

            var identification = Identification.Create(input.Identification);
            var member = await _memberRepository.FirstOrDefaultAsync(m => m.Identification == identification);
            return member == null ? null : await ToDtoAsync(member);
        }

        public async Task<MemberHistoryDto> GetHistory(EntityDto<int> input)
        {
            var member = await _memberRepository.GetAsync(input.Id);
            var memberships = await _membershipRepository.GetAll().Where(m => m.MemberId == input.Id)
                .OrderByDescending(m => m.StartDate).ThenByDescending(m => m.Id).ToListAsync();
            var membershipIds = memberships.Select(m => m.Id).ToList();
            var payments = await _paymentRepository.GetAll().Where(p => p.MemberId == input.Id)
                .OrderByDescending(p => p.PaymentDate).ToListAsync();
            var changes = await _changeRepository.GetAll().Where(c => membershipIds.Contains(c.MembershipId))
                .OrderByDescending(c => c.ChangeTime).ToListAsync();
            var attentions = await _attentionRepository.GetAll().Where(a => a.MemberId == input.Id)
                .OrderByDescending(a => a.StartTime).ToListAsync();
            var ticketIds = attentions.Select(a => a.TicketId).Distinct().ToList();
            var codes = await _ticketRepository.GetAll().Where(t => ticketIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Code);

            return new MemberHistoryDto
            {
                Member = await ToDtoAsync(member),
                Memberships = await _membershipReadModel.ToDtosAsync(memberships),
                Payments = await _membershipReadModel.ToDtosAsync(payments),
                PaymentMethodChanges = await _membershipReadModel.ToDtosAsync(changes),
                Attentions = await _ticketReadModel.ToDtosAsync(attentions, codes)
            };
        }

        public async Task<MemberDto> CreateOrEdit(CreateOrEditMemberDto input)
        {
            Member member;
            if (input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Members_Members_Edit);
                member = await _memberManager.UpdateAsync(input.Id.Value, ToDetails(input));
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Members_Members_Create);
                member = await _memberManager.RegisterAsync(Identification.Create(input.Identification), ToDetails(input));
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            return await ToDtoAsync(member);
        }

        [AbpAuthorize(PermissionNames.Pages_Members_Members_ChangeStatus)]
        public async Task<MemberDto> ChangeStatus(ChangeMemberStatusInput input)
        {
            var member = await _memberRepository.GetAsync(input.Id);
            if (input.IsActive)
            {
                member.Activate();
            }
            else
            {
                member.Deactivate();
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            return await ToDtoAsync(member);
        }

        [AbpAuthorize(PermissionNames.Pages_Members_Members_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            await _memberManager.DeleteAsync(input.Id);
        }

        /// <summary>Convierte el DTO en VO (valida formato de teléfonos) y en los datos del socio.</summary>
        public static MemberDetails ToDetails(CreateOrEditMemberDto input) => new(
            input.FirstName,
            input.LastName,
            input.BirthDate,
            input.Email,
            MobilePhone.Create(input.Phone),
            input.Address,
            EmergencyContact.Create(input.EmergencyContactName, MobilePhone.Create(input.EmergencyContactPhone)));

        private async Task<MemberDto> ToDtoAsync(Member member)
        {
            var dto = ToEditDto(member, new MemberDto());
            dto.FullName = member.FirstName + " " + member.LastName;
            dto.RegistrationDate = member.RegistrationDate;
            dto.IsActive = member.IsActive;
            dto.CurrentMembership = await _membershipReadModel.ToDtoAsync(await _membershipManager.GetCurrentAsync(member.Id));
            return dto;
        }

        private static T ToEditDto<T>(Member member, T dto) where T : CreateOrEditMemberDto
        {
            dto.Id = member.Id;
            dto.FirstName = member.FirstName;
            dto.LastName = member.LastName;
            dto.Identification = member.Identification.Value;
            dto.BirthDate = member.BirthDate;
            dto.Email = member.Email;
            dto.Phone = member.Phone.Value;
            dto.Address = member.Address;
            dto.EmergencyContactName = member.EmergencyContact.Name;
            dto.EmergencyContactPhone = member.EmergencyContact.Phone.Value;
            return dto;
        }
    }
}
