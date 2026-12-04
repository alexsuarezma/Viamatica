using System;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.Tests.App.Shared
{
    /// <summary>Reloj de negocio controlable para pruebas de reglas "del día". <see cref="Now"/> es hora de negocio.</summary>
    public class FakeBusinessClock : IBusinessClock
    {
        /// <summary>Hora de negocio actual (UTC-5, Ecuador no tiene horario de verano). La usa el contenedor de pruebas.</summary>
        public FakeBusinessClock()
            : this(DateTime.UtcNow.AddHours(-5))
        {
        }

        public FakeBusinessClock(DateTime now)
        {
            Now = now;
        }

        public string TimeZoneId => BusinessClockOptions.DefaultTimeZoneId;

        public DateTime Now { get; set; }

        public DateOnly Today => DateOnly.FromDateTime(Now);

        public DateTime ToBusinessTime(DateTime utc) => utc.AddHours(-5);

        public void Advance(TimeSpan span) => Now = Now.Add(span);
    }
}
