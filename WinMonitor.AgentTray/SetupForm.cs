using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WinMonitor.Common.Models;
using WinMonitor.Common.Enums;
using System.Collections.Generic;

namespace WinMonitor.AgentTray
{
    public class SetupForm : Form
    {
        public AgentConfig Config { get; private set; }

        private ComboBox cbBranch;
        private TextBox txtSubstationId, txtSubstationName;
        private TextBox txtAgentId, txtAgentName;
        private TextBox txtServerUrl, txtApiKey, txtCertThumbprint;
        private NumericUpDown nudHeartbeat;
        private DataGridView dgvTargets;
        private NumericUpDown nudCpuWarn, nudMemWarn, nudDiskWarn;
        private CheckBox chkAllowReboot;
        private CheckBox chkRecoveryEnabled;
        private DataGridView dgvRecoverySteps;
        private NumericUpDown nudMaxRetry;
        private ComboBox cbFailurePolicy;

        public SetupForm(AgentConfig existingConfig)
        {
            Config = existingConfig ?? new AgentConfig
            {
                HeartbeatIntervalSeconds = 30,
                MonitorTargets = new MonitorTarget[0],
                ResourceMonitoring = new ResourceMonitoringConfig(),
                AllowedCommands = new AllowedCommandsConfig
                {
                    AllowedServices = new string[0],
                    AllowedBatPaths = new string[0]
                },
                RecoveryChain = new RecoveryChainConfig
                {
                    Steps = new RecoveryStep[0],
                    MaxRetryPerStep = 2,
                    OnAllFailed = "StopAndAlert"
                }
            };
            InitializeComponents();
            LoadConfigToForm();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int p = 3; DwmSetWindowAttribute(Handle, 33, ref p, sizeof(int)); } catch { }
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        private void InitializeComponents()
        {
            Text = "WinMonitor Agent 설정";
            Size = new Size(600, 720);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Theme.BgMain;
            Font = Theme.Body;

            int cw = 536;

            var tc = new TabControl
            {
                Dock = DockStyle.Fill, Font = Theme.Body,
                Padding = new Point(12, 6),
                DrawMode = TabDrawMode.OwnerDrawFixed,
                SizeMode = TabSizeMode.Fixed,
                ItemSize = new Size(160, 34)
            };
            tc.DrawItem += OnDrawTabItem;

            // ── Tab 1: 기본 정보 ──
            var tab1 = new TabPage("기본 정보") { BackColor = Theme.BgMain };
            var p1 = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.BgMain };
            int y = 12;

            // 에이전트 식별 카드
            var agentCard = CreateCard(p1, "에이전트 식별", 16, y, cw, 300);
            int fy = 40;
            agentCard.Controls.Add(new Label { Text = "소속 지사", Left = 14, Top = fy, AutoSize = true, Font = Theme.Tiny, ForeColor = Theme.TextDim });
            fy += 16;
            cbBranch = new ComboBox
            {
                Left = 14, Top = fy, Width = cw - 28,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body, BackColor = Color.White, FlatStyle = FlatStyle.Flat
            };
            cbBranch.Items.AddRange(new object[] { "직할", "제1전력지사", "제2전력지사", "제3전력지사", "제4전력지사", "제5전력지사" });
            agentCard.Controls.Add(cbBranch);
            fy += 32;

            txtSubstationId = CreateInput("예: SS-AA-01");
            fy = AddField(agentCard, "변전소 ID", txtSubstationId, fy, cw);
            txtSubstationName = CreateInput("예: AA변전소");
            fy = AddField(agentCard, "변전소 이름", txtSubstationName, fy, cw);
            txtAgentId = CreateInput("예: HQ-D-AA-SCADA-01");
            fy = AddField(agentCard, "에이전트 ID", txtAgentId, fy, cw);
            txtAgentName = CreateInput("예: SCADA 서버");
            AddField(agentCard, "에이전트 이름", txtAgentName, fy, cw);

            y += 300 + 10;

            // 서버 연결 카드
            var serverCard = CreateCard(p1, "서버 연결", 16, y, cw, 250);
            fy = 40;
            txtServerUrl = CreateInput("https://192.168.1.100:30100");
            fy = AddField(serverCard, "서버 URL", txtServerUrl, fy, cw);
            txtApiKey = CreateInput("");
            fy = AddField(serverCard, "API Key", txtApiKey, fy, cw);
            txtCertThumbprint = CreateInput("(선택) 서버 인증서 Thumbprint");
            fy = AddField(serverCard, "인증서 지문", txtCertThumbprint, fy, cw);

