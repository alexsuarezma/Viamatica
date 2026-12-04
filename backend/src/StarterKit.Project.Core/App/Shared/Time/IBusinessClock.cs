using System;

namespace StarterKit.Project.App.Shared.Time
{
    /// <summary>
    /// Reloj de negocio (America/Guayaquil por defecto). Toda regla "del día" (turnos, edad, vigencia de membresías)
    /// usa este puerto; nunca <c>DateTime.Now</c>.
    /// </summary>
    public interface IBusinessClock
    {
        /// <summary>Id de la zona horaria de negocio (p. ej. America/Guayaquil).</summary>
        string TimeZoneId { get; }

        /// <summary>Fecha y hora actuales en la zona de negocio (Kind = Unspecified).</summary>
        DateTime Now { get; }

        /// <summary>Fecha actual en la zona de negocio.</summary>
        DateOnly Today { get; }

        /// <summary>Convierte un instante UTC a la hora de negocio.</summary>
        DateTime ToBusinessTime(DateTime utc);
    }
}
