using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Shouldly;
using StarterKit.Project.App.Security.Users;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    public class UserAdministrationManager_Tests : ManagerTestBase
    {
        private UserAdministrationManager Manager => Resolve<UserAdministrationManager>();

        [Fact]
        public async Task Alta_del_admin_queda_activa_y_la_del_supervisor_pendiente()
        {
            var active = await GetUserAsync(await CreateUserAsync());
            var pending = await GetUserAsync(await CreateUserAsync(StaticRoleNames.Tenants.Supervisor, pending: true));

            active.StatusId.ShouldBe(UserStatusIds.Active);
            active.IsActive.ShouldBeTrue();
            pending.StatusId.ShouldBe(UserStatusIds.PendingApproval);
            pending.IsActive.ShouldBeFalse();
        }

        [Fact]
        public async Task El_rol_Admin_no_es_asignable()
        {
            var ex = await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() =>
                Manager.CreateAsync(NewUser("nuevoadmin01", "nuevo@correo.com", "0911111111", StaticRoleNames.Tenants.Admin), true)));
            ex.Key.ShouldBe("RoleNotAssignable");
        }

        [Theory]
        [InlineData("corto1", "a@correo.com", "Clave.Prueba2026!", "UserNameRulesMessage")]
        [InlineData("usuario.valido01", "a@correo.com", "debil", "PasswordRulesMessage")]
        public async Task Reglas_de_usuario_y_contrasena(string userName, string email, string password, string key)
        {
            var data = new NewUserData(userName, "N", "A", email, Identification.Create("0922222222"), password, StaticRoleNames.Tenants.Advisor);
            var ex = await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() => Manager.CreateAsync(data, true)));
            ex.Key.ShouldBe(key);
        }

        [Fact]
        public async Task Duplicados_incluyen_usuarios_eliminados()
        {
            await InUowAsync(() => Manager.CreateAsync(NewUser("duplicado01", "dup@correo.com", "0933333333"), true));
            var userId = (await Resolve<IRepository<User, long>>().FirstOrDefaultAsync(u => u.UserName == "duplicado01")).Id;
            await InUowAsync(() => Manager.DeleteAsync(userId, AdminUserId));

            (await Duplicate(NewUser("duplicado01", "otro@correo.com", "0944444444"))).ShouldBe("UserNameAlreadyExists");
            (await Duplicate(NewUser("distinto01", "DUP@correo.com", "0944444444"))).ShouldBe("EmailAlreadyExists");
            (await Duplicate(NewUser("distinto01", "otro@correo.com", "0933333333"))).ShouldBe("IdentificationAlreadyExists");
        }

        [Fact]
        public async Task El_ultimo_administrador_activo_no_se_desactiva_ni_se_elimina()
        {
            var actingUserId = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);

            (await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() =>
                Manager.ChangeStatusAsync(AdminUserId, UserStatusIds.Inactive, actingUserId)))).Key.ShouldBe("LastAdministratorCannotBeRemoved");
            (await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() =>
                Manager.DeleteAsync(AdminUserId, actingUserId)))).Key.ShouldBe("LastAdministratorCannotBeRemoved");
        }

        [Fact]
        public async Task Nadie_cambia_su_propio_estado()
        {
            (await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() =>
                Manager.ChangeStatusAsync(AdminUserId, UserStatusIds.Blocked, AdminUserId)))).Key.ShouldBe("CannotModifyProtectedUser");
        }

        [Fact]
        public async Task Aprobar_y_rechazar_pendientes()
        {
            var approve = await CreateUserAsync(pending: true);
            var reject = await CreateUserAsync(pending: true);

            await InUowAsync(() => Manager.ApproveAsync(approve, AdminUserId));
            await InUowAsync(() => Manager.RejectAsync(reject, AdminUserId, "Datos incompletos"));

            (await GetUserAsync(approve)).StatusId.ShouldBe(UserStatusIds.Active);
            var rejected = await GetUserAsync(reject);
            rejected.StatusId.ShouldBe(UserStatusIds.Rejected);
            rejected.RejectionReason.ShouldBe("Datos incompletos");
        }

        [Fact]
        public async Task Desactivar_cierra_su_sesion_de_punto()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();

            await InUowAsync(() => Manager.ChangeStatusAsync(advisorId, UserStatusIds.Inactive, AdminUserId));

            (await Resolve<StarterKit.Project.App.Attention.DeskSessions.DeskSessionManager>().HasOpenSessionAsync(deskId)).ShouldBeFalse();
        }

        [Fact]
        public async Task Reactivar_respeta_el_cupo_de_2_asesores_activos()
        {
            var deskId = await CreateDeskAsync();
            var first = await CreateUserAsync();
            await AssignAsync(deskId, first);
            await AssignAsync(deskId, await CreateUserAsync());
            await InUowAsync(() => Manager.ChangeStatusAsync(first, UserStatusIds.Inactive, AdminUserId));
            await AssignAsync(deskId, await CreateUserAsync()); // el INA no ocupa cupo

            (await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() =>
                Manager.ChangeStatusAsync(first, UserStatusIds.Active, AdminUserId)))).Key.ShouldBe("DeskMaxAdvisorsReached");
        }

        [Fact]
        public async Task Desbloquear_pasa_BLO_a_ACT_y_limpia_el_lockout()
        {
            var userId = await CreateUserAsync();
            await InUowAsync(() => Manager.ChangeStatusAsync(userId, UserStatusIds.Blocked, AdminUserId));
            await InUowAsync(async () =>
            {
                var user = await Resolve<IRepository<User, long>>().GetAsync(userId);
                user.AccessFailedCount = 5;
            });

            await InUowAsync(() => Manager.UnlockAsync(userId, AdminUserId));

            var unlocked = await GetUserAsync(userId);
            unlocked.StatusId.ShouldBe(UserStatusIds.Active);
            unlocked.AccessFailedCount.ShouldBe(0);
        }

        [Fact]
        public async Task Un_usuario_no_ACT_no_inicia_sesion_aunque_IsActive_sea_true()
        {
            var userId = await CreateUserAsync(pending: true);
            // Simula un dato inconsistente (IsActive = true con estado PEN): el login mira el estado, no sólo IsActive.
            await InUowAsync(async () => (await Resolve<IRepository<User, long>>().GetAsync(userId)).IsActive = true);
            var user = await GetUserAsync(userId);

            var result = await InUowAsync(() => Resolve<LogInManager>().LoginAsync(user.UserName, Password, "Default"));
            result.Result.ShouldBe(AbpLoginResultType.UserIsNotActive);
        }

        [Fact]
        public async Task El_administrador_inicial_no_se_renombra()
        {
            var admin = await GetUserAsync(AdminUserId);
            var ex = await Should.ThrowAsync<BusinessRuleException>(() => InUowAsync(() => Manager.UpdateProfileAsync(AdminUserId,
                new UserProfileData("otronombre01", admin.Name, admin.Surname, "admin.nuevo@correo.com", Identification.Create("0966666666")))));
            ex.Key.ShouldBe("CannotModifyProtectedUser");
        }

        [Fact]
        public async Task Editar_perfil_valida_duplicados()
        {
            var first = await CreateUserAsync();
            var second = await GetUserAsync(await CreateUserAsync());

            var ex = await Should.ThrowAsync<BusinessRuleException>(() => InUowAsync(() => Manager.UpdateProfileAsync(first,
                new UserProfileData(second.UserName, "N", "A", "libre@correo.com", Identification.Create("0977777777")))));
            ex.Key.ShouldBe("UserNameAlreadyExists");

            await InUowAsync(() => Manager.UpdateProfileAsync(first,
                new UserProfileData("renombrado01", "N", "A", "libre@correo.com", Identification.Create("0977777777"))));
            (await GetUserAsync(first)).UserName.ShouldBe("renombrado01");
        }

        [Fact]
        public async Task Dejar_de_ser_asesor_libera_el_punto()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();

            await InUowAsync(() => Manager.SetRoleAsync(advisorId, StaticRoleNames.Tenants.Supervisor, AdminUserId));

            (await Resolve<StarterKit.Project.App.Attention.DeskSessions.DeskSessionManager>().HasOpenSessionAsync(deskId)).ShouldBeFalse();
            (await InUowAsync(() => Resolve<IRepository<StarterKit.Project.App.Attention.FrontDesks.UserDesk>>()
                .CountAsync(ud => ud.UserId == advisorId))).ShouldBe(0);
            (await Should.ThrowAsync<BusinessRuleException>(() => InUowAsync(() =>
                Manager.SetRoleAsync(advisorId, StaticRoleNames.Tenants.Admin, AdminUserId)))).Key.ShouldBe("RoleNotAssignable");
        }

        [Fact]
        public async Task Eliminar_revoca_sesiones_y_quita_el_punto()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();

            await InUowAsync(() => Manager.DeleteAsync(advisorId, AdminUserId));

            (await Resolve<StarterKit.Project.App.Attention.DeskSessions.DeskSessionManager>().HasOpenSessionAsync(deskId)).ShouldBeFalse();
            (await InUowAsync(() => Resolve<IRepository<StarterKit.Project.App.Attention.FrontDesks.UserDesk>>()
                .CountAsync(ud => ud.UserId == advisorId))).ShouldBe(0);
        }

        private async Task<string> Duplicate(NewUserData data)
        {
            var ex = await Should.ThrowAsync<BusinessRuleException>(() => WithUnitOfWorkAsync(() => Manager.CreateAsync(data, true)));
            return ex.Key;
        }

        private static NewUserData NewUser(string userName, string email, string identification, string role = StaticRoleNames.Tenants.Advisor) =>
            new(userName, "Nombre", "Apellido", email, Identification.Create(identification), Password, role);

        private Task<User> GetUserAsync(long id) =>
            InUowAsync(() => Resolve<IRepository<User, long>>().GetAsync(id));
    }
}
