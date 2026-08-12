using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RobloxPlayerBetaTestStub
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new StubForm());
        }
    }

    internal sealed class StubForm : Form
    {
        private const string EventName = "ROBLOX_singletonEvent";
        private const uint EVENT_ALL_ACCESS = 0x1F0003;

        private IntPtr eventHandle = IntPtr.Zero;
        private readonly Label lblState;
        private readonly Label lblPid;
        private readonly Label lblHandle;
        private readonly Button btnRecreate;
        private readonly Timer timer;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateEvent(
            IntPtr lpEventAttributes,
            [MarshalAs(UnmanagedType.Bool)] bool bManualReset,
            [MarshalAs(UnmanagedType.Bool)] bool bInitialState,
            string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetHandleInformation(IntPtr hObject, out uint lpdwFlags);

        public StubForm()
        {
            Text = "RobloxPlayerBeta Test Stub - click this window";
            ClientSize = new Size(560, 250);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 30, 30);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Label title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 20),
                Text = "RobloxPlayerBeta.exe 통합 테스트용 가짜 클라이언트"
            };

            Label desc = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.Gainsboro,
                Location = new Point(20, 62),
                Text = "이 프로그램은 실제 Roblox가 아닙니다. ROBLOX_singletonEvent 핸들 처리만 테스트합니다."
            };

            lblPid = new Label
            {
                AutoSize = true,
                Font = new Font("Consolas", 10F),
                ForeColor = Color.Gainsboro,
                Location = new Point(20, 100)
            };

            lblHandle = new Label
            {
                AutoSize = true,
                Font = new Font("Consolas", 10F),
                ForeColor = Color.Gainsboro,
                Location = new Point(20, 126)
            };

            lblState = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.Gold,
                Location = new Point(20, 158)
            };

            btnRecreate = new Button
            {
                BackColor = Color.FromArgb(0, 122, 204),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(350, 150),
                Size = new Size(180, 42),
                Text = "테스트 이벤트 다시 생성"
            };
            btnRecreate.FlatAppearance.BorderSize = 0;
            btnRecreate.Click += delegate { CreateTestEvent(); };

            Controls.Add(title);
            Controls.Add(desc);
            Controls.Add(lblPid);
            Controls.Add(lblHandle);
            Controls.Add(lblState);
            Controls.Add(btnRecreate);

            timer = new Timer { Interval = 300 };
            timer.Tick += delegate { RefreshState(); };

            Shown += delegate
            {
                CreateTestEvent();
                timer.Start();
            };

            FormClosed += delegate
            {
                // 테스트 핸들은 일부러 CloseHandle 하지 않습니다.
                // 외부 도구가 이미 닫았을 수 있어 stale handle 재사용 위험을 피하고,
                // 프로세스 종료 시 Windows가 남은 핸들을 정리하도록 둡니다.
                timer.Stop();
                timer.Dispose();
            };
        }

        private void CreateTestEvent()
        {
            eventHandle = CreateEvent(IntPtr.Zero, false, false, EventName);
            RefreshState();
        }

        private void RefreshState()
        {
            lblPid.Text = "PID: " + System.Diagnostics.Process.GetCurrentProcess().Id;
            lblHandle.Text = "Handle: 0x" + eventHandle.ToInt64().ToString("X") + " / Name: " + EventName;

            uint flags;
            bool valid = eventHandle != IntPtr.Zero && GetHandleInformation(eventHandle, out flags);

            lblState.Text = valid
                ? "상태: OPEN - Unlocker가 이 핸들을 찾아 닫아야 합니다."
                : "상태: CLOSED - 통합 테스트 성공";
            lblState.ForeColor = valid ? Color.Gold : Color.FromArgb(138, 221, 122);
            btnRecreate.Enabled = !valid;
        }
    }
}
