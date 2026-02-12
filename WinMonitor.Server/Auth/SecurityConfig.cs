namespace WinMonitor.Server.Auth
{
    public class SecurityConfig
    {
        public AllowedAgent[] AllowedAgents { get; set; } = Array.Empty<AllowedAgent>();
        public string[] DashboardAllowedIps { get; set; } = Array.Empty<string>();
        public string JwtSecret { get; set; } = "";
        public int JwtExpirationHours { get; set; } = 12;
        public UserConfig[] Users { get; set; } = Array.Empty<UserConfig>();
    }

    public class AllowedAgent
    {
        public string AgentId { get; set; } = "";
        public string ApiKey { get; set; } = "";
        public string AllowedIp { get; set; } = "";
    }

    public class UserConfig
    {
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string Role { get; set; } = "BranchUser";
        public string BranchScope { get; set; } = "";
    }
}
