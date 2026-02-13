using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentTray
{
    public class TrayApp : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly StatusPipeClient _pipeClient;
        private readonly Timer _pollTimer;
        private WorkerStatus _lastStatus;

        private StatusForm _statusForm;
        private LogViewerForm _logForm;

        public TrayApp()
        {
            _pipeClient = new StatusPipeClient();

            // 컨텍스트 메뉴 (라이트 테마)
            _contextMenu = new ContextMenuStrip();
            _contextMenu.Renderer = new LightMenuRenderer();
            _contextMenu.BackColor = Theme.BgCard;
            _contextMenu.ForeColor = Theme.Text;

            _contextMenu.Opened += OnContextMenuOpened;
            _contextMenu.Items.Add("상태 보기", null, OnStatusClick);
            _contextMenu.Items.Add("로그 뷰어", null, OnLogClick);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add("설정", null, OnSettingsClick);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add("종료", null, OnExitClick);

            // 트레이 아이콘
            _trayIcon = new NotifyIcon
            {
                Icon = CreateStatusIcon(AgentStatus.Offline),
                Text = "WinMonitor Agent - 서비스 연결 중...",
                ContextMenuStrip = _contextMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += OnStatusClick;

            _pollTimer = new Timer { Interval = 5000 };
            _pollTimer.Tick += OnPollTick;
            _pollTimer.Start();

            OnPollTick(null, EventArgs.Empty);
        }

        private void OnContextMenuOpened(object sender, EventArgs e)
        {
            try
            {
                var strip = sender as ContextMenuStrip;
                if (strip != null)
                {
                    int preference = DWMWCP_ROUNDSMALL;
                    DwmSetWindowAttribute(strip.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
                }
            }
            catch { }
        }

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUNDSMALL = 3;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        private void OnPollTick(object sender, EventArgs e)
        {
            _lastStatus = _pipeClient.GetStatus();
            if (_lastStatus != null)
            {
                UpdateTrayIcon(_lastStatus.Status);
            }
            else
            {
                UpdateTrayIcon(AgentStatus.Offline);
                _trayIcon.Text = "WinMonitor Agent - 서비스 연결 안 됨";
            }
        }

        private void UpdateTrayIcon(AgentStatus status)
        {
            string tooltip;
            switch (status)
            {
                case AgentStatus.Normal:
                    tooltip = "WinMonitor Agent - 정상";
                    break;
                case AgentStatus.Warning:
                    tooltip = "WinMonitor Agent - 경고";
                    break;
                case AgentStatus.Danger:
                    tooltip = "WinMonitor Agent - 장애 감지";
                    break;
                default:
                    tooltip = "WinMonitor Agent - 서버 연결 끊김";
                    break;
            }

            if (_trayIcon.Icon != null) _trayIcon.Icon.Dispose();
            _trayIcon.Icon = CreateStatusIcon(status);
            _trayIcon.Text = tooltip;
        }

        private Icon CreateStatusIcon(AgentStatus status)
        {
            const int S = 32; // 고해상도 아이콘
            const int R = 5;  // 모서리 곡률
            var bmp = new Bitmap(S, S);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Transparent);

                // 클리핑: 둥근 사각형 영역
                using (var clipPath = Theme.RoundPath(new RectangleF(0, 0, S, S), R))
                {
                    g.SetClip(clipPath);

                    // 서버 랙 본체
                    DrawServerRack32(g, S);

                    g.ResetClip();

                    // 상태별 오버레이
                    if (status == AgentStatus.Normal)
                    {
                        // 녹색 둥근 테두리
                        using (var pen = new Pen(Theme.Success, 2.5f))
                        using (var borderPath = Theme.RoundPath(new RectangleF(1, 1, S - 2, S - 2), R))
                            g.DrawPath(pen, borderPath);
                        // 우하단 녹색 상태 점 (강조)
                        using (var brush = new SolidBrush(Color.White))
                            g.FillEllipse(brush, 17, 17, 15, 15);
                        using (var brush = new SolidBrush(Theme.Success))
                            g.FillEllipse(brush, 19, 19, 11, 11);
                    }
                    else if (status == AgentStatus.Warning || status == AgentStatus.Danger)
                    {
                        var alertColor = status == AgentStatus.Danger ? Theme.Danger : Theme.Warning;
                        DrawAlertTriangle32(g, alertColor, S);
                    }
                    else
                    {
                        // 오프라인: 회색 둥근 테두리
                        using (var pen = new Pen(Color.FromArgb(140, 140, 150), 2f))
                        using (var borderPath = Theme.RoundPath(new RectangleF(1, 1, S - 2, S - 2), R))
                            g.DrawPath(pen, borderPath);
                    }
                }
            }
            var icon = Icon.FromHandle(bmp.GetHicon());
            return icon;
        }

        private void DrawServerRack32(Graphics g, int S)
        {
            var frameDark = Color.FromArgb(55, 60, 72);
            var bodyColor = Color.FromArgb(90, 95, 108);
            var bodyLight = Color.FromArgb(115, 120, 132);
            var bodyDark = Color.FromArgb(68, 72, 84);
            var dotColor = Color.FromArgb(72, 76, 88);

            // 배경 프레임
            using (var brush = new SolidBrush(frameDark))
                g.FillRectangle(brush, 0, 0, S, S);

            // 서버 유닛 3개 (각 8px 높이, 2px 간격)
            int[] unitY = { 2, 12, 22 };
            for (int i = 0; i < 3; i++)
            {
                int uy = unitY[i];
                // 유닛 본체
                using (var brush = new SolidBrush(bodyColor))
                    g.FillRectangle(brush, 3, uy, 26, 8);
                // 상단 하이라이트
                using (var pen = new Pen(bodyLight))
                    g.DrawLine(pen, 3, uy, 28, uy);
                // 하단 그림자
                using (var pen = new Pen(bodyDark))
                    g.DrawLine(pen, 3, uy + 7, 28, uy + 7);
                // 인디케이터 도트 3개
                using (var brush = new SolidBrush(dotColor))
                {
                    g.FillEllipse(brush, 6, uy + 2, 4, 4);
                    g.FillEllipse(brush, 12, uy + 2, 4, 4);
                    g.FillEllipse(brush, 18, uy + 2, 4, 4);
                }
            }
        }

        private void DrawAlertTriangle32(Graphics g, Color color, int S)
        {
            // 삼각형 (우하단)
            var pts = new PointF[]
            {
                new PointF(22f, 13f),  // 꼭짓점
                new PointF(13f, 30f),  // 좌하
                new PointF(31f, 30f)   // 우하
            };
            // 흰 배경 (가독성 확보)
            using (var pen = new Pen(Color.White, 3.5f))
                g.DrawPolygon(pen, pts);
            // 삼각형 본체
            using (var brush = new SolidBrush(color))
                g.FillPolygon(brush, pts);
            // ! 기호
            using (var brush = new SolidBrush(Color.White))
            {
                g.FillRectangle(brush, 21, 19, 2.5f, 6f);
                g.FillRectangle(brush, 21, 26f, 2.5f, 2.5f);
            }
        }

        private void OnStatusClick(object sender, EventArgs e)
        {
            if (_statusForm != null && !_statusForm.IsDisposed)
            {
                _statusForm.Activate();
                return;
            }

            _statusForm = new StatusForm(_pipeClient, _lastStatus);
            _statusForm.FormClosed += (s2, e2) => _statusForm = null;
            _statusForm.Show();
        }

        private void OnLogClick(object sender, EventArgs e)
        {
            if (_logForm != null && !_logForm.IsDisposed)
            {
                _logForm.Activate();
                return;
            }

            _logForm = new LogViewerForm(_pipeClient);
            _logForm.FormClosed += (s2, e2) => _logForm = null;
            _logForm.Show();
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            using (var pwd = new PasswordDialog())
            {
                if (pwd.ShowDialog() != DialogResult.OK || !pwd.Authenticated)
                    return;
            }

            var config = Program.LoadConfig();
            using (var setupForm = new SetupForm(config))
            {
                if (setupForm.ShowDialog() == DialogResult.OK)
                {
                    Program.SaveConfig(setupForm.Config);

                    var reloaded = _pipeClient.SendConfigReload();
                    if (reloaded)
                    {
                        MessageBox.Show("설정이 저장되고 서비스에 적용되었습니다.",
                            "WinMonitor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("설정이 저장되었습니다.\n서비스가 실행 중이지 않아 즉시 적용되지 않았습니다.\n서비스 시작 시 자동 적용됩니다.",
                            "WinMonitor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            _pollTimer.Stop();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pollTimer?.Stop();
                _pollTimer?.Dispose();
                _statusForm?.Close();
                _logForm?.Close();
                _trayIcon?.Dispose();
                _contextMenu?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 라이트 테마 컨텍스트 메뉴 렌더러
    /// </summary>
    internal class LightMenuRenderer : ToolStripProfessionalRenderer
    {
        public LightMenuRenderer() : base(new LightMenuColors()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var rect = new Rectangle(Point.Empty, e.Item.Size);
            using (var pen = new Pen(Theme.Border))
                e.Graphics.DrawLine(pen, 30, rect.Height / 2, rect.Width - 4, rect.Height / 2);
        }
    }

    internal class LightMenuColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Theme.BgCardHover; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color ToolStripDropDownBackground { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgCard; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }
}
