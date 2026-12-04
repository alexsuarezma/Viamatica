using Microsoft.EntityFrameworkCore;
using Abp.Zero.EntityFrameworkCore;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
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
        }
    }
}
