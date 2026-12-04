using System;
using System.Linq;

namespace StarterKit.Project.Tests
{
    /// <summary>Clave de cifrado SOLO para pruebas (no es un secreto real).</summary>
    public static class TestEncryption
    {
        public static readonly string Key =
            Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)(i * 7)).ToArray());
    }
}
