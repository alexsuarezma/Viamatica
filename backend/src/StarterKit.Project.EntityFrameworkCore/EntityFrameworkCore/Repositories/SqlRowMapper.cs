using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace StarterKit.Project.EntityFrameworkCore.Repositories
{
    /// <summary>
    /// Mapea filas de un <see cref="DbDataReader"/> a objetos. Compara columnas y propiedades sin distinguir
    /// mayúsculas ni guiones bajos (<c>tickets_issued</c> = <c>TicketsIssued</c>) y convierte tipos
    /// (DateOnly/DateTime, decimal, long, enums, nullables).
    /// </summary>
    public static class SqlRowMapper
    {
        private static readonly ConcurrentDictionary<Type, IReadOnlyDictionary<string, PropertyInfo>> PropertyCache = new();

        public static string NormalizeName(string name) =>
            name.Replace("_", string.Empty).ToLowerInvariant();

        public static T MapRow<T>(DbDataReader reader) where T : new()
        {
            var props = PropertyCache.GetOrAdd(typeof(T), BuildPropertyMap);
            var item = new T();

            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (!props.TryGetValue(NormalizeName(reader.GetName(i)), out var prop))
                {
                    continue;
                }

                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                try
                {
                    prop.SetValue(item, ConvertValue(value, prop.PropertyType));
                }
                catch (Exception ex) when (ex is InvalidCastException || ex is FormatException || ex is OverflowException || ex is ArgumentException)
                {
                    // Sin el valor ni la excepción interna (su mensaje podría contenerlo).
                    throw new InvalidOperationException(
                        $"No se pudo convertir la columna '{reader.GetName(i)}' ({ex.GetType().Name}) a {prop.PropertyType.Name} en {typeof(T).Name}.");
                }
            }

            return item;
        }

        public static IDictionary<string, object> MapRowToDictionary(DbDataReader reader)
        {
            var row = new Dictionary<string, object>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }

            return row;
        }

        public static T ConvertTo<T>(object value) => (T)ConvertValue(value, typeof(T));

        public static object ConvertValue(object value, Type targetType)
        {
            var underlying = Nullable.GetUnderlyingType(targetType);
            var type = underlying ?? targetType;

            if (value == null || value is DBNull)
            {
                return type.IsValueType && underlying == null ? Activator.CreateInstance(type) : null;
            }

            if (type.IsInstanceOfType(value))
            {
                return value;
            }

            if (type.IsEnum)
            {
                return value is string s
                    ? Enum.Parse(type, s, ignoreCase: true)
                    : Enum.ToObject(type, Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture));
            }

            if (type == typeof(DateOnly))
            {
                return value switch
                {
                    DateTime dt => DateOnly.FromDateTime(dt),
                    DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
                    _ => DateOnly.Parse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
                };
            }

            if (type == typeof(DateTime))
            {
                return value switch
                {
                    DateOnly d => d.ToDateTime(TimeOnly.MinValue),
                    DateTimeOffset dto => dto.UtcDateTime,
                    _ => Convert.ToDateTime(value, CultureInfo.InvariantCulture)
                };
            }

            if (type == typeof(DateTimeOffset) && value is DateTime utc)
            {
                return new DateTimeOffset(utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc);
            }

            if (type == typeof(TimeOnly) && value is TimeSpan ts)
            {
                return TimeOnly.FromTimeSpan(ts);
            }

            if (type == typeof(Guid))
            {
                return value is Guid ? value : Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture));
            }

            return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }

        private static IReadOnlyDictionary<string, PropertyInfo> BuildPropertyMap(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .GroupBy(p => NormalizeName(p.Name))
                .ToDictionary(g => g.Key, g => g.First());
    }
}
