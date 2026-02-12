using Microsoft.AspNetCore.Mvc;
using WinMonitor.Common.Models;
using WinMonitor.Server.Services;

namespace WinMonitor.Server.Endpoints
{
    public static class HeartbeatEndpoint
    {
        public static void MapHeartbeatEndpoints(this WebApplication app)
        {
            app.MapPost("/api/heartbeat", async (
                [FromBody] HeartbeatData heartbeat,
                AgentTracker tracker,
                AlertService alertService,
                AuditLogService auditLog,
                HttpContext httpContext) =>
            {
                var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "";
                await tracker.UpdateAgent(heartbeat);
                alertService.ProcessHeartbeat(heartbeat);

                if (heartbeat.Status == WinMonitor.Common.Enums.AgentStatus.Danger)
                {
                    auditLog.Log("장애감지", heartbeat.AgentId,
                        $"에이전트 장애 감지 - {heartbeat.AgentName}", ip);
                }

                return Results.Ok(new { status = "ok" });
            });

            app.MapGet("/api/agents", (AgentTracker tracker) =>
            {
                return Results.Ok(tracker.GetAllAgents());
            });

            app.MapGet("/api/agents/{agentId}", (string agentId, AgentTracker tracker) =>
            {
                var agent = tracker.GetAgent(agentId);
                if (agent == null) return Results.NotFound();
                return Results.Ok(agent);
            });
        }
    }
}
