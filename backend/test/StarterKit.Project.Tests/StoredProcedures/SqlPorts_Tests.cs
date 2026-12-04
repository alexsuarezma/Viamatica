using System;
using System.Threading.Tasks;
using NSubstitute;
using Npgsql;
using Shouldly;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Dashboard;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Security.Welcome;
using StarterKit.Project.App.Shared.Data;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.EntityFrameworkCore.Queries;
using StarterKit.Project.Tests.Fakes;
using Xunit;

namespace StarterKit.Project.Tests.StoredProcedures
{
    public class SqlPorts_Tests : ProjectTestBase
    {
        private static readonly DateOnly Today = new(2026, 12, 4);

        [Fact]
        public void Test_module_replaces_sql_ports_with_fakes()
        {
            Resolve<ITicketCodeGenerator>().ShouldBeOfType<FakeTicketCodeGenerator>();
            Resolve<IMenuQueries>().ShouldBeOfType<FakeMenuQueries>();
            Resolve<IWelcomeQueries>().ShouldBeOfType<FakeWelcomeQueries>();
            Resolve<IDashboardQueries>().ShouldBeOfType<FakeDashboardQueries>();
            Resolve<IDeskSessionMaintenance>().ShouldBeOfType<FakeDeskSessionMaintenance>();
        }

        [Fact]
        public async Task Fake_generator_counts_per_type_and_date_and_exhausts_after_9999()
        {
            var generator = new FakeTicketCodeGenerator();

            (await generator.NextAsync("INS", Today)).Value.ShouldBe("INS0001");
            (await generator.NextAsync("INS", Today)).Value.ShouldBe("INS0002");
            (await generator.NextAsync("PAG", Today)).Value.ShouldBe("PAG0001");
            (await generator.NextAsync("INS", Today.AddDays(1))).Value.ShouldBe("INS0001");

            generator.SetLastNumber("INS", Today, TicketCode.MaxNumber);
            var ex = await Should.ThrowAsync<BusinessRuleException>(() => generator.NextAsync("INS", Today));
            ex.Key.ShouldBe("TicketSequenceExhausted");
        }

        [Fact]
        public async Task Sql_generator_parses_the_code_returned_by_the_function()
        {
            var executor = Substitute.For<IStoredProcedureExecutor>();
            executor.ScalarAsync<string>(StoredProcedureNames.TicketNextCode, Arg.Any<DbParam[]>()).Returns("PAG0042");

            var code = await new SqlTicketCodeGenerator(executor).NextAsync("PAG", Today);

            code.Value.ShouldBe("PAG0042");
        }

        [Fact]
        public async Task Sql_generator_translates_sequence_exhausted_to_business_rule()
        {
            var executor = Substitute.For<IStoredProcedureExecutor>();
            executor.ScalarAsync<string>(StoredProcedureNames.TicketNextCode, Arg.Any<DbParam[]>())
                .Returns<Task<string>>(_ => throw new PostgresException(
                    SqlTicketCodeGenerator.SequenceExhaustedMessage, "ERROR", "ERROR", "P0001"));

            var ex = await Should.ThrowAsync<BusinessRuleException>(
                () => new SqlTicketCodeGenerator(executor).NextAsync("INS", Today));

            ex.Key.ShouldBe("TicketSequenceExhausted");
        }

        [Fact]
        public async Task Sql_generator_does_not_hide_other_database_errors()
        {
            var executor = Substitute.For<IStoredProcedureExecutor>();
            executor.ScalarAsync<string>(StoredProcedureNames.TicketNextCode, Arg.Any<DbParam[]>())
                .Returns<Task<string>>(_ => throw new PostgresException("fk", "ERROR", "ERROR", "23503"));

            await Should.ThrowAsync<PostgresException>(() => new SqlTicketCodeGenerator(executor).NextAsync("XXX", Today));
        }
    }
}