            serverCard.Controls.Add(new Label { Text = "Heartbeat 간격", Left = 14, Top = fy, AutoSize = true, Font = Theme.Tiny, ForeColor = Theme.TextDim });
            fy += 16;
            nudHeartbeat = new NumericUpDown
            {
                Left = 14, Top = fy, Width = 100,
                Minimum = 5, Maximum = 300, Value = 30,
                Font = Theme.Body, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };
            serverCard.Controls.Add(nudHeartbeat);
            serverCard.Controls.Add(new Label { Text = "초", Left = 120, Top = fy + 2, AutoSize = true, Font = Theme.Body, ForeColor = Theme.TextDim });

            tab1.Controls.Add(p1);
            tc.TabPages.Add(tab1);

            // ── Tab 2: 감시 대상 ──
            var tab2 = new TabPage("감시 대상") { BackColor = Theme.BgMain };
            var p2 = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.BgMain };
            y = 12;

            var targetCard = CreateCard(p2, "감시 대상 목록", 16, y, cw, 340);
            dgvTargets = CreateDataGridView(14, 40, cw - 28, 285);
            dgvTargets.Columns.Add(new DataGridViewComboBoxColumn { Name = "Type", HeaderText = "유형", Width = 90, Items = { "Service", "Process" } });
            dgvTargets.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "이름 (서비스/프로세스)", Width = 180 });
            dgvTargets.Columns.Add(new DataGridViewTextBoxColumn { Name = "DisplayName", HeaderText = "표시 이름", Width = 130 });
            dgvTargets.Columns.Add(new DataGridViewTextBoxColumn { Name = "RecoveryBatPath", HeaderText = "복구 BAT 경로", Width = 220 });
            targetCard.Controls.Add(dgvTargets);

            y += 340 + 10;

            var resCard = CreateCard(p2, "자원 경고 임계값", 16, y, cw, 165);
            int rcW = (cw - 28 - 16) / 3;
            nudCpuWarn = AddResourceMiniCard(resCard, "CPU", 14, 42, rcW, 72, 90);
            nudMemWarn = AddResourceMiniCard(resCard, "메모리", 14 + rcW + 8, 42, rcW, 72, 85);
            nudDiskWarn = AddResourceMiniCard(resCard, "디스크", 14 + (rcW + 8) * 2, 42, rcW, 72, 90);

            chkAllowReboot = new CheckBox
            {
                Text = "원격 재부팅 허용", Left = 14, Top = 124,
                AutoSize = true, Font = Theme.Small, ForeColor = Theme.TextDim, FlatStyle = FlatStyle.Flat
            };
            resCard.Controls.Add(chkAllowReboot);

            tab2.Controls.Add(p2);
            tc.TabPages.Add(tab2);

            // ── Tab 3: 자동 복구 ──
            var tab3 = new TabPage("자동 복구") { BackColor = Theme.BgMain };
            var p3 = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.BgMain };
            y = 12;

            var recCard = CreateCard(p3, null, 16, y, cw, 350);
            chkRecoveryEnabled = new CheckBox
            {
                Text = "단계적 자동 복구 활성화", Left = 14, Top = 12,
                AutoSize = true, Font = Theme.H3, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat
            };
            recCard.Controls.Add(chkRecoveryEnabled);
            recCard.Controls.Add(new Label
            {
                Text = "복구 단계 (Order 순서로 실행)", Left = 14, Top = 38,
                AutoSize = true, Font = Theme.Tiny, ForeColor = Theme.TextMuted
            });

            dgvRecoverySteps = CreateDataGridView(14, 58, cw - 28, 278);
            dgvRecoverySteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Order", HeaderText = "순서", Width = 50 });
            dgvRecoverySteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Target", HeaderText = "대상", Width = 140 });
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn { Name = "Type", HeaderText = "유형", Width = 80, Items = { "Service", "Process" } });
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn { Name = "Action", HeaderText = "복구 액션", Width = 120, Items = { "RestartService", "KillAndRestart", "RunBat" } });
            dgvRecoverySteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "BatPath", HeaderText = "BAT 경로", Width = 180 });
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn { Name = "HealthCheckType", HeaderText = "헬스체크", Width = 120, Items = { "TcpPort", "HttpGet", "ProcessResponding", "(없음)" } });
            dgvRecoverySteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "HealthCheckValue", HeaderText = "포트/URL/타임아웃", Width = 150 });
            recCard.Controls.Add(dgvRecoverySteps);

            y += 350 + 10;

            var setCard = CreateCard(p3, "복구 설정", 16, y, cw, 105);
            int halfW = (cw - 28 - 8) / 2;

            var retryBox = CreateInnerCard(setCard, 14, 42, halfW, 50);
            retryBox.Controls.Add(new Label { Text = "단계별 최대 재시도", Left = 10, Top = 4, AutoSize = true, Font = Theme.Tiny, ForeColor = Theme.TextDim });
            nudMaxRetry = new NumericUpDown
            {
                Left = 10, Top = 24, Width = halfW - 20,
                Minimum = 0, Maximum = 10, Value = 2,
                Font = Theme.Body, BackColor = Theme.BgOverlay, BorderStyle = BorderStyle.FixedSingle
            };
            retryBox.Controls.Add(nudMaxRetry);

            var policyBox = CreateInnerCard(setCard, 14 + halfW + 8, 42, halfW, 50);
            policyBox.Controls.Add(new Label { Text = "전체 실패 시", Left = 10, Top = 4, AutoSize = true, Font = Theme.Tiny, ForeColor = Theme.TextDim });
            cbFailurePolicy = new ComboBox
            {
                Left = 10, Top = 22, Width = halfW - 20,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body, BackColor = Theme.BgOverlay, FlatStyle = FlatStyle.Flat
            };
            cbFailurePolicy.Items.AddRange(new object[] { "StopAndAlert", "ForceReboot", "ContinueNext" });
            cbFailurePolicy.SelectedIndex = 0;
            policyBox.Controls.Add(cbFailurePolicy);

            tab3.Controls.Add(p3);
            tc.TabPages.Add(tab3);

            // ── Footer ──
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Theme.BgOverlay };
            footer.Paint += (s, pe) =>
            {
                using (var pen = new Pen(Theme.Border))
                    pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            var btnSave = new Button
            {
                Text = "저장", Size = new Size(80, 32),
                Location = new Point(ClientSize.Width - 186, 10),
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Accent,
                ForeColor = Color.White, Font = Theme.H3, Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            var btnCancel = new Button
            {
                Text = "취소", Size = new Size(80, 32),
                Location = new Point(ClientSize.Width - 96, 10),
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                FlatStyle = FlatStyle.Flat, BackColor = Color.White,
                ForeColor = Theme.TextDim, Font = Theme.Body, Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = Theme.Border;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            footer.Controls.Add(btnSave);
            footer.Controls.Add(btnCancel);

            Controls.Add(tc);
            Controls.Add(footer);
        }

        // ── UI Helpers ──

        private Panel CreateCard(Panel parent, string title, int x, int y, int w, int h)
        {
            var card = new RoundPanel(10) { Left = x, Top = y, Width = w, Height = h, BackColor = Theme.BgCard };
            card.BorderColor = Theme.Border;

            if (title != null)
            {
                card.Controls.Add(new Label
                {
                    Text = title, Left = 14, Top = 12, AutoSize = true,
                    Font = Theme.H3, ForeColor = Theme.Text
                });
            }

            parent.Controls.Add(card);
            return card;
        }

        private Panel CreateInnerCard(Panel parent, int x, int y, int w, int h)
        {
            var card = new RoundPanel(8) { Left = x, Top = y, Width = w, Height = h, BackColor = Theme.BgOverlay };
            card.BorderColor = Theme.BorderLight;
            parent.Controls.Add(card);
            return card;
        }

        private int AddField(Panel card, string label, Control input, int y, int cw)
        {
            card.Controls.Add(new Label
            {
                Text = label, Left = 14, Top = y, AutoSize = true,
                Font = Theme.Tiny, ForeColor = Theme.TextDim
            });
            y += 16;
            input.Left = 14;
            input.Top = y;
            input.Width = cw - 28;
            card.Controls.Add(input);
            return y + 30;
        }

        private TextBox CreateInput(string placeholder)
        {
            var tb = new TextBox
            {
                Font = Theme.Body, BackColor = Color.White,
                ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle
            };
            if (!string.IsNullOrEmpty(placeholder))
            {
                tb.Tag = placeholder;
                tb.ForeColor = Color.Gray;
                tb.Text = placeholder;
                tb.GotFocus += (s, e) =>
                {
                    if (tb.ForeColor == Color.Gray) { tb.Text = ""; tb.ForeColor = Theme.Text; }
                };
                tb.LostFocus += (s, e) =>
                {
                    if (string.IsNullOrEmpty(tb.Text)) { tb.ForeColor = Color.Gray; tb.Text = placeholder; }
                };
            }
            return tb;
        }

        private NumericUpDown AddResourceMiniCard(Panel parent, string label,
            int x, int y, int w, int h, int defaultVal)
        {
            var card = new RoundPanel(8) { Left = x, Top = y, Width = w, Height = h, BackColor = Theme.BgOverlay };
            card.BorderColor = Theme.BorderLight;

            card.Controls.Add(new Label
            {
                Text = label, Left = 10, Top = 8, AutoSize = true,
                Font = Theme.Small, ForeColor = Theme.TextDim
            });

            var nud = new NumericUpDown
            {
                Left = 10, Top = 32, Width = w - 40,
                Minimum = 50, Maximum = 100, Value = defaultVal,
                Font = Theme.Body, BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = HorizontalAlignment.Center
            };
            card.Controls.Add(nud);
            card.Controls.Add(new Label
            {
                Text = "%", Left = w - 26, Top = 35, AutoSize = true,
                Font = Theme.Small, ForeColor = Theme.TextMuted
            });

            parent.Controls.Add(card);
            return nud;
        }

        private DataGridView CreateDataGridView(int x, int y, int w, int h)
        {
            var dgv = new DataGridView
            {
                Left = x, Top = y, Width = w, Height = h,
                AllowUserToAddRows = true, AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ScrollBars = ScrollBars.Both,
                BackgroundColor = Color.White, GridColor = Theme.BorderLight,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = Theme.Body, RowTemplate = { Height = 28 }
            };
            dgv.DefaultCellStyle.BackColor = Color.White;
            dgv.DefaultCellStyle.ForeColor = Theme.Text;
            dgv.DefaultCellStyle.SelectionBackColor = Theme.AccentLight;
            dgv.DefaultCellStyle.SelectionForeColor = Theme.Text;
            dgv.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Theme.BgOverlay;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextDim;
            dgv.ColumnHeadersDefaultCellStyle.Font = Theme.Small;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(4);
            dgv.ColumnHeadersHeight = 32;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 252, 253);
            return dgv;
        }

        // ── Tab Drawing ──

        private void OnDrawTabItem(object sender, DrawItemEventArgs e)
        {
            var tc = sender as TabControl;
            var tab = tc.TabPages[e.Index];
            bool sel = (tc.SelectedIndex == e.Index);
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var brush = new SolidBrush(sel ? Color.White : Theme.BgMain))
                e.Graphics.FillRectangle(brush, e.Bounds);

            if (sel)
                using (var pen = new Pen(Theme.Accent, 2.5f))
                    e.Graphics.DrawLine(pen, e.Bounds.Left + 8, e.Bounds.Bottom - 1,
                        e.Bounds.Right - 8, e.Bounds.Bottom - 1);
            else
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1,
                        e.Bounds.Right, e.Bounds.Bottom - 1);

            using (var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            using (var brush = new SolidBrush(sel ? Theme.Accent : Theme.TextDim))
                e.Graphics.DrawString(tab.Text, sel ? Theme.H3 : Theme.Body, brush, e.Bounds, sf);
        }

        // ── Rounded Panel ──

        private class RoundPanel : Panel
        {
            private int _radius;
            public Color BorderColor { get; set; } = Color.Transparent;

            public RoundPanel(int radius)
            {
                _radius = radius;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                UpdateRegion();
            }

            private void UpdateRegion()
            {
                if (Width < 1 || Height < 1) return;
                var path = Theme.RoundPath(new RectangleF(0, 0, Width, Height), _radius);
                Region = new Region(path);
                path.Dispose();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (BorderColor != Color.Transparent)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var pen = new Pen(BorderColor))
                        Theme.DrawRoundRect(e.Graphics, pen,
                            new RectangleF(0, 0, Width - 1, Height - 1), _radius);
                }
            }
        }

        // ── Data Load / Save ──

        private void LoadConfigToForm()
        {
            if (Config == null) return;

            if (!string.IsNullOrEmpty(Config.BranchName))
                cbBranch.SelectedItem = Config.BranchName;
            SetTextOrKeepPlaceholder(txtSubstationId, Config.SubstationId);
            SetTextOrKeepPlaceholder(txtSubstationName, Config.SubstationName);
            SetTextOrKeepPlaceholder(txtAgentId, Config.AgentId);
            SetTextOrKeepPlaceholder(txtAgentName, Config.AgentName);
            SetTextOrKeepPlaceholder(txtServerUrl, Config.ServerUrl);
            SetTextOrKeepPlaceholder(txtApiKey, Config.ApiKey);
            SetTextOrKeepPlaceholder(txtCertThumbprint, Config.ServerCertThumbprint);
            nudHeartbeat.Value = Config.HeartbeatIntervalSeconds > 0 ? Config.HeartbeatIntervalSeconds : 30;

            if (Config.MonitorTargets != null)
                foreach (var t in Config.MonitorTargets)
                    dgvTargets.Rows.Add(t.Type.ToString(), t.Name, t.DisplayName, t.RecoveryBatPath);

            if (Config.ResourceMonitoring != null)
            {
                nudCpuWarn.Value = Config.ResourceMonitoring.CpuWarningPercent;
                nudMemWarn.Value = Config.ResourceMonitoring.MemoryWarningPercent;
                nudDiskWarn.Value = Config.ResourceMonitoring.DiskWarningPercent;
            }

            if (Config.AllowedCommands != null)
                chkAllowReboot.Checked = Config.AllowedCommands.AllowReboot;

            if (Config.RecoveryChain != null)
            {
                chkRecoveryEnabled.Checked = Config.RecoveryChain.Enabled;
                nudMaxRetry.Value = Config.RecoveryChain.MaxRetryPerStep;
                cbFailurePolicy.SelectedItem = Config.RecoveryChain.OnAllFailed ?? "StopAndAlert";

                if (Config.RecoveryChain.Steps != null)
                {
                    foreach (var step in Config.RecoveryChain.Steps)
                    {
                        var hcType = step.HealthCheck?.Type ?? "(없음)";
                        var hcValue = "";
                        if (step.HealthCheck != null)
                        {
                            if (hcType == "TcpPort") hcValue = step.HealthCheck.Port + "," + step.HealthCheck.TimeoutSeconds;
                            else if (hcType == "HttpGet") hcValue = step.HealthCheck.Url + "," + step.HealthCheck.TimeoutSeconds;
                            else hcValue = step.HealthCheck.TimeoutSeconds.ToString();
                        }
                        dgvRecoverySteps.Rows.Add(step.Order, step.Target, step.Type, step.Action, step.BatPath, hcType, hcValue);
                    }
                }
            }
        }

        private void SetTextOrKeepPlaceholder(TextBox tb, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                tb.Text = value;
                tb.ForeColor = Theme.Text;
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            CleanPlaceholder(txtSubstationId);
            CleanPlaceholder(txtSubstationName);
            CleanPlaceholder(txtAgentId);
            CleanPlaceholder(txtAgentName);
            CleanPlaceholder(txtServerUrl);
            CleanPlaceholder(txtApiKey);
            CleanPlaceholder(txtCertThumbprint);

            if (string.IsNullOrWhiteSpace(txtAgentId.Text))
            {
                MessageBox.Show("에이전트 ID를 입력해주세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtServerUrl.Text))
            {
                MessageBox.Show("서버 URL을 입력해주세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var branchMap = new Dictionary<string, string>
            {
                {"직할", "HQ-DIRECT"}, {"제1전력지사", "BRANCH-01"}, {"제2전력지사", "BRANCH-02"},
                {"제3전력지사", "BRANCH-03"}, {"제4전력지사", "BRANCH-04"}, {"제5전력지사", "BRANCH-05"}
            };

            Config.BranchName = cbBranch.SelectedItem?.ToString() ?? "";
            Config.BranchId = branchMap.ContainsKey(Config.BranchName) ? branchMap[Config.BranchName] : "";
            Config.SubstationId = txtSubstationId.Text.Trim();
            Config.SubstationName = txtSubstationName.Text.Trim();
            Config.AgentId = txtAgentId.Text.Trim();
            Config.AgentName = txtAgentName.Text.Trim();
            Config.ServerUrl = txtServerUrl.Text.Trim();
            Config.ApiKey = txtApiKey.Text.Trim();
            Config.ServerCertThumbprint = txtCertThumbprint.Text.Trim();
            Config.HeartbeatIntervalSeconds = (int)nudHeartbeat.Value;

            var targets = new List<MonitorTarget>();
            var allowedServices = new List<string>();
            var allowedBats = new List<string>();

            foreach (DataGridViewRow row in dgvTargets.Rows)
            {
                if (row.IsNewRow) continue;
                var typeName = row.Cells["Type"].Value?.ToString();
                var name = row.Cells["Name"].Value?.ToString();
                if (string.IsNullOrEmpty(name)) continue;

                MonitorTargetType type;
                Enum.TryParse(typeName, out type);

                var batPath = row.Cells["RecoveryBatPath"].Value?.ToString() ?? "";
                targets.Add(new MonitorTarget
                {
                    Type = type, Name = name,
                    DisplayName = row.Cells["DisplayName"].Value?.ToString() ?? name,
                    RecoveryBatPath = batPath
                });

                allowedServices.Add(name);
                if (!string.IsNullOrEmpty(batPath)) allowedBats.Add(batPath);
            }
            Config.MonitorTargets = targets.ToArray();

            Config.ResourceMonitoring = new ResourceMonitoringConfig
            {
                Enabled = true,
                CpuWarningPercent = (int)nudCpuWarn.Value,
                MemoryWarningPercent = (int)nudMemWarn.Value,
                DiskWarningPercent = (int)nudDiskWarn.Value
            };

            Config.AllowedCommands = new AllowedCommandsConfig
            {
                AllowReboot = chkAllowReboot.Checked,
                AllowedServices = allowedServices.ToArray(),
                AllowedBatPaths = allowedBats.ToArray()
            };

            var steps = new List<RecoveryStep>();
            foreach (DataGridViewRow row in dgvRecoverySteps.Rows)
            {
                if (row.IsNewRow) continue;
                int order;
                if (!int.TryParse(row.Cells["Order"].Value?.ToString(), out order)) continue;
                var target = row.Cells["Target"].Value?.ToString();
                if (string.IsNullOrEmpty(target)) continue;

                var step = new RecoveryStep
                {
                    Order = order, Target = target,
                    Type = row.Cells["Type"].Value?.ToString() ?? "Service",
                    Action = row.Cells["Action"].Value?.ToString() ?? "RestartService",
                    BatPath = row.Cells["BatPath"].Value?.ToString()
                };

                var hcType = row.Cells["HealthCheckType"].Value?.ToString();
                var hcValue = row.Cells["HealthCheckValue"].Value?.ToString() ?? "";
                if (!string.IsNullOrEmpty(hcType) && hcType != "(없음)")
                    step.HealthCheck = ParseHealthCheck(hcType, hcValue);

                steps.Add(step);
            }

            Config.RecoveryChain = new RecoveryChainConfig
            {
                Enabled = chkRecoveryEnabled.Checked,
                Steps = steps.ToArray(),
                MaxRetryPerStep = (int)nudMaxRetry.Value,
                OnAllFailed = cbFailurePolicy.SelectedItem?.ToString() ?? "StopAndAlert"
            };

            DialogResult = DialogResult.OK;
            Close();
        }

        private void CleanPlaceholder(TextBox tb)
        {
            if (tb.ForeColor == Color.Gray) tb.Text = "";
        }

        private HealthCheckConfig ParseHealthCheck(string type, string value)
        {
            var hc = new HealthCheckConfig { Type = type, TimeoutSeconds = 30 };
            var parts = value.Split(',');

            if (type == "TcpPort")
            {
                int port;
                if (parts.Length > 0 && int.TryParse(parts[0].Trim(), out port)) hc.Port = port;
                int timeout;
                if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out timeout)) hc.TimeoutSeconds = timeout;
            }
            else if (type == "HttpGet")
            {
                if (parts.Length > 0) hc.Url = parts[0].Trim();
                int timeout;
                if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out timeout)) hc.TimeoutSeconds = timeout;
            }
            else
            {
                int timeout;
                if (int.TryParse(value.Trim(), out timeout)) hc.TimeoutSeconds = timeout;
            }

            return hc;
        }
    }
}
