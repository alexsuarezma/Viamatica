using System;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Security.Users;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization.Roles;

namespace StarterKit.Project.Tests.App
{
    /// <summary>Datos de prueba comunes para los tests de managers (tenant Default, sesión del administrador).</summary>
    public abstract class ManagerTestBase : ProjectTestBase
    {
        protected const string Password = "Clave.Prueba2026!";
        private static int _sequence = 100;

        protected long AdminUserId => AbpSession.UserId!.Value;

        /// <summary>Crea un usuario ACT (o PEN si <paramref name="pending"/>) con el rol indicado y devuelve su Id.</summary>
        protected Task<long> CreateUserAsync(string roleName = StaticRoleNames.Tenants.Advisor, bool pending = false)
        {
            var n = System.Threading.Interlocked.Increment(ref _sequence);
            return InUowAsync(async () =>
            {
                var user = await Resolve<UserAdministrationManager>().CreateAsync(
                    new NewUserData($"usuario{n:D4}", "Nombre", "Apellido", $"usuario{n}@correo.com",
                        Identification.Create($"09{n:D8}"), Password, roleName),
                    creatorCanApprove: !pending);
                return user.Id;
            });
        }

        protected Task<int> CreateDeskAsync(string name = null)
        {
            return InUowAsync(async () =>
            {
                var desk = await Resolve<FrontDeskManager>().CreateAsync(name ?? "Punto " + Guid.NewGuid().ToString("N")[..8]);
                await SaveAsync();
                return desk.Id;
            });
        }

        protected Task SaveAsync() => Resolve<Abp.Domain.Uow.IUnitOfWorkManager>().Current.SaveChangesAsync();

        /// <summary>Ejecuta en una unidad de trabajo y devuelve el resultado (ABP sólo trae la versión sin resultado).</summary>
        protected async Task<T> InUowAsync<T>(Func<Task<T>> action)
        {
            using var uow = Resolve<Abp.Domain.Uow.IUnitOfWorkManager>().Begin();
            var result = await action();
            await uow.CompleteAsync();
            return result;
        }

        protected Task InUowAsync(Func<Task> action) => WithUnitOfWorkAsync(action);

        protected Task AssignAsync(int deskId, long userId) =>
            InUowAsync(() => Resolve<FrontDeskManager>().AssignAdvisorAsync(deskId, userId));

        protected Task OpenSessionAsync(long userId, int deskId) =>
            InUowAsync(() => Resolve<DeskSessionManager>().OpenAsync(userId, deskId));

        /// <summary>Punto con un asesor asignado y su sesión abierta.</summary>
        protected async Task<(int DeskId, long AdvisorId)> CreateDeskWithOpenSessionAsync()
        {
            var deskId = await CreateDeskAsync();
            var advisorId = await CreateUserAsync();
            await AssignAsync(deskId, advisorId);
            await OpenSessionAsync(advisorId, deskId);
            return (deskId, advisorId);
        }

        protected Task<int> CreateMemberAsync(string identification = null, bool active = true)
        {
            var n = System.Threading.Interlocked.Increment(ref _sequence);
            return InUowAsync(async () =>
            {
                var member = await Resolve<MemberManager>().RegisterAsync(
                    Identification.Create(identification ?? $"17{n:D8}"), Details());
                if (!active)
                {
                    member.Deactivate();
                }

                await SaveAsync();
                return member.Id;
            });
        }

        protected static MemberDetails Details(string firstName = "Ana") => new(
            firstName, "Pérez", DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-25), "socio@correo.com",
            MobilePhone.Create("0991234567"), "Av. 9 de Octubre 123 y Malecón",
            EmergencyContact.Create("María Pérez", MobilePhone.Create("0987654321")));

        protected Task<int> CreatePlanAsync(int months = 1, decimal price = 30m, string name = null)
        {
            return InUowAsync(async () =>
            {
                var plan = await Resolve<PlanManager>().CreateAsync(name ?? "Plan " + Guid.NewGuid().ToString("N")[..8], null, months, price);
                await SaveAsync();
                return plan.Id;
            });
        }
    }
}
