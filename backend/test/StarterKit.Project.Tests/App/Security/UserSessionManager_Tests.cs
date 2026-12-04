using System;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using Microsoft.IdentityModel.JsonWebTokens;
using Shouldly;
using StarterKit.Project.App.Security.UserSessions;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    public class UserSessionManager_Tests : ProjectTestBase
    {
        private readonly UserSessionManager _manager;
        private readonly IRepository<UserSession, Guid> _repository;

        public UserSessionManager_Tests()
        {
            _manager = Resolve<UserSessionManager>();
            _repository = Resolve<IRepository<UserSession, Guid>>();
        }

        private Task<UserSession> StartAsync(string jti, long userId = 1, TimeSpan? lifetime = null)
        {
            return _manager.StartAsync(userId, 1, jti, Clock.Now.Add(lifetime ?? TimeSpan.FromHours(1)), "127.0.0.1", "xunit");
        }

        [Fact]
        public async Task Start_Should_Create_An_Active_Session()
        {
            var session = await StartAsync("jti-start");

            session.IsActive(Clock.Now).ShouldBeTrue();
            (await _repository.CountAsync(s => s.Jti == "jti-start")).ShouldBe(1);
            (await _manager.IsRevokedAsync("jti-start")).ShouldBeFalse();
        }

        [Fact]
        public async Task End_Should_Logout_And_Invalidate_Token()
        {
            await StartAsync("jti-logout");
            (await _manager.IsRevokedAsync("jti-logout")).ShouldBeFalse(); // llena la caché

            (await _manager.EndAsync("jti-logout")).ShouldBeTrue();

            var stored = await _repository.FirstOrDefaultAsync(s => s.Jti == "jti-logout");
            stored.LogoutTime.ShouldNotBeNull();
            (await _manager.IsRevokedAsync("jti-logout")).ShouldBeTrue();
            (await _manager.EndAsync("jti-logout")).ShouldBeFalse(); // idempotente
        }

        [Fact]
        public async Task Revoke_Should_Mark_Session_Revoked_By_Actor()
        {
            var session = await StartAsync("jti-revoke", userId: 2);

            await _manager.RevokeAsync(session.Id, byUserId: 1, currentJti: "jti-actor");

            var stored = await _repository.GetAsync(session.Id);
            stored.RevokedTime.ShouldNotBeNull();
            stored.RevokedByUserId.ShouldBe(1);
            (await _manager.IsRevokedAsync("jti-revoke")).ShouldBeTrue();
        }

        [Fact]
        public async Task Revoke_Should_Reject_The_Session_Of_The_Current_Token()
        {
            var session = await StartAsync("jti-own", userId: 1);

            var ex = await Should.ThrowAsync<UserFriendlyException>(
                () => _manager.RevokeAsync(session.Id, byUserId: 1, currentJti: "jti-own"));

            ex.Message.ShouldNotBeNullOrWhiteSpace();
            (await _manager.IsRevokedAsync("jti-own")).ShouldBeFalse();
        }

        [Fact]
        public void Jti_Claim_Constant_Should_Match_The_Registered_Claim_Name()
        {
            UserSessionConsts.JtiClaimType.ShouldBe(JwtRegisteredClaimNames.Jti);
        }

        [Fact]
        public async Task RevokeAll_Should_Revoke_Every_Active_Session_Of_The_User()
        {
            await StartAsync("jti-a", userId: 5);
            await StartAsync("jti-b", userId: 5);
            await StartAsync("jti-other", userId: 6);

            await _manager.RevokeAllAsync(5, byUserId: 1);

            (await _manager.IsRevokedAsync("jti-a")).ShouldBeTrue();
            (await _manager.IsRevokedAsync("jti-b")).ShouldBeTrue();
            (await _manager.IsRevokedAsync("jti-other")).ShouldBeFalse();
        }

        [Fact]
        public async Task Unknown_Or_Empty_Jti_Should_Be_Treated_As_Revoked()
        {
            (await _manager.IsRevokedAsync("no-existe")).ShouldBeTrue();
            (await _manager.IsRevokedAsync(null)).ShouldBeTrue();
        }

        [Fact]
        public void IsActive_Should_Be_False_After_Expiration()
        {
            var now = Clock.Now;
            var session = UserSession.Start(1, 1, "jti-exp", now, now.AddMinutes(1), null, null);

            session.IsActive(now.AddSeconds(30)).ShouldBeTrue();
            session.IsActive(now.AddMinutes(2)).ShouldBeFalse();
        }
    }
}
