using System;
using Abp.Application.Services.Dto;

namespace StarterKit.Project.App.Attention.DeskSessions.Dto
{
    public class DeskSessionDto : EntityDto<int>
    {
        public int DeskId { get; set; }
        public string DeskName { get; set; }
        public long UserId { get; set; }
        public string UserName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime LastHeartbeatTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string EndReason { get; set; }
    }

}
