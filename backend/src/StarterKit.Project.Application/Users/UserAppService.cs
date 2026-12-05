using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.IdentityFramework;
using Abp.Linq.Extensions;
using Abp.Localization;
using Abp.Runtime.Session;
using Abp.UI;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Accounts;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.Roles.Dto;
using StarterKit.Project.Users.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace StarterKit.Project.Users
{
    /// <summary>
    /// CRUD de la plantilla que aún usa el front actual: sólo para el Admin hasta que F4-04 lo reemplace por
    /// <c>UserAdministration</c> (S-20). <c>ChangePassword</c> y <c>ChangeLanguage</c> quedan para cualquier autenticado.
    /// </summary>
    [AbpAuthorize]
    public class UserAppService : AsyncCrudAppService<User, UserDto, long, PagedUserResultRequestDto, CreateUserDto, UserDto>, IUserAppService
    {
        private readonly UserManager _userManager;
        private readonly RoleManager _roleManager;
        private readonly IRepository<Role> _roleRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IAbpSession _abpSession;
        private readonly LogInManager _logInManager;

        public StarterKit.Project.App.Security.UserSessions.UserSessionManager UserSessionManager { get; set; }

        public UserAppService(
            IRepository<User, long> repository,
            UserManager userManager,
            RoleManager roleManager,
            IRepository<Role> roleRepository,
            IPasswordHasher<User> passwordHasher,
            IAbpSession abpSession,
            LogInManager logInManager)
            : base(repository)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _roleRepository = roleRepository;
            _passwordHasher = passwordHasher;
            _abpSession = abpSession;
            _logInManager = logInManager;

            LocalizationSourceName = ProjectConsts.LocalizationSourceName;

            // El alta sin aprobación ni reglas de rol queda sólo para quien puede aprobar (Admin).
            GetPermissionName = PermissionNames.Pages_Security_Users_Approve;
            GetAllPermissionName = PermissionNames.Pages_Security_Users_Approve;
            CreatePermissionName = PermissionNames.Pages_Security_Users_Approve;
            UpdatePermissionName = PermissionNames.Pages_Security_Users_Edit;
            DeletePermissionName = PermissionNames.Pages_Security_Users_Delete;
        }

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_Approve)]
        public override async Task<UserDto> CreateAsync(CreateUserDto input)
        {
            CheckCreatePermission();

            ValidateUserName(input.UserName);
            ValidatePassword(input.Password);

            var user = ObjectMapper.Map<User>(input);

            user.TenantId = AbpSession.TenantId;
            user.IsEmailConfirmed = true;

            await _userManager.InitializeOptionsAsync(AbpSession.TenantId);

            CheckErrors(await _userManager.CreateAsync(user, input.Password));

            if (input.RoleNames != null)
            {
                CheckErrors(await _userManager.SetRolesAsync(user, input.RoleNames));
            }

            CurrentUnitOfWork.SaveChanges();

            return MapToEntityDto(user);
        }

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_Edit)]
        public override async Task<UserDto> UpdateAsync(UserDto input)
        {
            CheckUpdatePermission();

            var user = await _userManager.GetUserByIdAsync(input.Id);

            // Sólo se valida si cambia: los usuarios sembrados (p. ej. admin) no cumplen la regla
            if (!string.Equals(user.UserName, input.UserName, StringComparison.Ordinal))
            {
                ValidateUserName(input.UserName);
            }

            MapToEntity(input, user);

            CheckErrors(await _userManager.UpdateAsync(user));

            if (input.RoleNames != null)
            {
                CheckErrors(await _userManager.SetRolesAsync(user, input.RoleNames));
            }

            return await GetAsync(input);
        }

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_Delete)]
        public override async Task DeleteAsync(EntityDto<long> input)
        {
            var user = await _userManager.GetUserByIdAsync(input.Id);
            await _userManager.DeleteAsync(user);
        }

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_ChangeStatus)]
        public async Task Activate(EntityDto<long> user)
        {
            await Repository.UpdateAsync(user.Id, async (entity) =>
            {
                entity.ChangeStatus(UserStatusIds.Active);
            });
        }

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_ChangeStatus)]
        public async Task DeActivate(EntityDto<long> user)
        {
            await Repository.UpdateAsync(user.Id, async (entity) =>
            {
                entity.ChangeStatus(UserStatusIds.Inactive);
            });
        }

        /// <summary>El CRUD de la plantilla no se publica (se salta las reglas del dominio): lo reemplaza UserAdministration.</summary>
        [RemoteService(false)]
        public override Task<UserDto> GetAsync(EntityDto<long> input) => base.GetAsync(input);

        [RemoteService(false)]
        public override Task<PagedResultDto<UserDto>> GetAllAsync(PagedUserResultRequestDto input) => base.GetAllAsync(input);

        [RemoteService(false)]
        [AbpAuthorize(PermissionNames.Pages_Security_Users_Approve)]
        public async Task<ListResultDto<RoleDto>> GetRoles()
        {
            var roles = await _roleRepository.GetAllListAsync();
            return new ListResultDto<RoleDto>(ObjectMapper.Map<List<RoleDto>>(roles));
        }

        public async Task ChangeLanguage(ChangeUserLanguageDto input)
        {
            await SettingManager.ChangeSettingForUserAsync(
                AbpSession.ToUserIdentifier(),
                LocalizationSettingNames.DefaultLanguage,
                input.LanguageName
            );
        }

        protected override User MapToEntity(CreateUserDto createInput)
        {
            var user = ObjectMapper.Map<User>(createInput);
            user.SetNormalizedNames();
            return user;
        }

        protected override void MapToEntity(UserDto input, User user)
        {
            ObjectMapper.Map(input, user);
            user.SetNormalizedNames();
        }

        protected override UserDto MapToEntityDto(User user)
        {
            var roleIds = user.Roles.Select(x => x.RoleId).ToArray();

            var roles = _roleManager.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.NormalizedName);

            var userDto = base.MapToEntityDto(user);
            userDto.RoleNames = roles.ToArray();

            return userDto;
        }

        protected override IQueryable<User> CreateFilteredQuery(PagedUserResultRequestDto input)
        {
            return Repository.GetAllIncluding(x => x.Roles)
                .WhereIf(!input.Keyword.IsNullOrWhiteSpace(), x => x.UserName.Contains(input.Keyword) || x.Name.Contains(input.Keyword) || x.Surname.Contains(input.Keyword))
                .WhereIf(input.IsActive.HasValue, x => x.IsActive == input.IsActive);
        }

        protected override async Task<User> GetEntityByIdAsync(long id)
        {
            var user = await Repository.GetAllIncluding(x => x.Roles).FirstOrDefaultAsync(x => x.Id == id);

            if (user == null)
            {
                throw new EntityNotFoundException(typeof(User), id);
            }

            return user;
        }

        protected override IQueryable<User> ApplySorting(IQueryable<User> query, PagedUserResultRequestDto input)
        {
            // Orden fijo por nombre de usuario: el DTO no recibe Sorting y EmailAddress (cifrado) nunca se ordena.
            return query.OrderBy(r => r.UserName);
        }

        private void ValidateUserName(string userName)
        {
            if (!UserValidationRules.IsValidUserName(userName))
            {
                throw new UserFriendlyException(L("UserNameRulesMessage"));
            }
        }

        private void ValidatePassword(string password)
        {
            if (!UserValidationRules.IsValidPassword(password))
            {
                throw new UserFriendlyException(L("PasswordRulesMessage"));
            }
        }

        protected virtual void CheckErrors(IdentityResult identityResult)
        {
            identityResult.CheckErrors(LocalizationManager);
        }

        public async Task<bool> ChangePassword(ChangePasswordDto input)
        {
            ValidatePassword(input.NewPassword);

            await _userManager.InitializeOptionsAsync(AbpSession.TenantId);

            var user = await _userManager.FindByIdAsync(AbpSession.GetUserId().ToString());
            if (user == null)
            {
                throw new Exception("There is no current user!");
            }
            
            if (await _userManager.CheckPasswordAsync(user, input.CurrentPassword))
            {
                CheckErrors(await _userManager.ChangePasswordAsync(user, input.NewPassword));
            }
            else
            {
                CheckErrors(IdentityResult.Failed(new IdentityError
                {
                    Description = "Incorrect password."
                }));
            }

            return true;
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Users_Edit)]
        public async Task<bool> ResetPassword(ResetPasswordDto input)
        {
            ValidatePassword(input.NewPassword);

            if (_abpSession.UserId == null)
            {
                throw new UserFriendlyException("Please log in before attempting to reset password.");
            }
            
            var currentUser = await _userManager.GetUserByIdAsync(_abpSession.GetUserId());
            var loginAsync = await _logInManager.LoginAsync(currentUser.UserName, input.AdminPassword, shouldLockout: false);
            if (loginAsync.Result != AbpLoginResultType.Success)
            {
                throw new UserFriendlyException("Your 'Admin Password' did not match the one on record.  Please try again.");
            }
            
            if (currentUser.IsDeleted || !currentUser.IsActive)
            {
                return false;
            }
            
            var roles = await _userManager.GetRolesAsync(currentUser);
            if (!roles.Contains(StaticRoleNames.Tenants.Admin))
            {
                throw new UserFriendlyException("Only administrators may reset passwords.");
            }

            var user = await _userManager.GetUserByIdAsync(input.UserId);
            if (user != null)
            {
                user.Password = _passwordHasher.HashPassword(user, input.NewPassword);
                await CurrentUnitOfWork.SaveChangesAsync();
                // Contraseña restablecida por el Admin: los tokens anteriores dejan de valer.
                await UserSessionManager.RevokeAllAsync(user.Id, AbpSession.UserId);
            }

            return true;
        }
    }
}

