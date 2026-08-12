using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SessionUnlockerForRoblox
{
    public partial class MainForm : Form
    {
        private const string RobloxProcessName = "RobloxPlayerBeta";
        private const string SingletonEventName = "ROBLOX_singletonEvent";

        private readonly Timer selectionTimer;
        private readonly AppSettings settings;
        private bool selectionArmed;
        private bool lastLeftButtonDown;
        private bool operationRunning;
        private uint selectedProcessId;
        private IntPtr selectedWindow;
        private bool singletonWasClosed;

        public MainForm()
        {
            InitializeComponent();

            settings = AppSettings.Load();

            selectionTimer = new Timer();
            selectionTimer.Interval = 30;
            selectionTimer.Tick += SelectionTimer_Tick;

            Load += MainForm_Load;
            FormClosed += MainForm_FormClosed;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            txtLaunchArguments.Text = string.IsNullOrWhiteSpace(settings.LaunchArguments)
                ? "--app --rloc ko_kr --gloc ko_kr"
                : settings.LaunchArguments;

            string configured = settings.RobloxExecutablePath;
            if (RobloxExecutableLocator.IsValid(configured))
            {
                txtExePath.Text = configured;
                AppendLog("저장된 Roblox 실행 파일을 불러왔습니다: " + configured);
            }
            else
            {
                DetectExecutable(false);
            }

            AppendLog("준비 완료. 1) Roblox 실행 파일 확인 → 2) '1. 첫 Roblox 실행' → 3) '2. 대상 창 찾기' → 4) 두 번째 Roblox 자동 실행 순서입니다.");
            AppendLog("'2. 대상 창 찾기'에서 첫 Roblox 게임 창을 클릭하면 singletonEvent 제거 후 두 번째 Player를 자동 실행합니다.");
            UpdateWorkflowButtons();
        }

        private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            selectionTimer.Stop();
            selectionTimer.Dispose();
            SaveSettings();
        }

        private void SaveSettings()
        {
            settings.RobloxExecutablePath = txtExePath.Text.Trim();
            settings.LaunchArguments = txtLaunchArguments.Text;
            settings.AutoLaunchAfterUnlock = true;
            settings.Save();
        }

        private void btnBrowseExe_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "RobloxPlayerBeta.exe 선택";
                dialog.Filter = "Roblox Player (RobloxPlayerBeta.exe)|RobloxPlayerBeta.exe|실행 파일 (*.exe)|*.exe";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                string current = txtExePath.Text.Trim();
                if (File.Exists(current))
                    dialog.InitialDirectory = Path.GetDirectoryName(current);

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                if (!RobloxExecutableLocator.IsValid(dialog.FileName))
                {
                    MessageBox.Show(
                        "파일명이 RobloxPlayerBeta.exe인 Player 실행 파일을 선택해주세요.",
                        "잘못된 실행 파일",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                txtExePath.Text = dialog.FileName;
                SaveSettings();
                AppendLog("Roblox 실행 파일 수동 지정: " + dialog.FileName);
                UpdateWorkflowButtons();
            }
        }

        private void btnAutoDetectExe_Click(object sender, EventArgs e)
        {
            DetectExecutable(true);
            UpdateWorkflowButtons();
        }

        private void DetectExecutable(bool showMessage)
        {
            string detected = RobloxExecutableLocator.FindBestCandidate();
            if (RobloxExecutableLocator.IsValid(detected))
            {
                txtExePath.Text = detected;
                SaveSettings();
                AppendLog("RobloxPlayerBeta.exe 자동 탐지: " + detected);

                if (showMessage)
                {
                    MessageBox.Show(
                        "Roblox 실행 파일을 찾았습니다.\r\n\r\n" + detected,
                        "자동 탐지 완료",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            else if (showMessage)
            {
                MessageBox.Show(
                    "RobloxPlayerBeta.exe를 자동으로 찾지 못했습니다. '실행 파일 선택'으로 직접 지정해주세요.",
                    "자동 탐지 실패",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private async void btnLaunchFirst_Click(object sender, EventArgs e)
        {
            if (operationRunning)
                return;

            string executablePath = txtExePath.Text.Trim();
            if (!RobloxExecutableLocator.IsValid(executablePath))
            {
                MessageBox.Show(
                    "먼저 RobloxPlayerBeta.exe를 자동 탐지하거나 직접 지정해주세요.",
                    "실행 파일 필요",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            int[] existing = RobloxLaunchService.GetRobloxProcessIds();
            if (existing.Length > 0)
            {
                MessageBox.Show(
                    "RobloxPlayerBeta.exe가 이미 실행 중입니다.\r\n\r\n" +
                    "첫 번째 Roblox가 맞다면 '2. 대상 창 찾기'를 사용하세요.\r\n" +
                    "처음부터 다시 시작하려면 'Roblox 모두 종료'를 먼저 눌러주세요.",
                    "Roblox가 이미 실행 중",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                AppendLog("1번 실행 취소: Roblox가 이미 실행 중입니다. PID=" + string.Join(", ", existing));
                UpdateWorkflowButtons();
                return;
            }

            SaveSettings();
            string firstLaunchArguments = txtLaunchArguments.Text;
            operationRunning = true;
            SetOperationButtons(false);
            lblStatus.Text = "첫 Roblox 실행 중";
            lblStatus.ForeColor = Color.Gold;
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.MarqueeAnimationSpeed = 25;
            AppendLog("1번 단계 시작: 첫 RobloxPlayerBeta.exe를 직접 실행합니다.");

            RobloxLaunchResult result = await Task.Run(() =>
                RobloxLaunchService.LaunchFirstAndObserve(executablePath, firstLaunchArguments, 8000));

            foreach (string line in result.LogLines)
                AppendLog(line);

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.MarqueeAnimationSpeed = 0;
            progressBar.Value = result.Success ? 100 : 0;
            operationRunning = false;
            SetOperationButtons(true);

            if (result.Success)
            {
                lblStatus.Text = "첫 Roblox 실행 완료";
                lblStatus.ForeColor = Color.FromArgb(138, 221, 122);
                AppendLog("첫 Roblox 실행 확인: PID=" + result.DetectedRobloxProcessId);
                AppendLog("다음 단계: '2. 대상 창 찾기'를 누르고 방금 열린 Roblox 창을 클릭하세요.");
                UpdateWorkflowButtons();
                return;
            }

            lblStatus.Text = "첫 Roblox 실행 실패";
            lblStatus.ForeColor = Color.IndianRed;
            MessageBox.Show(
                (result.ErrorMessage ?? "첫 RobloxPlayerBeta.exe 실행을 확인하지 못했습니다.") +
                "\r\n\r\n진행 로그를 확인해주세요.",
                "첫 Roblox 실행 실패",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void btnSelectWindow_Click(object sender, EventArgs e)
        {
            if (operationRunning)
            {
                MessageBox.Show("현재 작업이 진행 중입니다.", "작업 중",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (RobloxLaunchService.GetRobloxProcessIds().Length == 0)
            {
                MessageBox.Show(
                    "실행 중인 RobloxPlayerBeta.exe가 없습니다.\r\n\r\n먼저 '1. 첫 Roblox 실행'을 눌러주세요.",
                    "첫 Roblox 필요",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (selectionArmed)
            {
                CancelWindowSelection("대상 선택이 취소되었습니다.");
                return;
            }

            selectionArmed = true;
            selectedProcessId = 0;
            selectedWindow = IntPtr.Zero;
            singletonWasClosed = false;
            btnLaunchSecond.Enabled = false;

            btnSelectWindow.Text = "선택 취소";
            lblStatus.Text = "첫 Roblox 창을 클릭하세요";
            lblStatus.ForeColor = Color.Gold;
            Cursor = Cursors.Cross;

            lastLeftButtonDown = IsLeftButtonDown();
            selectionTimer.Start();

            AppendLog("2번 단계 시작: 다음에 클릭하는 최상위 창의 HWND/PID를 가져옵니다.");
        }

        private void SelectionTimer_Tick(object sender, EventArgs e)
        {
            if (!selectionArmed)
                return;

            bool down = IsLeftButtonDown();
            if (down && !lastLeftButtonDown)
            {
                NativeMethods.POINT point;
                if (NativeMethods.GetCursorPos(out point))
                {
                    IntPtr hwnd = NativeMethods.WindowFromPoint(point);
                    IntPtr root = hwnd == IntPtr.Zero ? IntPtr.Zero : NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);
                    if (root == IntPtr.Zero)
                        root = hwnd;

                    if (root == Handle)
                        AppendLog("현재 도구 창이 선택되었습니다. 첫 Roblox 게임 창을 클릭해주세요.");
                    else
                        CaptureWindow(root);
                }
            }

            lastLeftButtonDown = down;
        }

        private async void CaptureWindow(IntPtr hwnd)
        {
            selectionTimer.Stop();
            selectionArmed = false;
            Cursor = Cursors.Default;
            btnSelectWindow.Text = "2. 대상 창 찾기";

            if (hwnd == IntPtr.Zero)
            {
                SetError("선택한 창의 HWND를 가져오지 못했습니다.");
                return;
            }

            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0)
            {
                SetError("선택한 창의 PID를 가져오지 못했습니다.");
                return;
            }

            string processName;
            string processPath;
            string windowTitle = NativeMethods.ReadWindowText(hwnd);
            string windowClass = NativeMethods.ReadWindowClass(hwnd);

            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                {
                    processName = process.ProcessName;
                    processPath = NativeMethods.ReadProcessImagePath(pid);
                }
            }
            catch (Exception ex)
            {
                SetError("선택한 프로세스 정보를 읽지 못했습니다: " + ex.Message);
                return;
            }

            selectedWindow = hwnd;
            selectedProcessId = pid;

            txtTargetInfo.Text =
                "HWND: 0x" + hwnd.ToInt64().ToString("X") + Environment.NewLine +
                "PID: " + pid + Environment.NewLine +
                "Process: " + processName + ".exe" + Environment.NewLine +
                "Path: " + processPath + Environment.NewLine +
                "Window title: " + (string.IsNullOrEmpty(windowTitle) ? "(없음)" : windowTitle) + Environment.NewLine +
                "Window class: " + (string.IsNullOrEmpty(windowClass) ? "(확인 불가)" : windowClass);

            AppendLog("창 선택 완료: HWND=0x" + hwnd.ToInt64().ToString("X") + ", PID=" + pid + ", Process=" + processName + ".exe");

            if (!string.Equals(processName, RobloxProcessName, StringComparison.OrdinalIgnoreCase))
            {
                SetError(
                    "선택한 창은 RobloxPlayerBeta.exe가 아닙니다.\r\n\r\n" +
                    "선택된 프로세스: " + processName + ".exe\r\n" +
                    "첫 번째 Roblox 게임 창 자체를 클릭해주세요.");
                selectedProcessId = 0;
                UpdateWorkflowButtons();
                return;
            }

            if (RobloxExecutableLocator.IsValid(processPath))
            {
                txtExePath.Text = processPath;
                SaveSettings();
                AppendLog("선택한 첫 Roblox의 실제 실행 경로를 자동 적용했습니다: " + processPath);
            }

            await RunHandleOperationAsync();
        }

        private async Task RunHandleOperationAsync()
        {
            if (selectedProcessId == 0 || operationRunning)
                return;

            operationRunning = true;
            SetOperationButtons(false);
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.MarqueeAnimationSpeed = 25;
            lblStatus.Text = "멀티 준비 중";
            lblStatus.ForeColor = Color.Gold;

            uint pid = selectedProcessId;
            AppendLog("선택 PID " + pid + "의 시스템 핸들 테이블을 분석합니다.");
            AppendLog("Event 객체 중 '" + SingletonEventName + "' 이름을 가진 핸들만 닫습니다.");

            HandleCloseResult result = await Task.Run(() =>
                RobloxHandleService.CloseSingletonEvent(pid, SingletonEventName));

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.MarqueeAnimationSpeed = 0;
            progressBar.Value = result.Success ? 100 : 0;

            foreach (string line in result.LogLines)
                AppendLog(line);

            AppendLog(
                "분석 결과: Roblox 핸들 " + result.ScannedHandleCount +
                "개 / Event 핸들 " + result.EventHandleCount +
                "개 / 이름 일치 " + result.MatchingHandleCount +
                "개 / 닫기 성공 " + result.ClosedHandleCount + "개");

            singletonWasClosed = result.Success;
            operationRunning = false;
            SetOperationButtons(true);

            if (!result.Success)
            {
                lblStatus.Text = "멀티 준비 실패";
                lblStatus.ForeColor = Color.IndianRed;
                MessageBox.Show(
                    result.ErrorMessage ?? "ROBLOX_singletonEvent를 처리하지 못했습니다.",
                    "처리 실패",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            lblStatus.Text = "멀티 준비 완료";
            lblStatus.ForeColor = Color.FromArgb(138, 221, 122);
            AppendLog("ROBLOX_singletonEvent 제거 완료. 첫 Roblox는 그대로 유지합니다.");
            AppendLog("마지막 단계: 두 번째 Roblox를 자동 실행합니다.");

            await LaunchSecondAsync(true);
        }

        private async void btnLaunchSecond_Click(object sender, EventArgs e)
        {
            await LaunchSecondAsync(false);
        }

        private async Task LaunchSecondAsync(bool automatic)
        {
            if (operationRunning)
                return;

            if (!singletonWasClosed)
            {
                MessageBox.Show(
                    "먼저 '2. 대상 창 찾기'로 첫 Roblox 창을 선택해 멀티 준비를 완료해주세요.",
                    "멀티 준비 필요",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (!IsSelectedRobloxAlive())
            {
                SetError("첫 번째 Roblox 프로세스가 종료되었습니다. 1번부터 다시 진행해주세요.");
                return;
            }

            string executablePath = txtExePath.Text.Trim();
            if (!RobloxExecutableLocator.IsValid(executablePath))
            {
                MessageBox.Show(
                    "올바른 RobloxPlayerBeta.exe를 먼저 지정해주세요.",
                    "실행 파일 필요",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            SaveSettings();
            string secondLaunchArguments = txtLaunchArguments.Text;
            operationRunning = true;
            SetOperationButtons(false);
            lblStatus.Text = automatic ? "두 번째 Roblox 자동 실행 중" : "두 번째 Roblox 재실행 중";
            lblStatus.ForeColor = Color.Gold;
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.MarqueeAnimationSpeed = 25;

            int firstPid = (int)selectedProcessId;
            RobloxLaunchResult launchResult = await Task.Run(() =>
                RobloxLaunchService.LaunchSecondAndObserve(executablePath, secondLaunchArguments, firstPid, 8000));

            foreach (string line in launchResult.LogLines)
                AppendLog(line);

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.MarqueeAnimationSpeed = 0;
            progressBar.Value = launchResult.Success ? 100 : 0;
            operationRunning = false;
            SetOperationButtons(true);

            if (launchResult.Success)
            {
                lblStatus.Text = "멀티 실행 완료";
                lblStatus.ForeColor = Color.FromArgb(138, 221, 122);
                AppendLog("완료: 첫 PID=" + firstPid + ", 두 번째 PID=" + launchResult.DetectedRobloxProcessId);

                MessageBox.Show(
                    "두 개의 RobloxPlayerBeta.exe가 별도 PID로 실행된 것을 확인했습니다.\r\n\r\n" +
                    "첫 번째 PID: " + firstPid + "\r\n" +
                    "두 번째 PID: " + launchResult.DetectedRobloxProcessId,
                    "멀티 실행 완료",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            lblStatus.Text = "두 번째 Roblox 실행 실패";
            lblStatus.ForeColor = Color.IndianRed;
            AppendLog("두 번째 RobloxPlayerBeta를 별도 PID로 유지하지 못했습니다.");

            MessageBox.Show(
                (launchResult.ErrorMessage ?? "두 번째 RobloxPlayerBeta를 확인하지 못했습니다.") +
                "\r\n\r\n'두 번째 다시 실행'으로 재시도하거나 진행 로그를 확인해주세요.",
                "두 번째 Roblox 실행 실패",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private bool IsSelectedRobloxAlive()
        {
            if (selectedProcessId == 0)
                return false;

            try
            {
                using (Process process = Process.GetProcessById((int)selectedProcessId))
                    return string.Equals(process.ProcessName, RobloxProcessName, StringComparison.OrdinalIgnoreCase) && !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private void btnKillRoblox_Click(object sender, EventArgs e)
        {
            Process[] processes = Process.GetProcessesByName(RobloxProcessName);
            if (processes.Length == 0)
            {
                MessageBox.Show("현재 실행 중인 RobloxPlayerBeta.exe가 없습니다.", "Roblox 종료",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                UpdateWorkflowButtons();
                return;
            }

            int killed = 0;
            int failed = 0;

            foreach (Process process in processes)
            {
                try
                {
                    process.Kill();
                    if (process.WaitForExit(3000))
                        killed++;
                    else
                        failed++;
                }
                catch
                {
                    failed++;
                }
                finally
                {
                    process.Dispose();
                }
            }

            selectedProcessId = 0;
            selectedWindow = IntPtr.Zero;
            singletonWasClosed = false;
            txtTargetInfo.Clear();
            progressBar.Value = 0;
            lblStatus.Text = "대기 중";
            lblStatus.ForeColor = Color.Gray;
            AppendLog("Roblox 종료 요청: 성공 " + killed + "개, 실패 " + failed + "개");
            UpdateWorkflowButtons();

            MessageBox.Show(
                "종료 성공: " + killed + "개\r\n종료 실패: " + failed + "개",
                "Roblox 종료 결과",
                MessageBoxButtons.OK,
                failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void SetOperationButtons(bool enabled)
        {
            btnBrowseExe.Enabled = enabled;
            btnAutoDetectExe.Enabled = enabled;
            btnLaunchFirst.Enabled = enabled && RobloxExecutableLocator.IsValid(txtExePath.Text.Trim());
            btnSelectWindow.Enabled = enabled;
            btnLaunchSecond.Enabled = enabled && singletonWasClosed && selectedProcessId != 0;
            btnKillRoblox.Enabled = enabled;
            txtLaunchArguments.Enabled = enabled;
        }

        private void UpdateWorkflowButtons()
        {
            if (operationRunning)
                return;

            btnLaunchFirst.Enabled = RobloxExecutableLocator.IsValid(txtExePath.Text.Trim());
            btnSelectWindow.Enabled = RobloxLaunchService.GetRobloxProcessIds().Length > 0;
            btnLaunchSecond.Enabled = singletonWasClosed && selectedProcessId != 0 && IsSelectedRobloxAlive();
            btnKillRoblox.Enabled = true;
        }

        private void CancelWindowSelection(string message)
        {
            selectionArmed = false;
            selectionTimer.Stop();
            Cursor = Cursors.Default;
            btnSelectWindow.Text = "2. 대상 창 찾기";
            lblStatus.Text = "대기 중";
            lblStatus.ForeColor = Color.Gray;
            AppendLog(message);
            UpdateWorkflowButtons();
        }

        private void SetError(string message)
        {
            lblStatus.Text = "오류";
            lblStatus.ForeColor = Color.IndianRed;
            AppendLog("오류: " + message.Replace("\r", " ").Replace("\n", " "));
            MessageBox.Show(message, "오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void AppendLog(string message)
        {
            if (txtLog.TextLength > 0)
                txtLog.AppendText(Environment.NewLine);

            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message);
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.ScrollToCaret();
        }

        private static bool IsLeftButtonDown()
        {
            return (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
        }
    }
}
