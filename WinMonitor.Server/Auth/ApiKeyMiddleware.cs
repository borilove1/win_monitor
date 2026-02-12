using Microsoft.Extensions.Options;

namespace WinMonitor.Server.Auth
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ApiKeyMiddleware> _logger;
        private readonly SecurityConfig _security;

        public ApiKeyMiddleware(RequestDelegate next, ILogger<ApiKeyMiddleware> logger,
            IOptions<SecurityConfig> security)
        {
            _next = next;
            _logger = logger;
            _security = security.Value;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "";

            // 정적 파일, SignalR Hub는 API Key 검증 스킵
            if (!path.StartsWith("/api/"))
            {
                await _next(context);
                return;
            }

            // 인증 엔드포인트는 스킵 (로그인)
            if (path.StartsWith("/api/auth/"))
            {
                await _next(context);
                return;
            }

            var apiKey = context.Request.Headers["X-Api-Key"].FirstOrDefault();
            var agentId = context.Request.Headers["X-Agent-Id"].FirstOrDefault();
            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();

            // JWT Bearer 토큰이 있으면 → 대시보드 요청
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            {
                var token = authHeader.Substring(7);
                var principal = JwtHelper.ValidateToken(token, _security.JwtSecret);
                if (principal != null)
                {
                    context.User = principal;
                    await _next(context);
                    return;
                }
                _logger.LogWarning("[인증실패] 유효하지 않은 JWT - IP: {IP}, Path: {Path}",
                    context.Connection.RemoteIpAddress, path);
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"error\":\"Unauthorized\",\"message\":\"토큰이 만료되었거나 유효하지 않습니다. 다시 로그인하세요.\"}");
                return;
            }

            // API Key 검증 (Agent 요청)
            if (string.IsNullOrEmpty(apiKey))
            {
                // API Key도 JWT도 없으면 → 대시보드 GET 요청 허용 (agents, logs)
                if ((path.StartsWith("/api/agents") || path.StartsWith("/api/logs")) && context.Request.Method == "GET")
                {
                    await _next(context);
                    return;
                }

                _logger.LogWarning("[인증실패] 인증 정보 없음 - IP: {IP}, Path: {Path}",
                    context.Connection.RemoteIpAddress, path);
                context.Response.StatusCode = 403;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"error\":\"Forbidden\",\"message\":\"로그인이 필요합니다.\"}");
                return;
            }

            // AllowedAgents 목록에서 검증
            var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "";
            var allowed = _security.AllowedAgents.FirstOrDefault(a =>
                string.Equals(a.AgentId, agentId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(a.ApiKey, apiKey, StringComparison.Ordinal));

            if (allowed == null)
            {
                // AllowedAgents가 샘플 데이터만 있으면 개발 모드로 통과
                var isSampleOnly = _security.AllowedAgents.Length <= 1 &&
                    (_security.AllowedAgents.Length == 0 ||
                     _security.AllowedAgents[0].AgentId == "SAMPLE-AGENT-01");

                if (isSampleOnly)
                {
                    _logger.LogDebug("[개발모드] API Key 검증 스킵 - AgentId: {AgentId}", agentId);
                    await _next(context);
                    return;
                }

                _logger.LogWarning("[인증실패] API Key 불일치 - AgentId: {AgentId}, IP: {IP}",
                    agentId, remoteIp);
                context.Response.StatusCode = 403;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"error\":\"Forbidden\",\"message\":\"API Key가 유효하지 않습니다.\"}");
                return;
            }

            // IP 화이트리스트 검증 (설정된 경우)
            if (!string.IsNullOrEmpty(allowed.AllowedIp))
            {
                var cleanIp = remoteIp.Replace("::ffff:", "");
                if (!string.Equals(cleanIp, allowed.AllowedIp, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("[인증실패] IP 불일치 - AgentId: {AgentId}, Expected: {Expected}, Actual: {Actual}",
                        agentId, allowed.AllowedIp, remoteIp);
                    context.Response.StatusCode = 403;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"error\":\"Forbidden\",\"message\":\"허용되지 않은 IP입니다.\"}");
                    return;
                }
            }

            _logger.LogDebug("[인증성공] AgentId: {AgentId}, IP: {IP}", agentId, remoteIp);
            await _next(context);
        }
    }
}
