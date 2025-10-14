using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace SessionUnlockerForRoblox
{
    public partial class MainForm : Form
    {
        private const string MutexName = "ROBLOX_singletonMutex";
        private Mutex mutex;

        public MainForm()
        {
            InitializeComponent();
            this.Load += MainForm_Load; // Form Load 이벤트 핸들러 추가
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // 사용자가 요청한 안내 팝업 메시지
            MessageBox.Show(
                "이 프로그램은 Roblox의 다중 실행을 도와주는 도구입니다.\n\n" +
                "이 프로그램의 사용으로 인해 발생하는 모든 문제(계정 정지 등)에 대한 책임은 사용자 본인에게 있습니다.\n\n" +
                "제작자: 도금설계자의 비밀공간 (endbalance.tistory.com)",
                "주의사항",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            // 뮤텍스 생성 시도
            bool createdNew;
            mutex = new Mutex(true, MutexName, out createdNew);

            if (!createdNew)
            {
                MessageBox.Show("이미 다른 Roblox 또는 세션 언락커가 실행 중입니다.\n모든 관련 프로그램을 종료 후 다시 시도해주세요.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // 즉시 닫도록 수정
                this.Close();
            }
        }

        private void btnActivate_Click(object sender, EventArgs e)
        {
            this.TopMost = false;
            this.btnActivate.Enabled = false;
            this.btnActivate.Text = "활성화 진행 중...";

            // 작업을 처리할 새 스레드 생성
            Thread unlockThread = new Thread(PerformUnlock);
            unlockThread.IsBackground = true;
            unlockThread.Start();
        }

        private void PerformUnlock()
        {
            // 프로그레스 바 애니메이션
            for (int i = 0; i <= 100; i++)
            {
                // UI 스레드에서 안전하게 컨트롤 업데이트
                this.Invoke((MethodInvoker)delegate
                {
                    progressBar.Value = i;
                });
                Thread.Sleep(15); // 약간의 딜레이로 부드러운 애니메이션
            }

            // 작업 완료 후 UI 업데이트
            this.Invoke((MethodInvoker)delegate
            {
                lblStatus.Text = "활성화됨";
                lblStatus.ForeColor = Color.FromArgb(138, 221, 122); // 밝은 녹색
                btnActivate.Text = "활성화 완료";
                MessageBox.Show("세션이 활성화되었습니다.\n이제 Roblox를 여러 번 실행할 수 있습니다.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
        }
    }
}