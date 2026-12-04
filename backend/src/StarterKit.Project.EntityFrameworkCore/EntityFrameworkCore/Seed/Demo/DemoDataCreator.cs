using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Authorization.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Demo
{
    /// <summary>
    /// Datos de demostración (modelo de dominio §7.7), sólo con <c>App:SeedDemoData = true</c>. Idempotente por clave natural
    /// (nombre de usuario, nombre del punto, nombre del plan, identificación del socio). La contraseña de los usuarios demo sale de
    /// <c>App:DemoUserPassword</c>; si falta, no se crean usuarios (ni asignaciones) pero sí el resto, y se deja una advertencia.
    /// </summary>
    public class DemoDataCreator
    {
        public const string SupervisorUserName = "supervisor01";
        public const string Advisor1UserName = "asesor0001";
        public const string Advisor2UserName = "asesor0002";

        private sealed record DemoUser(string UserName, string Role, string Name, string Surname, string Email, string Identification);

        private sealed record DemoMember(string FirstName, string LastName, string Identification, DateOnly BirthDate, string Email,
            string Phone, string Address, string EmergencyName, string EmergencyPhone);

        private static readonly DemoUser[] Users =
        {
            new(SupervisorUserName, StaticRoleNames.Tenants.Supervisor, "Sofía", "Vera", "supervisor01@gimnasio.local", "0912345601"),
            new(Advisor1UserName, StaticRoleNames.Tenants.Advisor, "Andrés", "Molina", "asesor0001@gimnasio.local", "0912345602"),
            new(Advisor2UserName, StaticRoleNames.Tenants.Advisor, "Carla", "Paredes", "asesor0002@gimnasio.local", "0912345603")
        };

        public static readonly string[] DeskNames = { "Punto de atención 1", "Punto de atención 2", "Punto de atención 3" };

        private static readonly (string Name, string Description, int Months, decimal Price, string[] Benefits)[] Plans =
        {
            ("Mensual", "Acceso por un mes a todas las áreas del gimnasio", 1, 35.00m,
                new[] { "Acceso a sala de máquinas", "Clases grupales" }),
            ("Trimestral", "Tres meses de acceso con evaluación física", 3, 95.00m,
                new[] { "Acceso a sala de máquinas", "Clases grupales", "Evaluación física inicial" }),
            ("Anual", "Doce meses de acceso con beneficios completos", 12, 330.00m,
                new[] { "Acceso a sala de máquinas", "Clases grupales", "Evaluación física trimestral", "Plan nutricional" })
        };

        private static readonly DemoMember[] Members =
        {
            new("Luis", "Andrade", "0923456701", new DateOnly(1990, 3, 14), "luis.andrade@correo.local", "0991000001",
                "Av. 9 de Octubre 123 y Boyacá", "María Andrade", "0982000001"),
            new("Gabriela", "Cedeño", "0923456702", new DateOnly(1995, 7, 2), "gabriela.cedeno@correo.local", "0991000002",
                "Cdla. Kennedy Norte, Mz. 5 villa 8", "Jorge Cedeño", "0982000002"),
            new("Diego", "Zambrano", "0923456703", new DateOnly(1988, 11, 25), "diego.zambrano@correo.local", "0991000003",
                "Calle Panamá 456 y Junín, piso 2", "Ana Zambrano", "0982000003"),
            new("Valeria", "Mendoza", "0923456704", new DateOnly(2000, 1, 9), "valeria.mendoza@correo.local", "0991000004",
                "Urdesa Central, calle Las Monjas 210", "Pedro Mendoza", "0982000004"),
            new("Javier", "Torres", "0923456705", new DateOnly(1992, 5, 30), "javier.torres@correo.local", "0991000005",
                "Samborondón, urb. La Puntilla, casa 14", "Lucía Torres", "0982000005")
        };

        private readonly ProjectDbContext _context;
        private readonly int _tenantId;
        private readonly DemoSeedSettings _settings;
        private readonly ILogger _logger;

        public DemoDataCreator(ProjectDbContext context, int tenantId, DemoSeedSettings settings, ILogger logger = null)
        {
            _context = context;
            _tenantId = tenantId;
            _settings = settings ?? DemoSeedSettings.Disabled;
            _logger = logger ?? Log.ForContext<DemoDataCreator>();
        }

        public void Create()
        {
            if (!_settings.SeedDemoData)
            {
                return;
            }

            var users = CreateUsers();
            var desks = CreateDesks();
            AssignAdvisor(desks[0], users, Advisor1UserName);
            AssignAdvisor(desks[1], users, Advisor2UserName);
            CreatePlans();
            CreateMembers();
        }

        private Dictionary<string, User> CreateUsers()
        {
            var result = new Dictionary<string, User>(StringComparer.Ordinal);
            var password = _settings.DemoUserPassword;
            if (string.IsNullOrWhiteSpace(password))
            {
                _logger.Warning("Datos demo: falta la configuración {Key}; no se crean los usuarios demo", DemoSeedSettings.DemoUserPasswordKey);
                return result;
            }

            if (!UserValidationRules.IsValidPassword(password))
            {
                throw new InvalidOperationException(
                    "La contraseña configurada en 'App:DemoUserPassword' no cumple la regla: 10 a 30 caracteres sin espacios, con mayúscula, minúscula, número y carácter especial.");
            }

            var roles = _context.Roles.IgnoreQueryFilters()
                .Where(r => r.TenantId == _tenantId && !r.IsDeleted)
                .ToDictionary(r => r.Name, StringComparer.Ordinal);
            var hasher = new PasswordHasher<User>(new OptionsWrapper<PasswordHasherOptions>(new PasswordHasherOptions()));

            foreach (var demo in Users)
            {
                var user = _context.Users.IgnoreQueryFilters()
                    .FirstOrDefault(u => u.TenantId == _tenantId && u.UserName == demo.UserName);
                if (user == null)
                {
                    user = new User
                    {
                        TenantId = _tenantId,
                        UserName = demo.UserName,
                        Name = demo.Name,
                        Surname = demo.Surname,
                        EmailAddress = demo.Email,
                        IsEmailConfirmed = true,
                        IsActive = true,
                        IsLockoutEnabled = true,
                        Roles = new List<UserRole>()
                    };
                    user.SetIdentification(Identification.Create(demo.Identification));
                    user.SetNormalizedNames();
                    user.Password = hasher.HashPassword(user, password);
                    _context.Users.Add(user);
                    _context.SaveChanges();
                }

                if (roles.TryGetValue(demo.Role, out var role) &&
                    !_context.UserRoles.IgnoreQueryFilters().Any(ur => ur.UserId == user.Id && ur.RoleId == role.Id))
                {
                    _context.UserRoles.Add(new UserRole(_tenantId, user.Id, role.Id));
                    _context.SaveChanges();
                }

                result[demo.UserName] = user;
            }

            return result;
        }

        private List<FrontDesk> CreateDesks()
        {
            var desks = new List<FrontDesk>();
            foreach (var name in DeskNames)
            {
                // Por nombre, también entre eliminados: un punto demo que el Admin borró no se vuelve a crear.
                var desk = _context.FrontDesks.IgnoreQueryFilters()
                    .Include(d => d.UserDesks.Where(ud => !ud.IsDeleted))
                    .FirstOrDefault(d => d.Name == name);
                if (desk?.IsDeleted == true)
                {
                    continue;
                }

                if (desk == null)
                {
                    desk = FrontDesk.Create(name);
                    _context.FrontDesks.Add(desk);
                    _context.SaveChanges();
                }

                desks.Add(desk);
            }

            return desks;
        }

        private void AssignAdvisor(FrontDesk desk, IReadOnlyDictionary<string, User> users, string userName)
        {
            if (!desk.IsActive ||
                !users.TryGetValue(userName, out var advisor) ||
                advisor.IsDeleted ||
                !advisor.HasStatus(UserStatusIds.Active) ||
                // Sólo la primera vez: si el Supervisor lo desasignó (fila borrada), no se reasigna en cada arranque.
                _context.UserDesks.IgnoreQueryFilters().Any(ud => ud.UserId == advisor.Id))
            {
                return;
            }

            var assignedIds = desk.UserDesks.Select(ud => ud.UserId).ToList();
            var activeAdvisors = _context.Users.IgnoreQueryFilters()
                .Count(u => assignedIds.Contains(u.Id) && !u.IsDeleted && u.StatusId == UserStatusIds.Active);
            if (activeAdvisors >= FrontDesk.MaxAdvisors)
            {
                return;
            }

            desk.AssignAdvisor(advisor.Id, activeAdvisors, DateTime.UtcNow);
            _context.SaveChanges();
        }

        private void CreatePlans()
        {
            foreach (var (name, description, months, price, benefits) in Plans)
            {
                // También entre eliminados: un plan demo que el Admin borró no se vuelve a crear.
                if (_context.Plans.IgnoreQueryFilters().Any(p => p.Name == name))
                {
                    continue;
                }

                var plan = Plan.Create(name, description, months, price);
                foreach (var benefit in benefits)
                {
                    plan.AddBenefit(benefit);
                }

                _context.Plans.Add(plan);
                _context.SaveChanges();
            }
        }

        private void CreateMembers()
        {
            var today = new BusinessClock(new BusinessClockOptions()).Today;
            foreach (var demo in Members)
            {
                var identification = Identification.Create(demo.Identification);

                // La identificación es única también entre borrados (S-36).
                if (_context.Members.IgnoreQueryFilters().Any(m => m.Identification == identification))
                {
                    continue;
                }

                var member = Member.Register(
                    demo.FirstName,
                    demo.LastName,
                    identification,
                    demo.BirthDate,
                    demo.Email,
                    MobilePhone.Create(demo.Phone),
                    demo.Address,
                    EmergencyContact.Create(demo.EmergencyName, MobilePhone.Create(demo.EmergencyPhone)),
                    today);
                _context.Members.Add(member);
            }

            _context.SaveChanges();
        }
    }
}
