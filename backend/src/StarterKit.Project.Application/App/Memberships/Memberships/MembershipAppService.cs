using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships.Dto;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>
    /// Membresías (tabla <c>membership</c>), sólo Asesor. No hay Delete: la "D" del CRUD es <see cref="Cancel"/> (S-48).
    /// Las reglas están en <see cref="MembershipManager"/>.
    /// </summary>
    [AbpAuthorize(PermissionNames.Pages_Memberships_Memberships)]
    public class MembershipAppService : ProjectAppServiceBase, IMembershipAppService
    {
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IRepository<MembershipPaymentMethodChange> _changeRepository;
        private readonly MembershipManager _membershipManager;
        private readonly MemberManager _memberManager;
        private readonly MembershipReadModel _readModel;

        public MembershipAppService(
            IRepository<Membership> membershipRepository,
            IRepository<MembershipPaymentMethodChange> changeRepository,
            MembershipManager membershipManager,
            MemberManager memberManager,
            MembershipReadModel readModel)
        {
            _membershipRepository = membershipRepository;
            _changeRepository = changeRepository;
            _membershipManager = membershipManager;
            _memberManager = memberManager;
            _readModel = readModel;
        }

        public async Task<PagedResultDto<MembershipDto>> GetAll(GetMembershipsInput input)
        {
            var query = _membershipRepository.GetAll()
                .WhereIf(input.MemberId.HasValue, m => m.MemberId == input.MemberId)
                .WhereIf(!string.IsNullOrWhiteSpace(input.StatusId), m => m.StatusId == input.StatusId)
                .WhereIf(input.PlanId.HasValue, m => m.PlanId == input.PlanId);
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(m => m.StartDate).ThenByDescending(m => m.Id).PageBy(input).ToListAsync();
            return new PagedResultDto<MembershipDto>(total, await _readModel.ToDtosAsync(items));
        }

        public async Task<MembershipDto> Get(EntityDto<int> input) =>
            await _readModel.ToDtoAsync(await _membershipRepository.GetAsync(input.Id));

        /// <summary>Vigente del socio (la marca VEN si venció, S-46), o null.</summary>
        public async Task<MembershipDto> GetCurrentByMember(EntityDto<int> input) =>
            await _readModel.ToDtoAsync(await _membershipManager.GetCurrentAsync(input.Id));

        public async Task<ListResultDto<PaymentMethodChangeDto>> GetPaymentMethodChanges(EntityDto<int> input)
        {
            var changes = await _changeRepository.GetAll().Where(c => c.MembershipId == input.Id)
                .OrderByDescending(c => c.ChangeTime).ToListAsync();
            return new ListResultDto<PaymentMethodChangeDto>(await _readModel.ToDtosAsync(changes));
        }

        /// <summary>Socio (nuevo o existente) + membresía + pago inicial en una sola transacción (S-42).</summary>
        [AbpAuthorize(PermissionNames.Pages_Memberships_Memberships_Create)]
        public async Task<EnrollOutput> Enroll(EnrollInput input)
        {
            if (input.MemberId.HasValue == (input.Member != null))
            {
                throw new BusinessRuleException("EnrollMemberRequired");
            }

            var memberId = input.MemberId;
            if (!memberId.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Members_Members_Create);
                var member = await _memberManager.RegisterAsync(
                    Identification.Create(input.Member.Identification), MemberAppService.ToDetails(input.Member));
                await CurrentUnitOfWork.SaveChangesAsync();
                memberId = member.Id;
            }

            var (membership, payment) = await _membershipManager.EnrollAsync(memberId.Value, input.PlanId, input.PaymentMethodId);
            await CurrentUnitOfWork.SaveChangesAsync();
            return new EnrollOutput { MemberId = memberId.Value, Membership = await _readModel.ToDtoAsync(membership), PaymentId = payment.Id };
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Memberships_Edit)]
        public async Task<MembershipDto> ChangePlan(ChangePlanInput input)
        {
            var next = await _membershipManager.ChangePlanAsync(await CurrentMemberIdAsync(input.MembershipId), input.NewPlanId);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await _readModel.ToDtoAsync(next);
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Memberships_Edit)]
        public async Task<MembershipDto> ChangePaymentMethod(ChangePaymentMethodInput input)
        {
            await _membershipManager.ChangePaymentMethodAsync(
                await CurrentMemberIdAsync(input.MembershipId), input.PaymentMethodId, AbpSession.GetUserId());
            await CurrentUnitOfWork.SaveChangesAsync();
            return await Get(new EntityDto<int>(input.MembershipId));
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Memberships_ChangeStatus)]
        public async Task<MembershipDto> Cancel(CancelMembershipInput input)
        {
            var cancelled = await _membershipManager.CancelAsync(await CurrentMemberIdAsync(input.MembershipId), input.Reason);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await _readModel.ToDtoAsync(cancelled);
        }

        /// <summary>Socio de la membresía indicada, que debe ser su vigente. Lanza <c>MembershipNotCurrent</c>.</summary>
        private async Task<int> CurrentMemberIdAsync(int membershipId)
        {
            var membership = await _membershipRepository.GetAsync(membershipId);
            var current = await _membershipManager.GetCurrentAsync(membership.MemberId);
            if (current?.Id != membershipId)
            {
                throw new BusinessRuleException("MembershipNotCurrent");
            }

            return membership.MemberId;
        }
    }
}
