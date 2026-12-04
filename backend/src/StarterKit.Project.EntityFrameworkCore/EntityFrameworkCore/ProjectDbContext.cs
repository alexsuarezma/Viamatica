using Microsoft.EntityFrameworkCore;
using Abp.Authorization.Users;
using Abp.Zero.EntityFrameworkCore;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using StarterKit.Project.MultiTenancy;

namespace StarterKit.Project.EntityFrameworkCore
{
    public class ProjectDbContext : AbpZeroDbContext<Tenant, Role, User, ProjectDbContext>
    {
        /* Define a DbSet for each entity of the application */

        // TODO(database-engineer): F1-03 lo agrega temporalmente; la configuración y la migración de UserSessions son suyas.
        public DbSet<UserSession> UserSessions { get; set; }

        public ProjectDbContext(DbContextOptions<ProjectDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ChangeAbpTablePrefix<Tenant, Role, User>("");

            // Datos sensibles cifrados (AES-256 determinístico, varchar(512)). Sólo búsquedas por igualdad. ADR-002.
            // User.Identification se agrega aquí cuando exista (F2-01): .Property(u => u.Identification).IsEncrypted().
            modelBuilder.Entity<User>(b =>
            {
                b.Property(u => u.EmailAddress).IsEncrypted();
                b.Property(u => u.NormalizedEmailAddress).IsEncrypted();
            });
            modelBuilder.Entity<UserAccount>(b => b.Property(u => u.EmailAddress).IsEncrypted());
            modelBuilder.Entity<UserLoginAttempt>(b => b.Property(u => u.UserNameOrEmailAddress).IsEncrypted());
        }
    }
}
