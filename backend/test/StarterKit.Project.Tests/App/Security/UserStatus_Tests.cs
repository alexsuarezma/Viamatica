using System;
using Shouldly;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    public class UserStatus_Tests
    {
        private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Usuario_nuevo_queda_activo_por_defecto()
        {
            var user = new User();
            user.StatusId.ShouldBe(UserStatusIds.Active);
        }

        [Fact]
        public void Alta_de_supervisor_queda_pendiente_e_inactiva()
        {
            var user = new User { IsActive = true };
            user.MarkPendingApproval();

            user.StatusId.ShouldBe(UserStatusIds.PendingApproval);
            user.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Pendiente_solo_antes_de_guardar()
        {
            var user = new User { Id = 7 };
            Should.Throw<InvalidOperationException>(() => user.MarkPendingApproval());
        }

        [Fact]
        public void Aprobar_activa_y_registra_aprobador()
        {
            var user = Pending();
            user.Approve(1, Now);

            user.StatusId.ShouldBe(UserStatusIds.Active);
            user.IsActive.ShouldBeTrue();
            user.ApproverUserId.ShouldBe(1);
            user.ApprovalTime.ShouldBe(Now);
        }

        [Fact]
        public void Rechazar_exige_motivo_y_es_final()
        {
            var user = Pending();
            Should.Throw<BusinessRuleException>(() => user.Reject(1, " ", Now)).Key.ShouldBe("RejectionReasonRequired");

            user.Reject(1, "Datos incompletos", Now);
            user.StatusId.ShouldBe(UserStatusIds.Rejected);
            user.RejectionReason.ShouldBe("Datos incompletos");
            user.IsActive.ShouldBeFalse();

            Should.Throw<BusinessRuleException>(() => user.Approve(1, Now)).Key.ShouldBe("UserNotPendingApproval");
            Should.Throw<BusinessRuleException>(() => user.ChangeStatus(UserStatusIds.Active)).Key.ShouldBe("InvalidUserStatusTransition");
        }

        [Fact]
        public void Aprobar_un_activo_falla()
        {
            Should.Throw<BusinessRuleException>(() => new User().Approve(1, Now)).Key.ShouldBe("UserNotPendingApproval");
        }

        [Theory]
        [InlineData(UserStatusIds.Active, UserStatusIds.Inactive, true)]
        [InlineData(UserStatusIds.Active, UserStatusIds.Blocked, true)]
        [InlineData(UserStatusIds.Inactive, UserStatusIds.Active, true)]
        [InlineData(UserStatusIds.Blocked, UserStatusIds.Active, true)]
        [InlineData(UserStatusIds.Inactive, UserStatusIds.Blocked, false)]
        [InlineData(UserStatusIds.Active, UserStatusIds.Active, false)]
        [InlineData(UserStatusIds.Active, UserStatusIds.PendingApproval, false)]
        [InlineData(UserStatusIds.PendingApproval, UserStatusIds.Active, false)]
        [InlineData(UserStatusIds.Rejected, UserStatusIds.Active, false)]
        public void Transiciones_de_estado(string from, string to, bool allowed)
        {
            User.CanChangeStatus(from, to).ShouldBe(allowed);
        }

        [Fact]
        public void IsActive_se_deriva_del_estado()
        {
            var user = new User();
            user.ChangeStatus(UserStatusIds.Blocked);
            user.IsActive.ShouldBeFalse();
            user.ChangeStatus(UserStatusIds.Active);
            user.IsActive.ShouldBeTrue();
        }

        [Fact]
        public void Codigo_de_restablecimiento_vence_a_los_30_minutos_y_es_de_un_uso()
        {
            var user = new User();
            user.StartPasswordReset(Now);
            var code = user.PasswordResetCode;

            user.IsPasswordResetCodeValid(code, Now.AddMinutes(29)).ShouldBeTrue();
            user.IsPasswordResetCodeValid(code, Now.AddMinutes(30)).ShouldBeFalse();
            user.IsPasswordResetCodeValid("otro", Now).ShouldBeFalse();

            user.CompletePasswordReset();
            user.IsPasswordResetCodeValid(code, Now).ShouldBeFalse();
        }

        [Fact]
        public void Identificacion_se_guarda_validada()
        {
            var user = new User();
            user.SetIdentification(Identification.Create(" 0912345678 "));
            user.Identification.ShouldBe("0912345678");
        }

        [Fact]
        public void Catalogo_de_sistema_no_se_elimina()
        {
            Should.Throw<BusinessRuleException>(() => UserStatus.Create("ACT", "Activo", isSystem: true).EnsureDeletable())
                .Key.ShouldBe("SystemCatalogItemCannotBeDeleted");
            UserStatus.Create("vac", "Vacaciones").EnsureDeletable();
            UserStatus.Create("vac", "Vacaciones").Id.ShouldBe("VAC");
            Should.Throw<ArgumentException>(() => UserStatus.Create("AB1", "x"));
        }

        private static User Pending()
        {
            var user = new User();
            user.MarkPendingApproval();
            return user;
        }
    }
}
