using System;
using System.IO;
using Newtonsoft.Json;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService
{
    public static class ConfigHelper
    {
        public static AgentConfig LoadConfig()
        {
            try
            {
                var path = GetConfigPath();
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                var root = JsonConvert.DeserializeObject<AgentConfigRoot>(json);
                return root?.AgentConfig;
            }
            catch
            {
                return null;
            }
        }

        public static void SaveConfig(AgentConfig config)
        {
            var root = new AgentConfigRoot { AgentConfig = config };
            var json = JsonConvert.SerializeObject(root, Formatting.Indented);
            File.WriteAllText(GetConfigPath(), json);
        }

        public static string GetConfigPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
        }
    }
}
