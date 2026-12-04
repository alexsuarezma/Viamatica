using System;

namespace StarterKit.Project.App.Shared.Logging
{
    /// <summary>
    /// Marca una propiedad (o campo) como sensible: su valor nunca se escribe en los logs
    /// (la política de destructuring de Serilog lo enmascara y la auditoría de EF sólo registra su nombre).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class SensitiveDataAttribute : Attribute
    {
    }
}
