using System.Collections.Concurrent;
using WinMonitor.Common.Models;

namespace WinMonitor.Server.Services
{
    public class CommandQueue
    {
        private readonly ConcurrentDictionary<string, ConcurrentQueue<AgentCommand>> _queues = new();

        public void Enqueue(string agentId, AgentCommand command)
        {
            var queue = _queues.GetOrAdd(agentId, _ => new ConcurrentQueue<AgentCommand>());
            queue.Enqueue(command);
        }

        public AgentCommand[] Dequeue(string agentId)
        {
            if (!_queues.TryGetValue(agentId, out var queue))
                return Array.Empty<AgentCommand>();

            var commands = new List<AgentCommand>();
            while (queue.TryDequeue(out var cmd))
            {
                commands.Add(cmd);
            }
            return commands.ToArray();
        }
    }
}
