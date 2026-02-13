using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinMonitor.AgentTray
{
    public class PasswordDialog : Form
    {
        private const string HardcodedPassword = "winmon2024!";

        private readonly TextBox _txtPassword;
        private readonly Label _lblError;

        public bool Authenticated { get; private set; }

        public PasswordDialog()
        {
            Text = "설정 접근";
            Size = new Size(360, 200);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Theme.Apply(this);

            var lblTitle = new Label
            {
                Text = "비밀번호를 입력하세요",
                Font = Theme.H3,
                ForeColor = Theme.Text,
                Location = new Point(24, 18),
                AutoSize = true
            };
            Controls.Add(lblTitle);

            _txtPassword = new TextBox
            {
                Location = new Point(24, 48),
                Size = new Size(292, 26),
                UseSystemPasswordChar = true,
                Font = Theme.Body,
                BackColor = Theme.BgInput,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle
            };
            _txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; OnSubmit(); }
            };
            Controls.Add(_txtPassword);

            _lblError = new Label
            {
                Text = "",
                Font = Theme.Small,
                ForeColor = Theme.Danger,
                Location = new Point(24, 80),
                AutoSize = true
            };
            Controls.Add(_lblError);

            var btnOk = new Button
            {
                Text = "확인",
                Size = new Size(70, 28),
                Location = new Point(242, 110),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Accent,
                ForeColor = Color.White,
                Font = Theme.Body,
                Cursor = Cursors.Hand
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += (s, e) => OnSubmit();
            Controls.Add(btnOk);

            var btnCancel = new Button
            {
                Text = "취소",
                Size = new Size(60, 28),
                Location = new Point(174, 110),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.BgCard,
                ForeColor = Theme.TextDim,
                Font = Theme.Body,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = Theme.Border;
            btnCancel.Click += (s, e) =>
            {
                Authenticated = false;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnCancel);

            ActiveControl = _txtPassword;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int preference = 3; // DWMWCP_ROUNDSMALL
                DwmSetWindowAttribute(Handle, 33, ref preference, sizeof(int));
            }
            catch { }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        private void OnSubmit()
        {
            if (_txtPassword.Text == HardcodedPassword)
            {
                Authenticated = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                _lblError.Text = "비밀번호가 올바르지 않습니다";
                _txtPassword.SelectAll();
                _txtPassword.Focus();
            }
        }
    }
}
