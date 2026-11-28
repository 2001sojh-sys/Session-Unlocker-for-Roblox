using System;
using System.Collections.Generic;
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

        // 동시에 실행할 Roblox 개수. 4개 이상이 필요하면 이 숫자만 바꾸면 된다.
        private const int TargetInstanceCount = 3;

        private readonly Timer selectionTimer;
        private readonly AppSettings settings;
        private bool selectionArmed;
        private bool lastLeftButtonDown;
        private bool operationRunning;
        private uint selectedProcessId;
        private IntPtr selectedWindow;
        private bool singletonWasClosed;

        // 실행 순서대로 저장한 Roblox PID 목록 (0번 = 첫 번째 Roblox)
        private readonly List<int> instancePids = new List<int>();
        // singletonEvent 처리를 이미 끝낸 PID
        private readonly HashSet<int> unlockedPids = new HashSet<int>();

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

            AppendLog("준비 완료. 1) Roblox 실행 파일 확인 → 2) '1. 첫 Roblox 실행' → 3) '2. 대상 창 찾기' → 4) 나머지 Roblox 자동 실행 순서입니다. (목표: " + TargetInstanceCount + "개)");
            AppendLog("'2. 대상 창 찾기'에서 첫 Roblox 게임 창을 클릭하면 singletonEvent 제거 후 두 번째~" + RobloxLaunchService.OrdinalKo(TargetInstanceCount) + " Player를 차례로 자동 실행합니다.");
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
            instancePids.Clear();
            unlockedPids.Clear();
            btnLaunchSecond.Enabled = false;
            UpdateLaunchNextButtonText();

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
            if (result.Success)
            {
                instancePids.Clear();
                unlockedPids.Clear();
                instancePids.Add((int)pid);
                unlockedPids.Add((int)pid);
                UpdateTargetInfoPids();
            }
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
            AppendLog("마지막 단계: 두 번째~" + RobloxLaunchService.OrdinalKo(TargetInstanceCount) + " Roblox를 차례로 자동 실행합니다.");

            await LaunchRemainingAsync(true);
        }

        private async void btnLaunchSecond_Click(object sender, EventArgs e)
        {
            await LaunchRemainingAsync(false);
        }

        // 목표 개수(TargetInstanceCount)가 될 때까지
        // [직전 Roblox의 singletonEvent 닫기 → 다음 Roblox 실행]을 반복한다.
        private async Task LaunchRemainingAsync(bool automatic)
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
            string launchArguments = txtLaunchArguments.Text;
            operationRunning = true;
            SetOperationButtons(false);
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.MarqueeAnimationSpeed = 25;

            bool allSucceeded = true;
            string failureMessage = null;

            PruneDeadPids();

            while (instancePids.Count < TargetInstanceCount)
            {
                int nextNumber = instancePids.Count + 1;
                string nextOrdinal = RobloxLaunchService.OrdinalKo(nextNumber);

                // 1) 아직 처리하지 않은 Roblox(직전에 실행한 것)의 singletonEvent를 닫는다.
                foreach (int pid in instancePids.ToArray())
                {
                    if (unlockedPids.Contains(pid))
                        continue;

                    lblStatus.Text = "PID " + pid + " 멀티 준비 중";
                    lblStatus.ForeColor = Color.Gold;
                    AppendLog("PID " + pid + "의 '" + SingletonEventName + "' 핸들을 찾아 닫습니다.");

                    int targetPid = pid;
                    HandleCloseResult closeResult = await Task.Run(() =>
                        CloseSingletonWithRetry((uint)targetPid, 10, 500));

                    foreach (string line in closeResult.LogLines)
                        AppendLog(line);

                    if (closeResult.Success)
                    {
                        unlockedPids.Add(pid);
                        AppendLog("PID " + pid + " singletonEvent 제거 완료.");
                    }
                    else if (closeResult.MatchingHandleCount == 0)
                    {
                        // 이벤트가 없으면 막는 것도 없으므로 그대로 진행한다.
                        unlockedPids.Add(pid);
                        AppendLog("PID " + pid + "에서 singletonEvent를 찾지 못했습니다. 이미 없는 것으로 보고 계속 진행합니다.");
                    }
                    else
                    {
                        allSucceeded = false;
                        failureMessage = "PID " + pid + "의 ROBLOX_singletonEvent를 닫지 못했습니다.\r\n" +
                            (closeResult.ErrorMessage ?? "");
                        break;
                    }
                }

                if (!allSucceeded)
                    break;

                // 2) 다음 Roblox를 실행하고, 기존 PID들과 다른 새 PID인지 확인한다.
                lblStatus.Text = nextOrdinal + " Roblox " + (automatic ? "자동 실행 중" : "재실행 중") +
                    " (" + instancePids.Count + "/" + TargetInstanceCount + ")";
                lblStatus.ForeColor = Color.Gold;
                AppendLog(nextOrdinal + " Roblox를 실행합니다. 기존 PID: " + string.Join(", ", instancePids));

                int[] knownPids = instancePids.ToArray();
                int number = nextNumber;
                RobloxLaunchResult launchResult = await Task.Run(() =>
                    RobloxLaunchService.LaunchNextAndObserve(executablePath, launchArguments, knownPids, number, 8000));

                foreach (string line in launchResult.LogLines)
                    AppendLog(line);

                if (!launchResult.Success)
                {
                    allSucceeded = false;
                    failureMessage = launchResult.ErrorMessage ?? (nextOrdinal + " RobloxPlayerBeta를 확인하지 못했습니다.");
                    AppendLog(nextOrdinal + " RobloxPlayerBeta를 별도 PID로 유지하지 못했습니다.");
                    break;
                }

                instancePids.Add(launchResult.DetectedRobloxProcessId);
                AppendLog(nextOrdinal + " Roblox 실행 확인: PID=" + launchResult.DetectedRobloxProcessId +
                    " (" + instancePids.Count + "/" + TargetInstanceCount + ")");
                UpdateTargetInfoPids();
            }

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.MarqueeAnimationSpeed = 0;
            progressBar.Value = allSucceeded ? 100 : 0;
            operationRunning = false;
            SetOperationButtons(true);
            UpdateLaunchNextButtonText();

            if (allSucceeded)
            {
                lblStatus.Text = "멀티 실행 완료 (" + instancePids.Count + "/" + TargetInstanceCount + ")";
                lblStatus.ForeColor = Color.FromArgb(138, 221, 122);
                AppendLog("완료: " + FormatPidList());

                MessageBox.Show(
                    TargetInstanceCount + "개의 RobloxPlayerBeta.exe가 각각 별도 PID로 실행된 것을 확인했습니다.\r\n\r\n" +
                    FormatPidList().Replace(", ", "\r\n"),
                    "멀티 실행 완료",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            string failedOrdinal = RobloxLaunchService.OrdinalKo(instancePids.Count + 1);
            lblStatus.Text = failedOrdinal + " Roblox 실행 실패 (" + instancePids.Count + "/" + TargetInstanceCount + ")";
            lblStatus.ForeColor = Color.IndianRed;

            MessageBox.Show(
                failureMessage +
                "\r\n\r\n현재 실행 중: " + FormatPidList() +
                "\r\n\r\n'" + btnLaunchSecond.Text + "'로 재시도하거나 진행 로그를 확인해주세요.",
                failedOrdinal + " Roblox 실행 실패",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        // Roblox가 막 켜진 직후에는 singletonEvent가 아직 없을 수 있어 몇 번 다시 시도한다.
        private static HandleCloseResult CloseSingletonWithRetry(uint pid, int attempts, int delayMilliseconds)
        {
            HandleCloseResult result = null;
            for (int i = 0; i < attempts; i++)
            {
                result = RobloxHandleService.CloseSingletonEvent(pid, SingletonEventName);
                if (result.Success || result.MatchingHandleCount > 0)
                    return result;

                System.Threading.Thread.Sleep(delayMilliseconds);
            }
            return result;
        }

        // 도중에 꺼진 Roblox(첫 번째 제외)는 목록에서 빼서 다시 채울 수 있게 한다.
        private void PruneDeadPids()
        {
            for (int i = instancePids.Count - 1; i >= 1; i--)
            {
                int pid = instancePids[i];
                if (!IsRobloxAlive(pid))
                {
                    AppendLog("PID " + pid + " Roblox가 종료되어 목록에서 제외합니다.");
                    instancePids.RemoveAt(i);
                    unlockedPids.Remove(pid);
                }
            }
            UpdateTargetInfoPids();
        }

        private string FormatPidList()
        {
            if (instancePids.Count == 0)
                return "(없음)";

            List<string> parts = new List<string>();
            for (int i = 0; i < instancePids.Count; i++)
                parts.Add(RobloxLaunchService.OrdinalKo(i + 1) + " PID: " + instancePids[i]);
            return string.Join(", ", parts);
        }

        private void UpdateTargetInfoPids()
        {
            const string marker = "실행된 Roblox PID";
            string text = txtTargetInfo.Text;
            int index = text.IndexOf(Environment.NewLine + marker, StringComparison.Ordinal);
            if (index >= 0)
                text = text.Substring(0, index);

            if (instancePids.Count > 0)
                text += Environment.NewLine + marker + " (" + instancePids.Count + "/" + TargetInstanceCount + "): " + FormatPidList();

            txtTargetInfo.Text = text;
        }

        private void UpdateLaunchNextButtonText()
        {
            if (singletonWasClosed && instancePids.Count >= TargetInstanceCount)
                btnLaunchSecond.Text = TargetInstanceCount + "개 실행 완료";
            else if (singletonWasClosed && instancePids.Count > 0)
                btnLaunchSecond.Text = RobloxLaunchService.OrdinalKo(instancePids.Count + 1) + " 다시 실행";
            else
                btnLaunchSecond.Text = "남은 Roblox 다시 실행";
        }

        private bool IsSelectedRobloxAlive()
        {
            if (selectedProcessId == 0)
                return false;

            return IsRobloxAlive((int)selectedProcessId);
        }

        private static bool IsRobloxAlive(int pid)
        {
            try
            {
                using (Process process = Process.GetProcessById(pid))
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
            instancePids.Clear();
            unlockedPids.Clear();
            UpdateLaunchNextButtonText();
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
            btnLaunchSecond.Enabled = enabled && singletonWasClosed && selectedProcessId != 0 && instancePids.Count < TargetInstanceCount;
            btnKillRoblox.Enabled = enabled;
            txtLaunchArguments.Enabled = enabled;
        }

        private void UpdateWorkflowButtons()
        {
            if (operationRunning)
                return;

            btnLaunchFirst.Enabled = RobloxExecutableLocator.IsValid(txtExePath.Text.Trim());
            btnSelectWindow.Enabled = RobloxLaunchService.GetRobloxProcessIds().Length > 0;
            btnLaunchSecond.Enabled = singletonWasClosed && selectedProcessId != 0 && IsSelectedRobloxAlive()
                && instancePids.Count < TargetInstanceCount;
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
