using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;
using Abp.Application.Services.Dto;
using Abp.UI;
using StarterKit.Project.Users;
using StarterKit.Project.Users.Dto;

namespace StarterKit.Project.Tests.Users
{
    public class UserAppService_Tests : ProjectTestBase
    {
        private readonly IUserAppService _userAppService;

        public UserAppService_Tests()
        {
            _userAppService = Resolve<IUserAppService>();
        }

        [Fact]
        public async Task GetUsers_Test()
        {
            // Act
            var output = await _userAppService.GetAllAsync(new PagedUserResultRequestDto{MaxResultCount=20, SkipCount=0} );

            // Assert
            output.Items.Count.ShouldBeGreaterThan(0);
        }

        [Fact]
        public async Task CreateUser_Test()
        {
            // Act
            await _userAppService.CreateAsync(
                new CreateUserDto
                {
                    EmailAddress = "john@volosoft.com",
                    IsActive = true,
                    Name = "John",
                    Surname = "Nash",
                    Password = "Clave.Segura9",
                    UserName = "john.nash12"
                });

            await UsingDbContextAsync(async context =>
            {
                var johnNashUser = await context.Users.FirstOrDefaultAsync(u => u.UserName == "john.nash12");
                johnNashUser.ShouldNotBeNull();
            });
        }

        [Theory]
        [InlineData("corto1", "Clave.Segura9")]
        [InlineData("1juan.perez12", "Clave.Segura9")]
        [InlineData("juan_perez12", "Clave.Segura9")]
        [InlineData("juan.perez1", "Clave.Segura9")]
        public async Task CreateUser_con_nombre_invalido_lanza_UserFriendlyException(string userName, string password)
        {
            await Should.ThrowAsync<UserFriendlyException>(() => _userAppService.CreateAsync(NewUser(userName, password)));
        }

        [Theory]
        [InlineData("123qwe")]
        [InlineData("clavesegura9!")]
        [InlineData("CLAVESEGURA9!")]
        [InlineData("ClaveSegura!!")]
        [InlineData("ClaveSegura99")]
        [InlineData("Clave Segura9!")]
        [InlineData("Cl4ve!")]
        public async Task CreateUser_con_contrasena_invalida_lanza_UserFriendlyException(string password)
        {
            await Should.ThrowAsync<UserFriendlyException>(() => _userAppService.CreateAsync(NewUser("juan.perez12", password)));
        }

        private static CreateUserDto NewUser(string userName, string password) => new CreateUserDto
        {
            EmailAddress = "juan@example.com",
            IsActive = true,
            Name = "Juan",
            Surname = "Perez",
            Password = password,
            UserName = userName
        };
    }
}
