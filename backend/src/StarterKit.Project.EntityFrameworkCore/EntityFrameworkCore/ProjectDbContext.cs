using Microsoft.EntityFrameworkCore;
using Abp.Authorization.Users;
using Abp.Zero.EntityFrameworkCore;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using StarterKit.Project.MultiTenancy;

namespace StarterKit.Project.EntityFrameworkCore
{
    public class ProjectDbContext : AbpZeroDbContext<Tenant, Role, User, ProjectDbContext>
    {
        /* Define a DbSet for each entity of the application */

        // Security
        public DbSet<UserSession> UserSessions { get; set; }
        public DbSet<UserStatus> UserStatuses { get; set; }
        public DbSet<Menu> Menus { get; set; }
        public DbSet<RoleMenu> RoleMenus { get; set; }

        // Attention
        public DbSet<FrontDesk> FrontDesks { get; set; }
        public DbSet<UserDesk> UserDesks { get; set; }
        public DbSet<DeskSession> DeskSessions { get; set; }
        public DbSet<AttentionType> AttentionTypes { get; set; }
        public DbSet<AttentionStatus> AttentionStatuses { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<Attention> Attentions { get; set; }
        public DbSet<TicketSequence> TicketSequences { get; set; }

        // Members
        public DbSet<Member> Members { get; set; }

        // Memberships
        public DbSet<Plan> Plans { get; set; }
        public DbSet<Benefit> Benefits { get; set; }
        public DbSet<MembershipStatus> MembershipStatuses { get; set; }
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<Membership> Memberships { get; set; }
        public DbSet<MembershipPaymentMethodChange> MembershipPaymentMethodChanges { get; set; }
        public DbSet<Payment> Payments { get; set; }

        public ProjectDbContext(DbContextOptions<ProjectDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ChangeAbpTablePrefix<Tenant, Role, User>("");
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectDbContext).Assembly);

            // Datos sensibles cifrados (AES-256 determinístico, varchar(1100)). Sólo búsquedas por igualdad. ADR-002.
            // Los de Members están en MemberConfiguration.
            modelBuilder.Entity<User>(b =>
            {
                b.Property(u => u.EmailAddress).IsEncrypted();
                b.Property(u => u.NormalizedEmailAddress).IsEncrypted();
                b.Property(u => u.Identification).IsEncrypted();
            });
            modelBuilder.Entity<UserAccount>(b => b.Property(u => u.EmailAddress).IsEncrypted());
            modelBuilder.Entity<UserLoginAttempt>(b => b.Property(u => u.UserNameOrEmailAddress).IsEncrypted());
        }
    }
}
