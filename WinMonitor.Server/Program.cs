using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WinMonitor.Server.Auth;
using WinMonitor.Server.Endpoints;
using WinMonitor.Server.Hubs;
using WinMonitor.Server.Services;

// 실행 파일 무결성 검사 (위변조 방지)
if (!IntegrityChecker.Verify())
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("[보안 경고] 실행 파일 무결성 검사 실패 - 파일이 변조되었을 수 있습니다!");
    Console.ResetColor();
    return;
}

var builder = WebApplication.CreateBuilder(args);

// 포트 설정
builder.WebHost.UseUrls("https://0.0.0.0:30100");

// Security Config
builder.Services.Configure<SecurityConfig>(
    builder.Configuration.GetSection("Security"));

// Services
builder.Services.AddSignalR();
builder.Services.AddSingleton<AgentTracker>();
builder.Services.AddSingleton<AlertService>();
builder.Services.AddSingleton<CommandQueue>();
builder.Services.AddSingleton<AuditLogService>();
builder.Services.AddHostedService<TimeoutChecker>();

// CORS (SignalR용)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// Middleware
app.UseCors();
app.UseMiddleware<ApiKeyMiddleware>();
app.UseStaticFiles();

// API Endpoints
app.MapAuthEndpoints();
app.MapHeartbeatEndpoints();
app.MapCommandEndpoints();

// 감사 로그 API
app.MapGet("/api/logs", (AuditLogService auditLog, int? count) =>
{
    return Results.Ok(auditLog.GetRecent(count ?? 100));
});

app.MapGet("/api/logs/{agentId}", (string agentId, AuditLogService auditLog, int? count) =>
{
    return Results.Ok(auditLog.GetRecent(count ?? 50, agentId));
});

// SignalR Hub
app.MapHub<MonitorHub>("/hubs/monitor");

// Default: serve dashboard
app.MapFallbackToFile("index.html");

app.Run();
