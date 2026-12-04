using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Runtime.Session;
using Abp.UI;
using NSubstitute;
using Shouldly;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserSessions.Dto;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    public class UserSessionAppService_Tests : ProjectTestBase
    {
        private readonly UserSessionManager _manager;
        private readonly IUserSessionAppService _service;

        public UserSessionAppService_Tests()
        {
            _manager = Resolve<UserSessionManager>();
            _service = Resolve<IUserSessionAppService>();
        }

        private Task<UserSession> StartAsync(string jti, long userId = 1)
        {
            return _manager.StartAsync(userId, 1, jti, Abp.Timing.Clock.Now.AddHours(1), "127.0.0.1", "xunit");
        }

        private void LoginAsUserWithoutPermissions()
        {
            var user = User.CreateTenantAdminUser(1, "sinpermisos@test.local");
            user.UserName = "sin.permisos01";
            user.Password = "no-importa";
            user.IsActive = true;
            user.IsEmailConfirmed = true;
            UsingDbContext(context => context.Users.Add(user));

            AbpSession.UserId = user.Id;
        }

        [Fact]
        public async Task GetAll_Should_Filter_Only_Active_Sessions()
        {
            await StartAsync("jti-activa");
            await StartAsync("jti-cerrada");
            await _manager.EndAsync("jti-cerrada");

            var all = await _service.GetAll(new GetUserSessionsInput { MaxResultCount = 50 });
            var onlyActive = await _service.GetAll(new GetUserSessionsInput { OnlyActive = true, MaxResultCount = 50 });

            all.TotalCount.ShouldBe(2);
            onlyActive.TotalCount.ShouldBe(1);
            onlyActive.Items[0].IsActive.ShouldBeTrue();
            onlyActive.Items[0].LogoutTime.ShouldBeNull();
        }

        [Fact]
        public async Task GetAll_Should_Filter_By_User()
        {
            await StartAsync("jti-u1", userId: 1);

            var other = await _service.GetAll(new GetUserSessionsInput { UserId = 999, MaxResultCount = 50 });

            other.TotalCount.ShouldBe(0);
        }

        [Fact]
        public async Task GetAll_Without_Permission_Should_Throw()
        {
            LoginAsUserWithoutPermissions();

            await Should.ThrowAsync<AbpAuthorizationException>(
                () => _service.GetAll(new GetUserSessionsInput()));
        }

        [Fact]
        public async Task Revoke_Without_ChangeStatus_Permission_Should_Throw()
        {
            var session = await StartAsync("jti-sin-permiso");
            LoginAsUserWithoutPermissions();

            await Should.ThrowAsync<AbpAuthorizationException>(
                () => _service.Revoke(new EntityDto<Guid>(session.Id)));
        }

        [Fact]
        public async Task Revoke_Should_Revoke_Another_Session()
        {
            var session = await StartAsync("jti-otra");

            await _service.Revoke(new EntityDto<Guid>(session.Id));

            (await _manager.IsRevokedAsync("jti-otra")).ShouldBeTrue();
        }

        [Fact]
        public async Task Revoke_Own_Session_Should_Throw_UserFriendlyException()
        {
            var session = await StartAsync("jti-propia");
            var principalAccessor = Substitute.For<IPrincipalAccessor>();
            principalAccessor.Principal.Returns(
                new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(UserSessionConsts.JtiClaimType, "jti-propia") })));
            ((UserSessionAppService)_service).PrincipalAccessor = principalAccessor;

            await Should.ThrowAsync<UserFriendlyException>(
                () => _service.Revoke(new EntityDto<Guid>(session.Id)));

            (await _manager.IsRevokedAsync("jti-propia")).ShouldBeFalse();
        }
    }
}
