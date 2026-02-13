using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinMonitor.AgentTray
{
    public class LogViewerForm : Form
    {
        private readonly StatusPipeClient _pipeClient;
        private readonly RichTextBox _logBox;
        private readonly Timer _refreshTimer;

        public LogViewerForm(StatusPipeClient pipeClient)
        {
            _pipeClient = pipeClient;

            Text = "WinMonitor 로그 뷰어";
            Size = new Size(720, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Theme.Apply(this);
            DoubleBuffered = true;

            // Header
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Theme.BgCard
            };

            var lblTitle = new Label
            {
                Text = "로그 뷰어",
                Font = Theme.H2,
                ForeColor = Theme.Text,
                Location = new Point(16, 12),
                AutoSize = true
            };
            header.Controls.Add(lblTitle);

            var btnRefresh = new Button
            {
                Text = "새로고침",
                Size = new Size(72, 28),
                Location = new Point(622, 9),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.BgMain,
                ForeColor = Theme.Text,
                Font = Theme.Small,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnRefresh.FlatAppearance.BorderColor = Theme.Border;
            btnRefresh.Click += (s, e) => LoadLogs();
            header.Controls.Add(btnRefresh);

            Controls.Add(header);

            // Log area
            _logBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Theme.BgCard,
                ForeColor = Theme.Text,
                Font = Theme.Mono,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                WordWrap = false
            };
            Controls.Add(_logBox);

            // Footer
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Theme.BgOverlay
            };

            var lblAuto = new Label
            {
                Text = "5초 자동 새로고침",
                Font = Theme.Tiny,
                ForeColor = Theme.TextMuted,
                Location = new Point(16, 6),
                AutoSize = true
            };
            footer.Controls.Add(lblAuto);
            Controls.Add(footer);

            _logBox.BringToFront();

            _refreshTimer = new Timer { Interval = 5000 };
            _refreshTimer.Tick += (s, e) => LoadLogs();
            _refreshTimer.Start();

            LoadLogs();
        }

        private void LoadLogs()
        {
            var lines = _pipeClient.GetLogs();

            _logBox.Clear();

            foreach (var line in lines)
            {
                Color color;

                if (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("CRITICAL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("실패", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    color = Theme.Danger;
                }
                else if (line.IndexOf("warn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         line.IndexOf("경고", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    color = Theme.Warning;
                }
                else if (line.IndexOf("완료", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         line.IndexOf("성공", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         line.IndexOf("시작", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    color = Theme.Success;
                }
                else
                {
                    color = Theme.TextDim;
                }

                AppendColoredLine(line, color);
            }

            if (lines.Length == 0)
            {
                AppendColoredLine("로그가 없습니다. 서비스가 실행 중인지 확인하세요.", Theme.TextMuted);
            }

            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        private void AppendColoredLine(string text, Color color)
        {
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.SelectionLength = 0;
            _logBox.SelectionColor = color;
            _logBox.AppendText(text + Environment.NewLine);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _refreshTimer?.Stop();
            _refreshTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
