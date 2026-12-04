using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Serilog.Core;
using Serilog.Events;
using StarterKit.Project.App.Shared.Logging;

namespace StarterKit.Project.EntityFrameworkCore.Logging
{
    /// <summary>
    /// Política de Serilog: al destructurar un objeto (<c>{@Obj}</c>) enmascara las propiedades
    /// sensibles (<see cref="SensitiveDataAttribute"/>, <c>[DisableAuditing]</c> o nombre sensible).
    /// Los tipos sin propiedades sensibles siguen el destructuring por defecto.
    /// </summary>
    public class SensitiveDataDestructuringPolicy : IDestructuringPolicy
    {
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Cache = new();

        public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
        {
            result = null;

            if (value == null)
            {
                return false;
            }

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string || value is IEnumerable || value is Delegate)
            {
                return false;
            }

            var properties = Cache.GetOrAdd(type, t =>
                t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.GetIndexParameters().Length == 0 && p.CanRead)
                    .ToArray());

            if (!properties.Any(SensitiveDataRules.IsSensitive))
            {
                return false;
            }

            var members = new List<LogEventProperty>(properties.Length);
            foreach (var property in properties)
            {
                LogEventPropertyValue propertyValue;
                if (SensitiveDataRules.IsSensitive(property))
                {
                    propertyValue = new ScalarValue(SensitiveDataRules.Mask);
                }
                else
                {
                    try
                    {
                        propertyValue = propertyValueFactory.CreatePropertyValue(property.GetValue(value), true);
                    }
                    catch (Exception)
                    {
                        propertyValue = new ScalarValue("(no disponible)");
                    }
                }

                members.Add(new LogEventProperty(property.Name, propertyValue));
            }

            result = new StructureValue(members, type.Name);
            return true;
        }
    }
}
