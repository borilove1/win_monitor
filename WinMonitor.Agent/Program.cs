using System;
using System.IO;
using System.Net;
using System.Windows.Forms;
using Newtonsoft.Json;
using WinMonitor.Agent.Forms;
using WinMonitor.Agent.Services;

namespace WinMonitor.Agent
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // TLS 1.2 활성화
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 실행 파일 무결성 검사 (위변조 방지)
            if (!IntegrityChecker.Verify())
            {
                MessageBox.Show(
                    "실행 파일 무결성 검사에 실패했습니다.\n파일이 변조되었을 수 있습니다.\n관리자에게 문의하세요.",
                    "WinMonitor - 보안 경고",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 설정 로드
            var config = LoadConfig();

            // 설정이 안 되어 있으면 SetupForm 표시
            if (config == null || !config.IsConfigured())
            {
                using (var setupForm = new SetupForm(config))
                {
                    if (setupForm.ShowDialog() != DialogResult.OK)
                    {
                        return; // 사용자가 취소하면 종료
                    }
                    config = setupForm.Config;
                    SaveConfig(config);
                }
            }

            // 트레이 앱 시작
            Application.Run(new TrayApp(config));
        }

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
