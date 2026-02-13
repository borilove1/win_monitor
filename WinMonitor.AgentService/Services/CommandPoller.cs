using System;
using System.Net.Http;
using Newtonsoft.Json;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService.Services
{
    public class CommandPoller
    {
        private AgentConfig _config;
        private HttpClient _client;

        public CommandPoller(AgentConfig config)
        {
            _config = config;
            CreateHttpClient();
        }

        public void UpdateConfig(AgentConfig config)
        {
            _config = config;
            CreateHttpClient();
        }

        private void CreateHttpClient()
        {
            var handler = new HttpClientHandler();

            _client = new HttpClient(handler)
            {
                BaseAddress = new Uri(_config.ServerUrl),
                Timeout = TimeSpan.FromSeconds(10)
            };
            _client.DefaultRequestHeaders.Add("X-Api-Key", _config.ApiKey);
            _client.DefaultRequestHeaders.Add("X-Agent-Id", _config.AgentId);
        }

        public AgentCommand[] Poll()
        {
            try
            {
                var response = _client.GetAsync("/api/commands/" + _config.AgentId).Result;
                if (!response.IsSuccessStatusCode) return null;

                var json = response.Content.ReadAsStringAsync().Result;
                return JsonConvert.DeserializeObject<AgentCommand[]>(json);
            }
            catch (Exception ex)
            {
                Logger.Log("Command poll failed: " + ex.Message);
                return null;
            }
        }
    }
}
