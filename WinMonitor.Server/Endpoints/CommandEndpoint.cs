using Microsoft.AspNetCore.Mvc;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;
using WinMonitor.Server.Services;

namespace WinMonitor.Server.Endpoints
{
    public static class CommandEndpoint
    {
        public static void MapCommandEndpoints(this WebApplication app)
        {
            // Agent가 대기 명령을 가져감
            app.MapGet("/api/commands/{agentId}", (string agentId, CommandQueue queue) =>
            {
                var commands = queue.Dequeue(agentId);
                return Results.Ok(commands);
            });

            // 대시보드에서 명령 전송
            app.MapPost("/api/commands", (
                [FromBody] AgentCommand command,
                CommandQueue queue,
                AuditLogService auditLog,
                HttpContext httpContext) =>
            {
                command.CommandId = Guid.NewGuid().ToString("N");
                command.CreatedAt = DateTime.Now;
                command.Status = CommandStatus.Pending;

                queue.Enqueue(command.AgentId, command);

                var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "";
                var user = httpContext.User?.Identity?.Name ?? "anonymous";
                auditLog.Log("명령전송", command.AgentId,
                    $"명령: {command.Type}, 대상: {command.Target}", ip, user);

                return Results.Ok(new { commandId = command.CommandId, status = "queued" });
            });
        }
    }
}
