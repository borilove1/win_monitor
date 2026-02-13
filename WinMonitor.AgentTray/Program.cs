using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Newtonsoft.Json;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentTray
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // --setup 모드: 설정 GUI 표시 후 종료
            if (args.Any(a => a == "--setup"))
            {
                var config = LoadConfig();
                using (var setupForm = new SetupForm(config))
                {
                    if (setupForm.ShowDialog() == DialogResult.OK)
                    {
                        SaveConfig(setupForm.Config);
                        MessageBox.Show(
                            "설정이 저장되었습니다.\nWinMonitor Agent 서비스를 시작하세요.\n\n" +
                            "명령: net start WinMonitorAgent",
                            "WinMonitor 설정 완료",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                return;
            }

            // 일반 모드: 트레이 앱 (서비스 상태 표시)
            Application.Run(new TrayApp());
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
            // 트레이 앱은 서비스와 같은 폴더에 배포되어 appsettings.json을 공유
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
        }
    }
}
