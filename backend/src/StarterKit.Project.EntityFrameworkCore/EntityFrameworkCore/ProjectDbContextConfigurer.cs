using System;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace StarterKit.Project.EntityFrameworkCore
{
    public static class ProjectDbContextConfigurer
    {
        static ProjectDbContextConfigurer()
        {
            /* ABP stores DateTime values with Kind=Unspecified/Local; Npgsql 6+ rejects them for "timestamp with time zone" unless legacy behavior is enabled */
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        }

        public static void Configure(DbContextOptionsBuilder<ProjectDbContext> builder, string connectionString)
        {
            builder.UseNpgsql(connectionString);
        }

        public static void Configure(DbContextOptionsBuilder<ProjectDbContext> builder, DbConnection connection)
        {
            builder.UseNpgsql(connection);
        }
    }
}
