using System;
using System.Net;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService.Services
{
    public class HeartbeatSender
    {
        private AgentConfig _config;
        private HttpClient _client;

        public HeartbeatSender(AgentConfig config)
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
            // 인증서 검증 (글로벌 설정)
            if (!string.IsNullOrEmpty(_config.ServerCertThumbprint))
            {
                ServicePointManager.ServerCertificateValidationCallback = (sender, cert, chain, errors) =>
                {
                    if (cert == null) return false;
                    var thumbprint = cert.GetCertHashString();
                    return string.Equals(thumbprint, _config.ServerCertThumbprint,
                        StringComparison.OrdinalIgnoreCase);
                };
            }
            else
            {
                ServicePointManager.ServerCertificateValidationCallback = (sender, cert, chain, errors) => true;
            }

            var handler = new HttpClientHandler();

            _client = new HttpClient(handler)
            {
                BaseAddress = new Uri(_config.ServerUrl),
                Timeout = TimeSpan.FromSeconds(10)
            };
            _client.DefaultRequestHeaders.Add("X-Api-Key", _config.ApiKey);
            _client.DefaultRequestHeaders.Add("X-Agent-Id", _config.AgentId);
        }

        public bool Send(HeartbeatData data)
        {
            try
            {
                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = _client.PostAsync("/api/heartbeat", content).Result;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Logger.Log("Heartbeat send failed: " + ex.Message);
                return false;
            }
        }
    }
}
