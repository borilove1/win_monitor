using LiteDB;

namespace WinMonitor.Server.Services
{
    public class AuditLogService : IDisposable
    {
        private readonly LiteDatabase _db;
        private readonly ILiteCollection<AuditLogEntry> _logs;
        private readonly ILogger<AuditLogService> _logger;

        public AuditLogService(ILogger<AuditLogService> logger)
        {
            _logger = logger;
            var dbPath = Path.Combine(AppContext.BaseDirectory, "data", "winmonitor.db");
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            _db = new LiteDatabase(dbPath);
            _logs = _db.GetCollection<AuditLogEntry>("audit_logs");
            _logs.EnsureIndex(x => x.Timestamp);
            _logs.EnsureIndex(x => x.AgentId);
        }

        public void Log(string category, string agentId, string message, string? ip = null, string? user = null)
        {
            var entry = new AuditLogEntry
            {
                Id = ObjectId.NewObjectId(),
                Timestamp = DateTime.Now,
                Category = category,
                AgentId = agentId,
                Message = message,
                Ip = ip ?? "",
                User = user ?? ""
            };

            _logs.Insert(entry);
            _logger.LogInformation("[감사로그] [{Category}] Agent:{AgentId} - {Message}",
                category, agentId, message);
        }

        public List<AuditLogEntry> GetRecent(int count = 100, string? agentId = null)
        {
            var query = _logs.Query().OrderByDescending(x => x.Timestamp);

            if (!string.IsNullOrEmpty(agentId))
                return query.Where(x => x.AgentId == agentId).Limit(count).ToList();

            return query.Limit(count).ToList();
        }

        public List<AuditLogEntry> GetByDateRange(DateTime from, DateTime to, string? agentId = null)
        {
            var query = _logs.Query()
                .Where(x => x.Timestamp >= from && x.Timestamp <= to)
                .OrderByDescending(x => x.Timestamp);

            if (!string.IsNullOrEmpty(agentId))
                return query.Where(x => x.AgentId == agentId).ToList();

            return query.ToList();
        }

        public void Dispose()
        {
            _db?.Dispose();
        }
    }

    public class AuditLogEntry
    {
        public ObjectId Id { get; set; } = ObjectId.NewObjectId();
        public DateTime Timestamp { get; set; }
        public string Category { get; set; } = "";
        public string AgentId { get; set; } = "";
        public string Message { get; set; } = "";
        public string Ip { get; set; } = "";
        public string User { get; set; } = "";
    }
}
