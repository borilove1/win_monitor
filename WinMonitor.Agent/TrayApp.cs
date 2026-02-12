using System;
using System.Drawing;
using System.Windows.Forms;
using WinMonitor.Agent.Forms;
using WinMonitor.Agent.Services;
using WinMonitor.Common.Enums;

namespace WinMonitor.Agent
{
    public class TrayApp : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly Worker _worker;
        private AgentConfig _config;

        public TrayApp(AgentConfig config)
        {
            _config = config;

            // 컨텍스트 메뉴
            _contextMenu = new ContextMenuStrip();
            _contextMenu.Items.Add("상태 보기", null, OnStatusClick);
            _contextMenu.Items.Add("설정", null, OnSettingsClick);
            _contextMenu.Items.Add("로그 열기", null, OnLogClick);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add("종료", null, OnExitClick);

            // 트레이 아이콘
            _trayIcon = new NotifyIcon
            {
                Icon = CreateStatusIcon(Color.FromArgb(46, 204, 113)), // 초록
                Text = "WinMonitor Agent - 시작 중...",
                ContextMenuStrip = _contextMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += OnStatusClick;

            // 워커 시작
            _worker = new Worker(_config);
            _worker.StatusChanged += OnWorkerStatusChanged;
            _worker.Start();

            UpdateTrayIcon(AgentStatus.Normal);
        }

        private void OnWorkerStatusChanged(object sender, AgentStatus status)
        {
            UpdateTrayIcon(status);
        }

        private void UpdateTrayIcon(AgentStatus status)
        {
            Color color;
            string tooltip;

            switch (status)
            {
                case AgentStatus.Normal:
                    color = Color.FromArgb(46, 204, 113);
                    tooltip = "WinMonitor Agent - 정상";
                    break;
                case AgentStatus.Warning:
                    color = Color.FromArgb(243, 156, 18);
                    tooltip = "WinMonitor Agent - 경고";
                    break;
                case AgentStatus.Danger:
                    color = Color.FromArgb(231, 76, 60);
                    tooltip = "WinMonitor Agent - 장애 감지";
                    break;
                default:
                    color = Color.FromArgb(127, 140, 141);
                    tooltip = "WinMonitor Agent - 서버 연결 끊김";
                    break;
            }

            if (_trayIcon.Icon != null) _trayIcon.Icon.Dispose();
            _trayIcon.Icon = CreateStatusIcon(color);
            _trayIcon.Text = tooltip;
        }

        private Icon CreateStatusIcon(Color color)
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var brush = new SolidBrush(color))
                {
                    g.FillEllipse(brush, 1, 1, 14, 14);
                }
                using (var pen = new Pen(Color.White, 1))
                {
                    g.DrawEllipse(pen, 1, 1, 14, 14);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        private void OnStatusClick(object sender, EventArgs e)
        {
            var status = _worker.GetCurrentStatus();
            MessageBox.Show(
                string.Format("에이전트: {0}\n상태: {1}\n마지막 전송: {2}\nCPU: {3:F1}%\n메모리: {4:F1}%",
                    _config.AgentName, status.Status, status.LastSent,
                    status.CpuPercent, status.MemoryPercent),
                "WinMonitor 상태", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            _worker.Stop();
            using (var setupForm = new SetupForm(_config))
            {
                if (setupForm.ShowDialog() == DialogResult.OK)
                {
                    _config = setupForm.Config;
                    Program.SaveConfig(_config);
                    _worker.UpdateConfig(_config);
                }
            }
            _worker.Start();
        }

        private void OnLogClick(object sender, EventArgs e)
        {
            var logPath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "logs");
            if (System.IO.Directory.Exists(logPath))
                System.Diagnostics.Process.Start("explorer.exe", logPath);
            else
                MessageBox.Show("로그 폴더가 아직 생성되지 않았습니다.", "WinMonitor");
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            _worker.Stop();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _worker?.Stop();
                _trayIcon?.Dispose();
                _contextMenu?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
