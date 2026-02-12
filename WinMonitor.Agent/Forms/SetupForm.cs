using System;
using System.Drawing;
using System.Windows.Forms;
using WinMonitor.Common.Models;
using WinMonitor.Common.Enums;
using System.Collections.Generic;

namespace WinMonitor.Agent.Forms
{
    public class SetupForm : Form
    {
        public AgentConfig Config { get; private set; }

        // 기본 정보
        private ComboBox cbBranch;
        private TextBox txtSubstationId, txtSubstationName;
        private TextBox txtAgentId, txtAgentName;
        private TextBox txtServerUrl, txtApiKey, txtCertThumbprint;
        private NumericUpDown nudHeartbeat;

        // 감시 대상
        private DataGridView dgvTargets;

        // 자원 모니터링
        private NumericUpDown nudCpuWarn, nudMemWarn, nudDiskWarn;

        // 허용 명령
        private CheckBox chkAllowReboot;

        // RecoveryChain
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

        private void InitializeComponents()
        {
            Text = "WinMonitor Agent 설정";
            Size = new Size(700, 720);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var tabControl = new TabControl { Dock = DockStyle.Fill };

            // === Tab 1: 기본 정보 ===
            var tabBasic = new TabPage("기본 정보");
            var panelBasic = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16) };

            int y = 10;
            AddLabel(panelBasic, "소속 지사:", 10, y);
            cbBranch = new ComboBox { Left = 140, Top = y, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            cbBranch.Items.AddRange(new object[] { "직할", "제1전력지사", "제2전력지사", "제3전력지사", "제4전력지사", "제5전력지사" });
            panelBasic.Controls.Add(cbBranch);

            y += 30;
            AddLabel(panelBasic, "변전소 ID:", 10, y);
            txtSubstationId = AddTextBox(panelBasic, 140, y, 300, "예: SS-AA-01");

            y += 30;
            AddLabel(panelBasic, "변전소 이름:", 10, y);
            txtSubstationName = AddTextBox(panelBasic, 140, y, 300, "예: AA변전소");

            y += 30;
            AddLabel(panelBasic, "에이전트 ID:", 10, y);
            txtAgentId = AddTextBox(panelBasic, 140, y, 300, "예: HQ-D-AA-SCADA-01");

            y += 30;
            AddLabel(panelBasic, "에이전트 이름:", 10, y);
            txtAgentName = AddTextBox(panelBasic, 140, y, 300, "예: SCADA 서버");

            y += 40;
            AddLabel(panelBasic, "--- 서버 연결 ---", 10, y);

            y += 25;
            AddLabel(panelBasic, "서버 URL:", 10, y);
            txtServerUrl = AddTextBox(panelBasic, 140, y, 300, "https://192.168.1.100:30100");

            y += 30;
            AddLabel(panelBasic, "API Key:", 10, y);
            txtApiKey = AddTextBox(panelBasic, 140, y, 300, "");

            y += 30;
            AddLabel(panelBasic, "인증서 지문:", 10, y);
            txtCertThumbprint = AddTextBox(panelBasic, 140, y, 300, "(선택) 서버 인증서 Thumbprint");

            y += 30;
            AddLabel(panelBasic, "Heartbeat 간격(초):", 10, y);
            nudHeartbeat = new NumericUpDown { Left = 140, Top = y, Width = 80, Minimum = 5, Maximum = 300, Value = 30 };
            panelBasic.Controls.Add(nudHeartbeat);

            tabBasic.Controls.Add(panelBasic);
            tabControl.TabPages.Add(tabBasic);

            // === Tab 2: 감시 대상 ===
            var tabTargets = new TabPage("감시 대상");
            var panelTargets = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

            dgvTargets = new DataGridView
            {
                Left = 10, Top = 10, Width = 640, Height = 400,
                AllowUserToAddRows = true, AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvTargets.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "Type", HeaderText = "유형", Width = 80,
                Items = { "Service", "Process" }
            });
            dgvTargets.Columns.Add("Name", "이름 (서비스명/프로세스명)");
            dgvTargets.Columns.Add("DisplayName", "표시 이름");
            dgvTargets.Columns.Add("RecoveryBatPath", "복구 BAT 경로");
            panelTargets.Controls.Add(dgvTargets);

            y = 420;
            AddLabel(panelTargets, "자원 경고 임계값:", 10, y);
            y += 25;
            AddLabel(panelTargets, "CPU (%):", 10, y);
            nudCpuWarn = new NumericUpDown { Left = 100, Top = y, Width = 60, Minimum = 50, Maximum = 100, Value = 90 };
            panelTargets.Controls.Add(nudCpuWarn);

