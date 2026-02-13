using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentTray
{
    public class StatusForm : Form
    {
        private readonly StatusPipeClient _pipeClient;
        private readonly Timer _refreshTimer;
        private readonly DashboardPanel _dashboard;
        private bool _useDwmRounding;
        private const int FallbackRadius = 6;

        public StatusForm(StatusPipeClient pipeClient, WorkerStatus initialStatus)
        {
            _pipeClient = pipeClient;

            Text = "WinMonitor Agent";
            Size = new Size(380, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            Theme.Apply(this);

            _dashboard = new DashboardPanel
            {
                Dock = DockStyle.Fill,
                Status = initialStatus
            };
            _dashboard.CloseClicked += (s2, e2) => Close();
            _dashboard.MinimizeClicked += (s2, e2) => WindowState = FormWindowState.Minimized;
            _dashboard.TitleBarDrag += OnTitleBarDrag;
            _dashboard.HeightChanged += OnDashboardHeightChanged;
            Controls.Add(_dashboard);

            RefreshData();

            _refreshTimer = new Timer { Interval = 3000 };
            _refreshTimer.Tick += (s, e) => RefreshData();
            _refreshTimer.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Windows 11 DWM 둥근 모서리 시도
            try
            {
                int preference = DWMWCP_ROUNDSMALL;
                int hr = DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
                _useDwmRounding = (hr == 0);
            }
            catch
            {
                _useDwmRounding = false;
            }

            // DashboardPanel에 DWM 사용 여부 전달
            _dashboard.UseDwmRounding = _useDwmRounding;

            // DWM 미지원 시 Region 폴백 (Windows Server, Windows 10 등)
            if (!_useDwmRounding)
            {
                ApplyRoundedRegion();
            }
        }

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUNDSMALL = 3;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        private void ApplyRoundedRegion()
        {
            var path = Theme.RoundPath(new RectangleF(0, 0, Width, Height), FallbackRadius);
            Region = new Region(path);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!_useDwmRounding)
                ApplyRoundedRegion();
        }

        private void OnTitleBarDrag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // WM_NCLBUTTONDOWN, HT_CAPTION
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)0x2, IntPtr.Zero);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        private void RefreshData()
        {
            var status = _pipeClient.GetStatus();
            if (status != null)
            {
                _dashboard.Status = status;
                _dashboard.Invalidate();
            }
        }

        private void OnDashboardHeightChanged(object sender, int neededHeight)
        {
            if (neededHeight > 0 && neededHeight != Height)
            {
                var maxH = Screen.FromControl(this).WorkingArea.Height - 40;
                Height = Math.Min(neededHeight, maxH);
                if (!_useDwmRounding)
                    ApplyRoundedRegion();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _refreshTimer?.Stop();
            _refreshTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
