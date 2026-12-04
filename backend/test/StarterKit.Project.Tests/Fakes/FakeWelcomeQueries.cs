using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StarterKit.Project.App.Security.Welcome;

namespace StarterKit.Project.Tests.Fakes
{
    /// <summary>
    /// Sustituye a <c>SqlWelcomeQueries</c>: devuelve el resumen configurado por usuario; si no hay, uno vacío con
    /// alcance NONE. Guarda la última fecha consultada.
    /// </summary>
    public class FakeWelcomeQueries : IWelcomeQueries
    {
        private readonly Dictionary<long, WelcomeSummaryRow> _byUser = new();

        public DateOnly? LastBusinessDate { get; private set; }

        public void SetForUser(long userId, WelcomeSummaryRow summary) => _byUser[userId] = summary;

        public Task<WelcomeSummaryRow> GetSummaryAsync(long userId, DateOnly businessDate)
        {
            LastBusinessDate = businessDate;
            return Task.FromResult(
                _byUser.TryGetValue(userId, out var summary) ? summary : new WelcomeSummaryRow { Scope = WelcomeScopes.None });
        }
    }
}
