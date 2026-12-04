using System;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization.Users;
using Abp.Events.Bus;
using Abp.Events.Bus.Entities;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using StarterKit.Project.EntityFrameworkCore.Seed;
using Testcontainers.PostgreSql;
using Xunit;

namespace StarterKit.Project.IntegrationTests
{
    /// <summary>
    /// Un PostgreSQL 16 por corrida: aplica las migraciones y el seed completo (catálogos, roles, matriz, menú, funciones SQL),
    /// igual que el Migrator. Cada prueba usa datos propios (nombres únicos) para no depender del orden.
    /// </summary>
    public sealed class PostgresFixture : IAsyncLifetime
    {
        // Clave y contraseña SOLO de pruebas (no son secretos reales).
        public static readonly string EncryptionKey =
            Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)(i * 11)).ToArray());
        public const string AdminPassword = "Admin.Integracion2026!";
        public const int TenantId = 1;

        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .Build();

        public string ConnectionString { get; private set; }

        public async Task InitializeAsync()
        {
            Clock.Provider = ClockProviders.Utc; // como ProjectCoreModule (S-03)
            FieldEncryptionProvider.Configure(new DeterministicAesFieldEncryptor(EncryptionKey));

            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();

            using var context = CreateContext();
            await context.Database.MigrateAsync();
            SeedHelper.SeedHostDb(context, AdminPassword);
        }

        public Task DisposeAsync() => _container.DisposeAsync().AsTask();

        public ProjectDbContext CreateContext()
        {
            var builder = new DbContextOptionsBuilder<ProjectDbContext>();
            ProjectDbContextConfigurer.Configure(builder, ConnectionString);
            var context = new ProjectDbContext(builder.Options)
            {
                EntityChangeEventHelper = NullEntityChangeEventHelper.Instance,
                EventBus = NullEventBus.Instance,
                SuppressAutoSetTenantId = true
            };
            return context;
        }

        public async Task<NpgsqlConnection> OpenConnectionAsync()
        {
            var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            return connection;
        }

        /// <summary>Usuario ACT del tenant Default con el rol indicado (sin pasar por Identity: basta para FKs y funciones).</summary>
        public async Task<long> CreateUserAsync(string roleName)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];
            await using var context = CreateContext();
            var user = new User
            {
                TenantId = TenantId,
                UserName = "it" + suffix + "01",
                Name = "Integracion",
                Surname = "Prueba",
                EmailAddress = $"it{suffix}@correo.com",
                Password = "hash-de-prueba",
                IsEmailConfirmed = true
            };
            user.SetIdentification(App.Shared.ValueObjects.Identification.Create("09" + NextNumber().ToString("D8")));
            user.SetNormalizedNames();
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var role = await context.Roles.IgnoreQueryFilters().SingleAsync(r => r.TenantId == TenantId && r.Name == roleName);
            context.UserRoles.Add(new UserRole(TenantId, user.Id, role.Id));
            await context.SaveChangesAsync();
            return user.Id;
        }

        private static int _number;

        /// <summary>Número único por corrida para identificaciones y nombres de prueba.</summary>
        public static int NextNumber() => System.Threading.Interlocked.Increment(ref _number);

        public async Task<long> GetAdminUserIdAsync()
        {
            await using var context = CreateContext();
            return await context.Users.IgnoreQueryFilters()
                .Where(u => u.TenantId == TenantId && u.UserName == StaticUserNames.Admin)
                .Select(u => u.Id)
                .SingleAsync();
        }
    }

    [CollectionDefinition(Name)]
    public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
        public const string Name = "PostgreSQL";
    }
}
