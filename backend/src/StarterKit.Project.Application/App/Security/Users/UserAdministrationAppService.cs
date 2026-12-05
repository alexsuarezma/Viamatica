using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Security.Users.Dto;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Users
{
    /// <summary>
    /// Administración de usuarios (tabla <c>user</c>, contrato §3.1). El Supervisor sólo ve y crea los suyos (quedan PEN);
    /// las reglas están en <see cref="UserAdministrationManager"/>.
    /// </summary>
    [AbpAuthorize(PermissionNames.Pages_Security_Users)]
    public class UserAdministrationAppService : ProjectAppServiceBase, IUserAdministrationAppService
    {
        private static readonly Regex Digits = new("^[0-9]{10,13}$");

        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<UserRole, long> _userRoleRepository;
        private readonly IRepository<UserStatus, string> _statusRepository;
        private readonly IRepository<UserSession, Guid> _sessionRepository;
        private readonly UserAdministrationManager _manager;

        public UserSessionManager UserSessionManager { get; set; }

        public UserAdministrationAppService(
            IRepository<User, long> userRepository,
            IRepository<Role> roleRepository,
            IRepository<UserRole, long> userRoleRepository,
            IRepository<UserStatus, string> statusRepository,
            IRepository<UserSession, Guid> sessionRepository,
            UserAdministrationManager manager)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _userRoleRepository = userRoleRepository;
            _statusRepository = statusRepository;
            _sessionRepository = sessionRepository;
            _manager = manager;
        }

        public async Task<PagedResultDto<UserListDto>> GetAll(GetUsersInput input)
        {
            var query = await VisibleUsersAsync();
            query = ApplyFilter(query, input.Filter)
                .WhereIf(!string.IsNullOrWhiteSpace(input.StatusId), u => u.StatusId == input.StatusId)
                .WhereIf(input.IsLockedOut == true, u => u.LockoutEndDateUtc > Clock.Now)
                .WhereIf(input.IsLockedOut == false, u => u.LockoutEndDateUtc == null || u.LockoutEndDateUtc <= Clock.Now);

            if (!string.IsNullOrWhiteSpace(input.RoleName))
            {
                var roleIds = _roleRepository.GetAll().Where(r => r.Name == input.RoleName).Select(r => r.Id);
                var userIds = _userRoleRepository.GetAll().Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId);
                query = query.Where(u => userIds.Contains(u.Id));
            }

            return await PageAsync(query, input);
        }

        public async Task<GetUserForEditOutput> GetForEdit(EntityDto<long> input)
        {
            var user = await GetVisibleUserAsync(input.Id);
            var row = (await ToListDtosAsync(new List<User> { user })).Single();

            return new GetUserForEditOutput
            {
                User = new CreateOrEditUserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Name = user.Name,
                    Surname = user.Surname,
                    EmailAddress = user.EmailAddress,
                    Identification = user.Identification,
                    RoleName = row.RoleName
                },
                StatusId = user.StatusId,
                AssignableRoles = (await GetAssignableRoles()).Items.ToList()
            };
        }

        public async Task<UserListDto> CreateOrEdit(CreateOrEditUserDto input)
        {
            User user;
            var identification = Identification.Create(input.Identification);
            if (!input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Security_Users_Create);
                var canApprove = await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Security_Users_Approve);
                user = await _manager.CreateAsync(
                    new NewUserData(input.UserName, input.Name, input.Surname, input.EmailAddress, identification,
                        input.Password, input.RoleName),
                    canApprove);
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Security_Users_Edit);
                await GetVisibleUserAsync(input.Id.Value);
                user = await _manager.UpdateProfileAsync(input.Id.Value,
                    new UserProfileData(input.UserName, input.Name, input.Surname, input.EmailAddress, identification));

                var currentRole = (await ToListDtosAsync(new List<User> { user })).Single().RoleName;
                if (currentRole != input.RoleName)
                {
                    await _manager.SetRoleAsync(user.Id, input.RoleName, AbpSession.GetUserId());
                }

                if (!string.IsNullOrEmpty(input.Password))
                {
                    if (!UserValidationRules.IsValidPassword(input.Password))
                    {
                        throw new BusinessRuleException("PasswordRulesMessage");
                    }

                    CheckErrors(await UserManager.ChangePasswordAsync(user, input.Password));
                    // Contraseña cambiada por el Admin (p. ej. cuenta comprometida): los tokens anteriores dejan de valer.
                    await UserSessionManager.RevokeAllAsync(user.Id, AbpSession.GetUserId());
                }
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            return await ToListDtoAsync(user);
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Delete)]
        public async Task Delete(EntityDto<long> input)
        {
            await GetVisibleUserAsync(input.Id);
            await _manager.DeleteAsync(input.Id, AbpSession.GetUserId());
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Approve)]
        public async Task<UserListDto> Approve(EntityDto<long> input)
        {
            return await SavedAsync(await _manager.ApproveAsync(input.Id, AbpSession.GetUserId()));
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Approve)]
        public async Task<UserListDto> Reject(RejectUserInput input)
        {
            return await SavedAsync(await _manager.RejectAsync(input.Id, AbpSession.GetUserId(), input.Reason));
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_ChangeStatus)]
        public async Task<UserListDto> ChangeStatus(ChangeUserStatusInput input)
        {
            await GetVisibleUserAsync(input.Id);
            return await SavedAsync(await _manager.ChangeStatusAsync(input.Id, input.StatusId, AbpSession.GetUserId()));
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_ChangeStatus)]
        public async Task<UserListDto> Unlock(EntityDto<long> input)
        {
            await GetVisibleUserAsync(input.Id);
            return await SavedAsync(await _manager.UnlockAsync(input.Id, AbpSession.GetUserId()));
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Approve)]
        public async Task<PagedResultDto<UserListDto>> GetPendingApprovals(PagedAndSortedResultRequestDto input)
        {
            var query = _userRepository.GetAll().Where(u => u.StatusId == UserStatusIds.PendingApproval);
            return await PageAsync(query, input);
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Create)]
        public async Task<ListResultDto<RoleLookupDto>> GetAssignableRoles()
        {
            var roles = await _roleRepository.GetAllListAsync(r => StaticRoleNames.Tenants.Assignable.Contains(r.Name));
            return new ListResultDto<RoleLookupDto>(roles
                .Select(r => new RoleLookupDto { Id = r.Id, Name = r.Name, DisplayName = r.DisplayName })
                .ToList());
        }

        /// <summary>
        /// Carga un usuario sólo si está en el alcance del usuario actual (<see cref="VisibleUsersAsync"/>).
        /// Toda operación por id pasa por aquí: aunque un rol sin aprobación reciba permisos de edición,
        /// no puede tocar usuarios que no creó (ni administradores, ni su propia cuenta).
        /// </summary>
        private async Task<User> GetVisibleUserAsync(long userId)
        {
            return await (await VisibleUsersAsync()).FirstOrDefaultAsync(u => u.Id == userId)
                   ?? throw new Abp.Domain.Entities.EntityNotFoundException(typeof(User), userId);
        }

        /// <summary>El Supervisor (sin permiso de aprobación) sólo ve los usuarios que él creó (S-09).</summary>
        private async Task<IQueryable<User>> VisibleUsersAsync()
        {
            var query = _userRepository.GetAll();
            if (!await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Security_Users_Approve))
            {
                var userId = AbpSession.GetUserId();
                query = query.Where(u => u.CreatorUserId == userId);
            }

            return query;
        }

        /// <summary>
        /// Texto: contiene en usuario y nombres. Correo o identificación completos: igualdad (columnas cifradas, ADR-002).
        /// </summary>
        private IQueryable<User> ApplyFilter(IQueryable<User> query, string filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                return query;
            }

            var text = filter.Trim();
            if (text.Contains('@'))
            {
                var normalized = UserManager.NormalizeEmail(text);
                return query.Where(u => u.NormalizedEmailAddress == normalized);
            }

            if (Digits.IsMatch(text))
            {
                return query.Where(u => u.Identification == text);
            }

            var lower = text.ToLower();
            return query.Where(u => u.UserName.ToLower().Contains(lower) || u.Name.ToLower().Contains(lower) || u.Surname.ToLower().Contains(lower));
        }

        private async Task<PagedResultDto<UserListDto>> PageAsync(IQueryable<User> query, PagedAndSortedResultRequestDto input)
        {
            var total = await query.CountAsync();
            var users = await query.OrderByDescending(u => u.CreationTime).PageBy(input).ToListAsync();
            return new PagedResultDto<UserListDto>(total, await ToListDtosAsync(users));
        }

        private async Task<UserListDto> SavedAsync(User user)
        {
            try
            {
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            catch (Abp.Domain.Uow.AbpDbConcurrencyException)
            {
                // Reactivación simultánea con una asignación al mismo punto (xmin de FrontDesks).
                throw new BusinessRuleException("DeskConcurrentModification");
            }

            return await ToListDtoAsync(user);
        }

        private async Task<UserListDto> ToListDtoAsync(User user) => (await ToListDtosAsync(new List<User> { user })).Single();

        /// <summary>Completa rol, estado, creador, aprobador y sesión activa en lote (sin N+1).</summary>
        private async Task<List<UserListDto>> ToListDtosAsync(List<User> users)
        {
            var ids = users.Select(u => u.Id).ToList();
            var relatedIds = users.SelectMany(u => new[] { u.CreatorUserId, u.ApproverUserId }).Where(id => id.HasValue).Select(id => id.Value).Distinct().ToList();
            var now = Clock.Now;

            var roles = await (from ur in _userRoleRepository.GetAll()
                               join r in _roleRepository.GetAll() on ur.RoleId equals r.Id
                               where ids.Contains(ur.UserId)
                               select new { ur.UserId, r.Name }).ToListAsync();
            var statuses = await _statusRepository.GetAll().ToDictionaryAsync(s => s.Id, s => s.Description);
            var names = await _userRepository.GetAll().Where(u => relatedIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName);
            var sessions = await _sessionRepository.GetAll()
                .Where(s => ids.Contains(s.UserId))
                .GroupBy(s => s.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    LastLogin = g.Max(s => s.LoginTime),
                    Active = g.Any(s => s.LogoutTime == null && s.RevokedTime == null && s.ExpirationTime > now)
                })
                .ToDictionaryAsync(x => x.UserId);

            return users.Select(u =>
            {
                var dto = ObjectMapper.Map<UserListDto>(u);
                dto.RoleName = roles.FirstOrDefault(r => r.UserId == u.Id)?.Name;
                dto.StatusDescription = statuses.TryGetValue(u.StatusId, out var description) ? description : u.StatusId;
                dto.IsLockedOut = u.LockoutEndDateUtc.HasValue && u.LockoutEndDateUtc > now;
                dto.CreatorUserName = u.CreatorUserId.HasValue && names.TryGetValue(u.CreatorUserId.Value, out var creator) ? creator : null;
                dto.ApproverUserName = u.ApproverUserId.HasValue && names.TryGetValue(u.ApproverUserId.Value, out var approver) ? approver : null;
                if (sessions.TryGetValue(u.Id, out var session))
                {
                    dto.HasActiveSession = session.Active;
                    dto.LastLoginTime = session.LastLogin;
                }

                return dto;
            }).ToList();
        }
    }
}