            AddLabel(panelTargets, "메모리 (%):", 180, y);
            nudMemWarn = new NumericUpDown { Left = 270, Top = y, Width = 60, Minimum = 50, Maximum = 100, Value = 85 };
            panelTargets.Controls.Add(nudMemWarn);

            AddLabel(panelTargets, "디스크 (%):", 350, y);
            nudDiskWarn = new NumericUpDown { Left = 440, Top = y, Width = 60, Minimum = 50, Maximum = 100, Value = 90 };
            panelTargets.Controls.Add(nudDiskWarn);

            y += 35;
            chkAllowReboot = new CheckBox { Text = "원격 재부팅 허용", Left = 10, Top = y, AutoSize = true };
            panelTargets.Controls.Add(chkAllowReboot);

            tabTargets.Controls.Add(panelTargets);
            tabControl.TabPages.Add(tabTargets);

            // === Tab 3: 단계적 자동 복구 (RecoveryChain) ===
            var tabRecovery = new TabPage("단계적 자동 복구");
            var panelRecovery = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

            chkRecoveryEnabled = new CheckBox
            {
                Text = "단계적 자동 복구 활성화", Left = 10, Top = 10, AutoSize = true
            };
            panelRecovery.Controls.Add(chkRecoveryEnabled);

            AddLabel(panelRecovery, "복구 단계 (Order 순서로 실행):", 10, 40);

