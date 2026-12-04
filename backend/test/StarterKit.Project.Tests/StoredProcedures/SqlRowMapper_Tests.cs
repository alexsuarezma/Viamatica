using System;
using Shouldly;
using StarterKit.Project.EntityFrameworkCore.Repositories;
using Xunit;

namespace StarterKit.Project.Tests.StoredProcedures
{
    public class SqlRowMapper_Tests
    {
        private enum Level { Low = 1, High = 2 }

        [Fact]
        public void NormalizeName_Ignores_Case_And_Underscores()
        {
            SqlRowMapper.NormalizeName("tickets_issued").ShouldBe(SqlRowMapper.NormalizeName("TicketsIssued"));
        }

        [Fact]
        public void ConvertValue_Handles_Dates()
        {
            var dt = new DateTime(2026, 12, 4, 10, 0, 0);

            SqlRowMapper.ConvertValue(dt, typeof(DateOnly)).ShouldBe(new DateOnly(2026, 12, 4));
            SqlRowMapper.ConvertValue(new DateOnly(2026, 12, 4), typeof(DateTime)).ShouldBe(new DateTime(2026, 12, 4));
            SqlRowMapper.ConvertValue(dt, typeof(DateOnly?)).ShouldBe(new DateOnly(2026, 12, 4));
        }

        [Fact]
        public void ConvertValue_Handles_Numbers_Enums_And_Nulls()
        {
            SqlRowMapper.ConvertValue(5L, typeof(int)).ShouldBe(5);
            SqlRowMapper.ConvertValue(5, typeof(decimal)).ShouldBe(5m);
            SqlRowMapper.ConvertValue(2, typeof(Level)).ShouldBe(Level.High);
            SqlRowMapper.ConvertValue("low", typeof(Level)).ShouldBe(Level.Low);
            SqlRowMapper.ConvertValue(DBNull.Value, typeof(int?)).ShouldBeNull();
            SqlRowMapper.ConvertValue(null, typeof(int)).ShouldBe(0);
        }
    }
}
