using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinMonitor.AgentTray
{
    public static class Theme
    {
        // 배경 (클린 라이트)
        public static readonly Color BgMain = Color.FromArgb(246, 248, 250);
        public static readonly Color BgCard = Color.White;
        public static readonly Color BgCardHover = Color.FromArgb(243, 244, 246);
        public static readonly Color BgInput = Color.White;
        public static readonly Color BgTitleBar = Color.White;
        public static readonly Color BgOverlay = Color.FromArgb(249, 250, 251);

        // 보더
        public static readonly Color Border = Color.FromArgb(229, 231, 235);
        public static readonly Color BorderLight = Color.FromArgb(243, 244, 246);
        public static readonly Color BorderDark = Color.FromArgb(209, 213, 219);

        // 강조
        public static readonly Color Accent = Color.FromArgb(59, 130, 246);
        public static readonly Color AccentLight = Color.FromArgb(219, 234, 254);
        public static readonly Color AccentDark = Color.FromArgb(37, 99, 235);

        // 상태
        public static readonly Color Success = Color.FromArgb(16, 185, 129);
        public static readonly Color SuccessLight = Color.FromArgb(209, 250, 229);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);
        public static readonly Color WarningLight = Color.FromArgb(254, 243, 199);
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);
        public static readonly Color DangerLight = Color.FromArgb(254, 226, 226);
        public static readonly Color Offline = Color.FromArgb(156, 163, 175);

        // 텍스트
        public static readonly Color Text = Color.FromArgb(17, 24, 39);
        public static readonly Color TextDim = Color.FromArgb(107, 114, 128);
        public static readonly Color TextMuted = Color.FromArgb(156, 163, 175);

        // 폰트
        public static readonly Font H1 = new Font("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font H2 = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold);
        public static readonly Font H3 = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        public static readonly Font Body = new Font("Segoe UI", 9f);
        public static readonly Font Small = new Font("Segoe UI", 8.25f);
        public static readonly Font Tiny = new Font("Segoe UI", 7.5f);
        public static readonly Font Value = new Font("Segoe UI", 22f, FontStyle.Bold);
        public static readonly Font ValueMed = new Font("Segoe UI Semibold", 15f, FontStyle.Bold);
        public static readonly Font ValueSmall = new Font("Segoe UI Semibold", 13f, FontStyle.Bold);
        public static readonly Font Mono = new Font("Cascadia Code", 8.5f, FontStyle.Regular);

        public static void Apply(Form form)
        {
            form.BackColor = BgMain;
            form.ForeColor = Text;
            form.Font = Body;
        }

        public static Color StatusColor(string status)
        {
            switch (status)
            {
                case "Running": return Success;
                case "Stopped": return Danger;
                case "NotResponding": return Warning;
                case "NotFound": return Danger;
                default: return Offline;
            }
        }

        public static Color StatusBgColor(string status)
        {
            switch (status)
            {
                case "Running": return SuccessLight;
                case "Stopped": return DangerLight;
                case "NotResponding": return WarningLight;
                case "NotFound": return DangerLight;
                default: return BorderLight;
            }
        }

        public static Color ResourceColor(double pct)
        {
            if (pct >= 90) return Danger;
            if (pct >= 75) return Warning;
            return Accent;
        }

        public static Color ResourceBgColor(double pct)
        {
            if (pct >= 90) return DangerLight;
            if (pct >= 75) return WarningLight;
            return AccentLight;
        }

        public static void DrawRoundRect(Graphics g, Brush brush, RectangleF r, int radius)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var path = RoundPath(r, radius))
                g.FillPath(brush, path);
        }

        public static void DrawRoundRect(Graphics g, Pen pen, RectangleF r, int radius)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var path = RoundPath(r, radius))
                g.DrawPath(pen, path);
        }

        public static GraphicsPath RoundPath(RectangleF r, int radius)
        {
            var d = radius * 2f;
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 카드 주변에 미세한 그림자 효과 (2단계 반투명 사각형)
        /// </summary>
        public static void DrawCardShadow(Graphics g, RectangleF r, int radius)
        {
            using (var brush = new SolidBrush(Color.FromArgb(8, 0, 0, 0)))
                DrawRoundRect(g, brush, new RectangleF(r.X + 1, r.Y + 2, r.Width, r.Height), radius);
            using (var brush = new SolidBrush(Color.FromArgb(4, 0, 0, 0)))
                DrawRoundRect(g, brush, new RectangleF(r.X + 2, r.Y + 4, r.Width, r.Height), radius);
        }
    }

    /// <summary>
    /// 모던 라이트 테마 대시보드 패널 (owner-draw)
    /// </summary>
    public class DashboardPanel : Panel
    {
        public WinMonitor.Common.Models.WorkerStatus Status { get; set; }

        public event EventHandler CloseClicked;
        public event EventHandler MinimizeClicked;
        public event MouseEventHandler TitleBarDrag;
        public event EventHandler<int> HeightChanged;
        public bool UseDwmRounding { get; set; }

        private const int TitleBarH = 40;
        private const int Gap = 10;
        private const int Radius = 10;
        private int _lastCalcHeight;
        private RectangleF _closeBtn;
        private RectangleF _minBtn;
        private int _hoverBtn;

        public DashboardPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.DoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgMain;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int prev = _hoverBtn;
            if (_closeBtn.Contains(e.Location)) _hoverBtn = 2;
            else if (_minBtn.Contains(e.Location)) _hoverBtn = 1;
            else _hoverBtn = 0;
            if (prev != _hoverBtn) Invalidate(new Rectangle(0, 0, Width, TitleBarH));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverBtn != 0) { _hoverBtn = 0; Invalidate(new Rectangle(0, 0, Width, TitleBarH)); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_closeBtn.Contains(e.Location)) { CloseClicked?.Invoke(this, EventArgs.Empty); return; }
            if (_minBtn.Contains(e.Location)) { MinimizeClicked?.Invoke(this, EventArgs.Empty); return; }
            if (e.Y < TitleBarH) TitleBarDrag?.Invoke(this, e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 전체 배경
            g.Clear(Theme.BgMain);

            DrawTitleBar(g);

            int px = 14;
            int w = Width - px * 2;
            int y = TitleBarH + 12;

            y = DrawHeaderCard(g, px, y, w);
            y += Gap;

            // 시스템 자원 — 원형 게이지 카드
            using (var brush = new SolidBrush(Theme.TextMuted))
                g.DrawString("시스템 자원", Theme.Tiny, brush, px + 2, y);
            y += 16;

            // 게이지 항목 수집
            var gauges = new System.Collections.Generic.List<GaugeItem>();
            gauges.Add(new GaugeItem { Label = "CPU", Percent = Status != null ? Status.CpuPercent : 0 });

            var memSub = "";
            if (Status != null && Status.MemoryTotalGB > 0)
                memSub = string.Format("{0:F1}/{1:F1}", Status.MemoryUsedGB, Status.MemoryTotalGB);
            gauges.Add(new GaugeItem { Label = "MEM", Percent = Status != null ? Status.MemoryPercent : 0, Sub = memSub });

            if (Status != null && Status.Disks != null)
            {
                foreach (var disk in Status.Disks)
                {
                    gauges.Add(new GaugeItem
                    {
                        Label = "DISK(" + disk.DriveLetter + ")",
                        Percent = disk.Percent,
                        Sub = string.Format("{0:F0}/{1:F0}", disk.UsedGB, disk.TotalGB)
                    });
                }
            }

            int gaugeCardH = 110;
            var gaugeRect = new RectangleF(px, y, w, gaugeCardH);
            Theme.DrawCardShadow(g, gaugeRect, Radius);
            using (var brush = new SolidBrush(Theme.BgCard))
                Theme.DrawRoundRect(g, brush, gaugeRect, Radius);
            using (var pen = new Pen(Theme.Border))
                Theme.DrawRoundRect(g, pen, gaugeRect, Radius);

            int gc = gauges.Count;
            float cellW = w / (float)gc;
            for (int i = 0; i < gc; i++)
                DrawCircleGauge(g, px + i * cellW, y + 8, cellW, gaugeCardH - 16, gauges[i]);

            y += gaugeCardH + Gap;

            using (var brush = new SolidBrush(Theme.TextMuted))
                g.DrawString("모니터링 프로세스", Theme.Tiny, brush, px + 2, y);
            y += 16;
            y = DrawTargetList(g, px, y, w);

            y += 6;
            DrawFooter(g, px, y, w);

            // 필요 높이 계산 (footer + 여유)
            int neededH = y + 28;
            if (neededH != _lastCalcHeight)
            {
                _lastCalcHeight = neededH;
                BeginInvoke(new Action(() => HeightChanged?.Invoke(this, neededH)));
            }

            // 전체 테두리
            using (var pen = new Pen(Theme.Border))
            {
                if (UseDwmRounding)
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                else
                    Theme.DrawRoundRect(g, pen, new RectangleF(0, 0, Width - 1, Height - 1), 6);
            }
        }

        private void DrawTitleBar(Graphics g)
        {
            // 깔끔한 화이트 타이틀바
            using (var brush = new SolidBrush(Theme.BgTitleBar))
                g.FillRectangle(brush, 0, 0, Width, TitleBarH);

            // 하단 보더 라인
            using (var pen = new Pen(Theme.Border))
                g.DrawLine(pen, 0, TitleBarH - 1, Width, TitleBarH - 1);

            // 로고 점 (액센트 블루)
            using (var brush = new SolidBrush(Theme.Accent))
                g.FillEllipse(brush, 14, TitleBarH / 2 - 4, 8, 8);
            using (var brush = new SolidBrush(Theme.Text))
                g.DrawString("WinMonitor", Theme.Small, brush, 28, TitleBarH / 2 - 7);

            // 버튼
            float btnW = 40, btnH = TitleBarH;
            _closeBtn = new RectangleF(Width - btnW, 0, btnW, btnH);
            _minBtn = new RectangleF(Width - btnW * 2, 0, btnW, btnH);

            if (_hoverBtn == 2)
                using (var brush = new SolidBrush(Color.FromArgb(220, 239, 68, 68)))
                    g.FillRectangle(brush, _closeBtn);
            if (_hoverBtn == 1)
                using (var brush = new SolidBrush(Theme.BgCardHover))
                    g.FillRectangle(brush, _minBtn);

            using (var pen = new Pen(_hoverBtn == 2 ? Color.White : Theme.TextMuted, 1.4f))
            {
                float cx = _closeBtn.X + btnW / 2, cy = btnH / 2;
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
            }
            using (var pen = new Pen(_hoverBtn == 1 ? Theme.Text : Theme.TextMuted, 1.4f))
            {
                float cx = _minBtn.X + btnW / 2, cy = btnH / 2;
                g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
            }
        }

        private int DrawHeaderCard(Graphics g, int px, int y, int w)
        {
            int h = 60;
            var rect = new RectangleF(px, y, w, h);

            // 카드 그림자
            Theme.DrawCardShadow(g, rect, Radius);

            // 카드 배경
            using (var brush = new SolidBrush(Theme.BgCard))
                Theme.DrawRoundRect(g, brush, rect, Radius);
            using (var pen = new Pen(Theme.Border))
                Theme.DrawRoundRect(g, pen, rect, Radius);

            var agentName = Status != null && !string.IsNullOrEmpty(Status.AgentName)
                ? Status.AgentName : "WinMonitor Agent";
            var agentId = Status != null && !string.IsNullOrEmpty(Status.AgentId)
                ? Status.AgentId : "";

            using (var brush = new SolidBrush(Theme.Text))
                g.DrawString(agentName, Theme.H2, brush, px + 14, y + 10);
            using (var brush = new SolidBrush(Theme.TextDim))
                g.DrawString(agentId, Theme.Tiny, brush, px + 14, y + 36);

            // 연결 상태 배지
            bool connected = Status != null && Status.ServerConnected;
            var badgeColor = connected ? Theme.Success : Theme.Danger;
            var badgeBg = connected ? Theme.SuccessLight : Theme.DangerLight;
            var badgeText = connected ? "Connected" : "Offline";
            var badgeW = 90f;
            var badgeH = 26f;
            var badgeX = rect.Right - badgeW - 14;
            var badgeY = y + (h - badgeH) / 2;

            // 배지 배경 (라이트 컬러 칩)
            var badgeRect = new RectangleF(badgeX, badgeY, badgeW, badgeH);
            using (var brush = new SolidBrush(badgeBg))
                Theme.DrawRoundRect(g, brush, badgeRect, 13);

            // 상태 점 (수직 중앙)
            float dotSize = 7;
            using (var brush = new SolidBrush(badgeColor))
                g.FillEllipse(brush, badgeX + 10, badgeY + (badgeH - dotSize) / 2, dotSize, dotSize);

            // 배지 텍스트 (수직 중앙 정렬)
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
            using (var brush = new SolidBrush(badgeColor))
            {
                var textRect = new RectangleF(badgeX + 22, badgeY, badgeW - 24, badgeH);
                g.DrawString(badgeText, Theme.Tiny, brush, textRect, sf);
            }

            return y + h;
        }

        private int DrawTargetList(Graphics g, int px, int y, int w)
        {
            if (Status != null && Status.MonitorTargets != null && Status.MonitorTargets.Length > 0)
            {
                int rowH = 38;
                int listH = Status.MonitorTargets.Length * rowH + 10;
                var listRect = new RectangleF(px, y, w, listH);

                Theme.DrawCardShadow(g, listRect, Radius);
                using (var brush = new SolidBrush(Theme.BgCard))
                    Theme.DrawRoundRect(g, brush, listRect, Radius);
                using (var pen = new Pen(Theme.Border))
                    Theme.DrawRoundRect(g, pen, listRect, Radius);

                float iy = y + 5;
                for (int i = 0; i < Status.MonitorTargets.Length; i++)
                {
                    var t = Status.MonitorTargets[i];
                    var sColor = Theme.StatusColor(t.Status);
                    var sBgColor = Theme.StatusBgColor(t.Status);

                    // 구분선
                    if (i > 0)
                        using (var pen = new Pen(Theme.BorderLight))
                            g.DrawLine(pen, px + 14, iy, px + w - 14, iy);

                    // 상태 점
                    using (var brush = new SolidBrush(sColor))
                        g.FillEllipse(brush, px + 14, iy + rowH / 2 - 4, 8, 8);

                    // 이름 + 타입
                    var displayText = t.DisplayName ?? t.Name;
                    var typeText = t.Type == "Service" ? "Service" : "Process";
                    using (var brush = new SolidBrush(Theme.Text))
                        g.DrawString(displayText, Theme.Small, brush, px + 30, iy + 5);
                    using (var brush = new SolidBrush(Theme.TextMuted))
                        g.DrawString(typeText, Theme.Tiny, brush, px + 30, iy + 21);

                    // 상태 배지
                    string statusText;
                    switch (t.Status)
                    {
                        case "Running": statusText = "Running"; break;
                        case "Stopped": statusText = "Stopped"; break;
                        case "NotResponding": statusText = "No Response"; break;
                        case "NotFound": statusText = "Not Found"; break;
                        default: statusText = t.Status ?? "-"; break;
                    }

                    var stSize = g.MeasureString(statusText, Theme.Tiny);
                    float stX = px + w - stSize.Width - 22;
                    float stY = iy + (rowH - 20) / 2;

                    // 칩 배경
                    float chipH = 20;
                    var chipRect = new RectangleF(stX - 6, stY, stSize.Width + 12, chipH);
                    using (var brush = new SolidBrush(sBgColor))
                        Theme.DrawRoundRect(g, brush, chipRect, 10);
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (var brush = new SolidBrush(sColor))
                        g.DrawString(statusText, Theme.Tiny, brush, chipRect, sf);

                    iy += rowH;
                }
                return y + listH + Gap;
            }
            else
            {
                var emptyRect = new RectangleF(px, y, w, 40);
                Theme.DrawCardShadow(g, emptyRect, Radius);
                using (var brush = new SolidBrush(Theme.BgCard))
                    Theme.DrawRoundRect(g, brush, emptyRect, Radius);
                using (var pen = new Pen(Theme.Border))
                    Theme.DrawRoundRect(g, pen, emptyRect, Radius);
                using (var brush = new SolidBrush(Theme.TextMuted))
                    g.DrawString("No targets configured", Theme.Small, brush, px + 14, y + 12);
                return y + 40 + Gap;
            }
        }

        private void DrawFooter(Graphics g, int px, int y, int w)
        {
            using (var pen = new Pen(Theme.Border))
                g.DrawLine(pen, px, y, px + w, y);
            y += 8;

            var lastSent = Status != null && Status.LastSent != DateTime.MinValue
                ? Status.LastSent.ToString("yyyy-MM-dd HH:mm:ss")
                : "대기 중...";

            var labelText = "최근 상태 업데이트:";
            var labelSize = g.MeasureString(labelText, Theme.Tiny);
            using (var brush = new SolidBrush(Theme.TextMuted))
                g.DrawString(labelText, Theme.Tiny, brush, px + 2, y);
            using (var brush = new SolidBrush(Theme.TextDim))
                g.DrawString(lastSent, Theme.Tiny, brush, px + 2 + labelSize.Width, y);

            // 서버 URL 표시 제거
        }

        private struct GaugeItem
        {
            public string Label;
            public double Percent;
            public string Sub;
        }

        private void DrawCircleGauge(Graphics g, float x, float y, float w, float h, GaugeItem item)
        {
            float diam = Math.Min(w - 16, h - 30);
            if (diam < 20) diam = 20;
            float cx = x + w / 2;
            float cy = y + 4 + diam / 2;
            float arcX = cx - diam / 2;
            float arcY = cy - diam / 2;
            float thickness = 5f;

            var color = Theme.ResourceColor(item.Percent);
            var trackColor = Theme.ResourceBgColor(item.Percent);

            // 트랙 (배경 원)
            using (var pen = new Pen(trackColor, thickness))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, arcX, arcY, diam, diam, -90, 360);
            }

            // 값 아크
            float sweep = (float)(item.Percent / 100.0 * 360);
            if (sweep > 1)
            {
                using (var pen = new Pen(color, thickness))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, arcX, arcY, diam, diam, -90, sweep);
                }
            }

            // 중앙 퍼센트 텍스트
            var pctText = string.Format("{0:F0}%", item.Percent);
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                var centerRect = new RectangleF(arcX, arcY, diam, diam);
                using (var brush = new SolidBrush(Theme.Text))
                    g.DrawString(pctText, Theme.H3, brush, centerRect, sf);
            }

            // 라벨 (원 아래)
            float labelY = cy + diam / 2 + 4;
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            using (var brush = new SolidBrush(Theme.TextMuted))
                g.DrawString(item.Label, Theme.Tiny, brush, cx, labelY, sf);

            // 서브텍스트 (GB)
            if (!string.IsNullOrEmpty(item.Sub))
            {
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                using (var brush = new SolidBrush(Theme.TextDim))
                    g.DrawString(item.Sub, Theme.Tiny, brush, cx, labelY + 13, sf);
            }
        }
    }
}
