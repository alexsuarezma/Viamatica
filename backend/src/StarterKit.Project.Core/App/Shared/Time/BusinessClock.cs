using System;
using Abp.Dependency;

namespace StarterKit.Project.App.Shared.Time
{
    public class BusinessClock : IBusinessClock, ISingletonDependency
    {
        private readonly TimeZoneInfo _zone;

        public BusinessClock(BusinessClockOptions options)
        {
            var id = string.IsNullOrWhiteSpace(options.TimeZoneId) ? BusinessClockOptions.DefaultTimeZoneId : options.TimeZoneId.Trim();
            _zone = ResolveZone(id);
            TimeZoneId = id;
        }

        public string TimeZoneId { get; }

        public DateTime Now => ToBusinessTime(UtcNow);

        public DateOnly Today => DateOnly.FromDateTime(Now);

        public DateTime ToBusinessTime(DateTime utc)
        {
            var asUtc = DateTime.SpecifyKind(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc, DateTimeKind.Utc);
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(asUtc, _zone), DateTimeKind.Unspecified);
        }

        /// <summary>Instante actual en UTC; virtual para poder controlarlo en pruebas.</summary>
        protected virtual DateTime UtcNow => DateTime.UtcNow;

        private static TimeZoneInfo ResolveZone(string id)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException)
            {
                if (id == BusinessClockOptions.DefaultTimeZoneId)
                {
                    try
                    {
                        return TimeZoneInfo.FindSystemTimeZoneById(BusinessClockOptions.WindowsDefaultTimeZoneId);
                    }
                    catch (Exception inner) when (inner is TimeZoneNotFoundException || inner is InvalidTimeZoneException)
                    {
                        // Contenedor sin tzdata: Ecuador continental no tiene horario de verano (UTC-5 fijo).
                        return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(-5), id, id);
                    }
                }

                throw new InvalidOperationException(
                    $"La zona horaria de negocio '{id}' (App:BusinessTimeZone) no existe en este sistema.", ex);
            }
        }
    }
}
