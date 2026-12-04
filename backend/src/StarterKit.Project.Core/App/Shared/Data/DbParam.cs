using System.Data;

namespace StarterKit.Project.App.Shared.Data
{
    /// <summary>Parámetro agnóstico de proveedor para funciones y procedimientos. El nombre lleva prefijo <c>p_</c>.</summary>
    public sealed class DbParam
    {
        public DbParam(string name, object value, DbType? dbType = null)
        {
            Name = name;
            Value = value;
            DbType = dbType;
        }

        public string Name { get; }
        public object Value { get; }
        public DbType? DbType { get; }
    }
}
