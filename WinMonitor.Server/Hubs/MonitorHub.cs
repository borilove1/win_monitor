using Microsoft.AspNetCore.SignalR;

namespace WinMonitor.Server.Hubs
{
    public class MonitorHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await base.OnDisconnectedAsync(exception);
        }
    }
}
