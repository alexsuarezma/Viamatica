using System;
using Shouldly;
using StarterKit.Project.App.Shared.Time;
using Xunit;

namespace StarterKit.Project.Tests.App.Shared
{
    public class BusinessClock_Tests
    {
        private sealed class FixedUtcClock : BusinessClock
        {
            private readonly DateTime _utc;

            public FixedUtcClock(DateTime utc) : base(new BusinessClockOptions())
            {
                _utc = utc;
            }

            protected override DateTime UtcNow => _utc;
        }

        [Fact]
        public void Today_usa_la_fecha_de_Guayaquil_y_no_la_UTC()
        {
            // 02:30 UTC del 2 de enero = 21:30 del 1 de enero en Guayaquil (UTC-5)
            var clock = new FixedUtcClock(new DateTime(2025, 1, 2, 2, 30, 0, DateTimeKind.Utc));

            clock.Now.ShouldBe(new DateTime(2025, 1, 1, 21, 30, 0));
            clock.Today.ShouldBe(new DateOnly(2025, 1, 1));
        }

        [Fact]
        public void Today_cambia_de_dia_a_las_05_UTC()
        {
            var clock = new FixedUtcClock(new DateTime(2025, 1, 2, 5, 0, 0, DateTimeKind.Utc));

            clock.Today.ShouldBe(new DateOnly(2025, 1, 2));
        }

        [Fact]
        public void Zona_inexistente_falla_con_mensaje_claro()
        {
            Should.Throw<InvalidOperationException>(() => new BusinessClock(new BusinessClockOptions { TimeZoneId = "Mars/Olympus" }))
                .Message.ShouldContain("App:BusinessTimeZone");
        }

        [Fact]
        public void Zona_por_defecto_se_resuelve()
        {
            new BusinessClock(new BusinessClockOptions()).TimeZoneId.ShouldBe("America/Guayaquil");
        }
    }
}