            dgvRecoverySteps = new DataGridView
            {
                Left = 10, Top = 65, Width = 640, Height = 350,
                AllowUserToAddRows = true, AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvRecoverySteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Order", HeaderText = "순서", Width = 50 });
            dgvRecoverySteps.Columns.Add("Target", "대상 (서비스/프로세스명)");
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "Type", HeaderText = "유형", Width = 80,
                Items = { "Service", "Process" }
            });
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "Action", HeaderText = "복구 액션", Width = 100,
                Items = { "RestartService", "KillAndRestart", "RunBat" }
            });
            dgvRecoverySteps.Columns.Add("BatPath", "BAT 경로 (RunBat시)");
            dgvRecoverySteps.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "HealthCheckType", HeaderText = "헬스체크", Width = 100,
                Items = { "TcpPort", "HttpGet", "ProcessResponding", "(없음)" }
            });
            dgvRecoverySteps.Columns.Add("HealthCheckValue", "포트/URL/타임아웃(초)");
            panelRecovery.Controls.Add(dgvRecoverySteps);

            y = 425;
            AddLabel(panelRecovery, "단계별 최대 재시도:", 10, y);
            nudMaxRetry = new NumericUpDown { Left = 150, Top = y, Width = 60, Minimum = 0, Maximum = 10, Value = 2 };
            panelRecovery.Controls.Add(nudMaxRetry);

            AddLabel(panelRecovery, "전체 실패 시:", 230, y);
            cbFailurePolicy = new ComboBox { Left = 340, Top = y, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cbFailurePolicy.Items.AddRange(new object[] { "StopAndAlert", "ForceReboot", "ContinueNext" });
            cbFailurePolicy.SelectedIndex = 0;
            panelRecovery.Controls.Add(cbFailurePolicy);

            tabRecovery.Controls.Add(panelRecovery);
            tabControl.TabPages.Add(tabRecovery);

            // === Buttons ===
            var panelButtons = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            var btnSave = new Button { Text = "저장", Width = 100, Height = 35, Left = 360, Top = 8 };
            btnSave.Click += BtnSave_Click;
            var btnCancel = new Button { Text = "취소", Width = 100, Height = 35, Left = 470, Top = 8 };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            panelButtons.Controls.Add(btnSave);
            panelButtons.Controls.Add(btnCancel);

            Controls.Add(tabControl);
            Controls.Add(panelButtons);
        }

        private void LoadConfigToForm()
        {
            if (Config == null) return;

            // 기본 정보
            if (!string.IsNullOrEmpty(Config.BranchName))
                cbBranch.SelectedItem = Config.BranchName;
            txtSubstationId.Text = Config.SubstationId ?? "";
            txtSubstationName.Text = Config.SubstationName ?? "";
            txtAgentId.Text = Config.AgentId ?? "";
            txtAgentName.Text = Config.AgentName ?? "";
            txtServerUrl.Text = Config.ServerUrl ?? "https://192.168.1.100:30100";
            txtApiKey.Text = Config.ApiKey ?? "";
            txtCertThumbprint.Text = Config.ServerCertThumbprint ?? "";
            nudHeartbeat.Value = Config.HeartbeatIntervalSeconds > 0 ? Config.HeartbeatIntervalSeconds : 30;

            // 감시 대상
            if (Config.MonitorTargets != null)
            {
                foreach (var t in Config.MonitorTargets)
                {
                    dgvTargets.Rows.Add(t.Type.ToString(), t.Name, t.DisplayName, t.RecoveryBatPath);
                }
            }

            // 자원 경고
            if (Config.ResourceMonitoring != null)
            {
                nudCpuWarn.Value = Config.ResourceMonitoring.CpuWarningPercent;
                nudMemWarn.Value = Config.ResourceMonitoring.MemoryWarningPercent;
                nudDiskWarn.Value = Config.ResourceMonitoring.DiskWarningPercent;
            }

            // 허용 명령
            if (Config.AllowedCommands != null)
            {
                chkAllowReboot.Checked = Config.AllowedCommands.AllowReboot;
            }

            // RecoveryChain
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

        private void BtnSave_Click(object sender, EventArgs e)
        {
            // 유효성 검사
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
            if (string.IsNullOrWhiteSpace(txtApiKey.Text))
            {
                MessageBox.Show("API Key를 입력해주세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // BranchId 매핑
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

            // 감시 대상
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
                    Type = type,
                    Name = name,
                    DisplayName = row.Cells["DisplayName"].Value?.ToString() ?? name,
                    RecoveryBatPath = batPath
                });

                allowedServices.Add(name);
                if (!string.IsNullOrEmpty(batPath)) allowedBats.Add(batPath);
            }
            Config.MonitorTargets = targets.ToArray();

            // 자원 모니터링
            Config.ResourceMonitoring = new ResourceMonitoringConfig
            {
                Enabled = true,
                CpuWarningPercent = (int)nudCpuWarn.Value,
                MemoryWarningPercent = (int)nudMemWarn.Value,
                DiskWarningPercent = (int)nudDiskWarn.Value
            };

            // 허용 명령 (감시 대상에서 자동 생성)
            Config.AllowedCommands = new AllowedCommandsConfig
            {
                AllowReboot = chkAllowReboot.Checked,
                AllowedServices = allowedServices.ToArray(),
                AllowedBatPaths = allowedBats.ToArray()
            };

            // RecoveryChain
            var steps = new List<RecoveryStep>();
            foreach (DataGridViewRow row in dgvRecoverySteps.Rows)
            {
                if (row.IsNewRow) continue;
                var orderStr = row.Cells["Order"].Value?.ToString();
                int order;
                if (!int.TryParse(orderStr, out order)) continue;

                var target = row.Cells["Target"].Value?.ToString();
                if (string.IsNullOrEmpty(target)) continue;

                var step = new RecoveryStep
                {
                    Order = order,
                    Target = target,
                    Type = row.Cells["Type"].Value?.ToString() ?? "Service",
                    Action = row.Cells["Action"].Value?.ToString() ?? "RestartService",
                    BatPath = row.Cells["BatPath"].Value?.ToString()
                };

                var hcType = row.Cells["HealthCheckType"].Value?.ToString();
                var hcValue = row.Cells["HealthCheckValue"].Value?.ToString() ?? "";

                if (!string.IsNullOrEmpty(hcType) && hcType != "(없음)")
                {
                    step.HealthCheck = ParseHealthCheck(hcType, hcValue);
                }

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

        private void AddLabel(Panel panel, string text, int x, int y)
        {
            panel.Controls.Add(new Label { Text = text, Left = x, Top = y + 3, AutoSize = true });
        }

        private TextBox AddTextBox(Panel panel, int x, int y, int width, string placeholder)
        {
            var tb = new TextBox { Left = x, Top = y, Width = width };
            if (!string.IsNullOrEmpty(placeholder))
            {
                tb.ForeColor = Color.Gray;
                tb.Text = placeholder;
                tb.GotFocus += (s, e) =>
                {
                    if (tb.ForeColor == Color.Gray) { tb.Text = ""; tb.ForeColor = Color.Black; }
                };
                tb.LostFocus += (s, e) =>
                {
                    if (string.IsNullOrEmpty(tb.Text)) { tb.ForeColor = Color.Gray; tb.Text = placeholder; }
                };
            }
            panel.Controls.Add(tb);
            return tb;
        }
    }
}
