using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Entities;
using Shouldly;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Attention.Tickets.Dto;
using StarterKit.Project.App.Dashboard;
using StarterKit.Project.App.Security.Users;
using StarterKit.Project.App.Security.Users.Dto;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.App
{
    /// <summary>F3-07 (mínimo): permisos por rol en los AppServices y el flujo de alta del Supervisor.</summary>
    public class AppServicePermissions_Tests : ManagerTestBase
    {
        [Fact]
        public async Task El_supervisor_crea_usuarios_pendientes_y_no_puede_editarlos()
        {
            AbpSession.UserId = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            var service = Resolve<IUserAdministrationAppService>();

            var created = await service.CreateOrEdit(NewUser("asesornuevo01", "0912121212"));
            created.StatusId.ShouldBe(UserStatusIds.PendingApproval);

            await Should.ThrowAsync<AbpAuthorizationException>(() => service.CreateOrEdit(NewUser("asesornuevo01", "0912121212", created.Id)));
            (await service.GetAll(new GetUsersInput())).Items.ShouldAllBe(u => u.CreatorUserId == AbpSession.UserId);
        }

        [Fact]
        public async Task Un_rol_sin_aprobacion_con_permisos_de_edicion_solo_opera_sus_usuarios()
        {
            var adminCreatedId = await CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            var supervisorId = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            await InUowAsync(async () =>
            {
                var userManager = Resolve<UserManager>();
                var supervisor = await userManager.GetUserByIdAsync(supervisorId);
                foreach (var name in new[]
                         {
                             PermissionNames.Pages_Security_Users_Edit,
                             PermissionNames.Pages_Security_Users_ChangeStatus,
                             PermissionNames.Pages_Security_Users_Delete
                         })
                {
                    await userManager.GrantPermissionAsync(supervisor, Resolve<IPermissionManager>().GetPermission(name));
                }
            });

            AbpSession.UserId = supervisorId;
            var service = Resolve<IUserAdministrationAppService>();
            var own = await service.CreateOrEdit(NewUser("asesornuevo02", "0913131313"));

            // Usuario de otro creador (y su propia cuenta): fuera de alcance aunque tenga los permisos.
            foreach (var foreignId in new[] { adminCreatedId, supervisorId })
            {
                await Should.ThrowAsync<EntityNotFoundException>(() => service.CreateOrEdit(NewUser("intrusonuevo01", "0912121212", foreignId)));
                await Should.ThrowAsync<EntityNotFoundException>(() => service.GetForEdit(new EntityDto<long>(foreignId)));
                await Should.ThrowAsync<EntityNotFoundException>(() =>
                    service.ChangeStatus(new ChangeUserStatusInput { Id = foreignId, StatusId = UserStatusIds.Inactive }));
                await Should.ThrowAsync<EntityNotFoundException>(() => service.Delete(new EntityDto<long>(foreignId)));
            }

            // Sobre lo que él creó sí puede editar, pero el rol Admin sigue sin ser asignable.
            var edited = await service.CreateOrEdit(NewUser("asesornuevo02", "0913131313", own.Id));
            edited.Id.ShouldBe(own.Id);
            var escalate = NewUser("asesornuevo02", "0913131313", own.Id);
            escalate.RoleName = StaticRoleNames.Tenants.Admin;
            (await Should.ThrowAsync<BusinessRuleException>(() => service.CreateOrEdit(escalate))).Key.ShouldBe("RoleNotAssignable");
        }

        [Fact]
        public async Task El_admin_no_opera_turnos_y_el_asesor_no_ve_el_dashboard()
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                Resolve<ITicketAppService>().GetTodayBoard(new GetTodayBoardInput()));

            AbpSession.UserId = await CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            await Should.ThrowAsync<AbpAuthorizationException>(() => Resolve<IDashboardAppService>().GetUserIndicators());
        }

        [Fact]
        public async Task Un_catalogo_de_sistema_no_se_elimina()
        {
            var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
                Resolve<IUserStatusAppService>().Delete(new EntityDto<string>(UserStatusIds.Active)));
            ex.Key.ShouldBe("SystemCatalogItemCannotBeDeleted");
        }

        [Fact]
        public async Task Rango_de_fechas_invalido()
        {
            var input = new DateRangeInput { From = new System.DateOnly(2026, 2, 1), To = new System.DateOnly(2026, 1, 1) };
            Should.Throw<BusinessRuleException>(() => input.AddValidationErrors(null)).Key.ShouldBe("DateRangeInvalid");
        }

        private static CreateOrEditUserDto NewUser(string userName, string identification, long? id = null) => new()
        {
            Id = id,
            UserName = userName,
            Name = "Nuevo",
            Surname = "Asesor",
            EmailAddress = userName + "@correo.com",
            Identification = identification,
            RoleName = StaticRoleNames.Tenants.Advisor,
            Password = Password
        };
    }
}
