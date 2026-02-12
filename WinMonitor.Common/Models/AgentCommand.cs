using System;
using WinMonitor.Common.Enums;

namespace WinMonitor.Common.Models
{
    public class AgentCommand
    {
        public string CommandId { get; set; }
        public string AgentId { get; set; }
        public CommandType Type { get; set; }
        public string Target { get; set; }
        public string BatPath { get; set; }
        public CommandStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string Result { get; set; }
    }
}
