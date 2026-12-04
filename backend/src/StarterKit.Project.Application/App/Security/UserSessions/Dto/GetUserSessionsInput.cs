using Abp.Application.Services.Dto;

namespace StarterKit.Project.App.Security.UserSessions.Dto
{
    public class GetUserSessionsInput : PagedAndSortedResultRequestDto
    {
        public long? UserId { get; set; }

        public bool OnlyActive { get; set; }
    }
}
