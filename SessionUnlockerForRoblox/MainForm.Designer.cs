using System.Drawing;
using System.Windows.Forms;

namespace SessionUnlockerForRoblox
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private Panel headerPanel;
        private Label lblTitle;
        private Label lblDescription;
        private Label lblExeTitle;
        private TextBox txtExePath;
        private Button btnBrowseExe;
        private Button btnAutoDetectExe;
        private Label lblArgsTitle;
        private TextBox txtLaunchArguments;
        private Button btnLaunchFirst;
        private Button btnSelectWindow;
        private Button btnLaunchSecond;
        private Button btnKillRoblox;
        private Label lblStatusText;
        private Label lblStatus;
        private ProgressBar progressBar;
        private Label lblTargetTitle;
        private TextBox txtTargetInfo;
        private Label lblLogTitle;
        private TextBox txtLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.headerPanel = new Panel();
            this.lblTitle = new Label();
            this.lblDescription = new Label();
            this.lblExeTitle = new Label();
            this.txtExePath = new TextBox();
            this.btnBrowseExe = new Button();
            this.btnAutoDetectExe = new Button();
            this.lblArgsTitle = new Label();
            this.txtLaunchArguments = new TextBox();
            this.btnLaunchFirst = new Button();
            this.btnSelectWindow = new Button();
            this.btnLaunchSecond = new Button();
            this.btnKillRoblox = new Button();
            this.lblStatusText = new Label();
            this.lblStatus = new Label();
            this.progressBar = new ProgressBar();
            this.lblTargetTitle = new Label();
            this.txtTargetInfo = new TextBox();
            this.lblLogTitle = new Label();
            this.txtLog = new TextBox();
            this.headerPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // headerPanel
            //
            this.headerPanel.BackColor = Color.FromArgb(18, 18, 20);
            this.headerPanel.Controls.Add(this.lblTitle);
            this.headerPanel.Dock = DockStyle.Top;
            this.headerPanel.Location = new Point(0, 0);
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Size = new Size(840, 62);
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            this.lblTitle.ForeColor = Color.White;
            this.lblTitle.Location = new Point(20, 14);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new Size(384, 32);
            this.lblTitle.Text = "Roblox Multi Instance Auto Launcher";
            //
            // lblDescription
            //
            this.lblDescription.AutoSize = true;
            this.lblDescription.Font = new Font("Segoe UI", 9.5F);
            this.lblDescription.ForeColor = Color.Gainsboro;
            this.lblDescription.Location = new Point(22, 76);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new Size(770, 34);
            this.lblDescription.Text = "실행 파일 확인 → 1. 첫 Roblox 실행 → 2. 대상 창 찾기 → singletonEvent 제거 → 두 번째·세 번째 Roblox 자동 실행\r\n첫 Roblox를 별도로 실행할 필요 없이 이 프로그램 안에서 처음부터 끝까지 진행합니다.";
            //
            // lblExeTitle
            //
            this.lblExeTitle.AutoSize = true;
            this.lblExeTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            this.lblExeTitle.ForeColor = Color.Gainsboro;
            this.lblExeTitle.Location = new Point(22, 125);
            this.lblExeTitle.Name = "lblExeTitle";
            this.lblExeTitle.Size = new Size(153, 19);
            this.lblExeTitle.Text = "Roblox 실행 파일 지정";
            //
            // txtExePath
            //
            this.txtExePath.BackColor = Color.FromArgb(35, 35, 38);
            this.txtExePath.BorderStyle = BorderStyle.FixedSingle;
            this.txtExePath.Font = new Font("Consolas", 8.8F);
            this.txtExePath.ForeColor = Color.Gainsboro;
            this.txtExePath.Location = new Point(25, 150);
            this.txtExePath.Name = "txtExePath";
            this.txtExePath.Size = new Size(555, 21);
            //
            // btnBrowseExe
            //
            this.btnBrowseExe.BackColor = Color.FromArgb(75, 75, 78);
            this.btnBrowseExe.FlatAppearance.BorderSize = 0;
            this.btnBrowseExe.FlatStyle = FlatStyle.Flat;
            this.btnBrowseExe.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.btnBrowseExe.ForeColor = Color.White;
            this.btnBrowseExe.Location = new Point(590, 147);
            this.btnBrowseExe.Name = "btnBrowseExe";
            this.btnBrowseExe.Size = new Size(105, 28);
            this.btnBrowseExe.Text = "실행 파일 선택";
            this.btnBrowseExe.UseVisualStyleBackColor = false;
            this.btnBrowseExe.Click += new System.EventHandler(this.btnBrowseExe_Click);
            //
            // btnAutoDetectExe
            //
            this.btnAutoDetectExe.BackColor = Color.FromArgb(75, 75, 78);
            this.btnAutoDetectExe.FlatAppearance.BorderSize = 0;
            this.btnAutoDetectExe.FlatStyle = FlatStyle.Flat;
            this.btnAutoDetectExe.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.btnAutoDetectExe.ForeColor = Color.White;
            this.btnAutoDetectExe.Location = new Point(705, 147);
            this.btnAutoDetectExe.Name = "btnAutoDetectExe";
            this.btnAutoDetectExe.Size = new Size(105, 28);
            this.btnAutoDetectExe.Text = "자동 탐지";
            this.btnAutoDetectExe.UseVisualStyleBackColor = false;
            this.btnAutoDetectExe.Click += new System.EventHandler(this.btnAutoDetectExe_Click);
            //
            // lblArgsTitle
            //
            this.lblArgsTitle.AutoSize = true;
            this.lblArgsTitle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            this.lblArgsTitle.ForeColor = Color.Gainsboro;
            this.lblArgsTitle.Location = new Point(22, 190);
            this.lblArgsTitle.Name = "lblArgsTitle";
            this.lblArgsTitle.Size = new Size(90, 17);
            this.lblArgsTitle.Text = "직접 실행 인수";
            //
            // txtLaunchArguments
            //
            this.txtLaunchArguments.BackColor = Color.FromArgb(35, 35, 38);
            this.txtLaunchArguments.BorderStyle = BorderStyle.FixedSingle;
            this.txtLaunchArguments.Font = new Font("Consolas", 9F);
            this.txtLaunchArguments.ForeColor = Color.Gainsboro;
            this.txtLaunchArguments.Location = new Point(120, 187);
            this.txtLaunchArguments.Name = "txtLaunchArguments";
            this.txtLaunchArguments.Size = new Size(690, 22);
            //
            // btnLaunchFirst
            //
            this.btnLaunchFirst.BackColor = Color.FromArgb(0, 122, 204);
            this.btnLaunchFirst.FlatAppearance.BorderSize = 0;
            this.btnLaunchFirst.FlatStyle = FlatStyle.Flat;
            this.btnLaunchFirst.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnLaunchFirst.ForeColor = Color.White;
            this.btnLaunchFirst.Location = new Point(25, 228);
            this.btnLaunchFirst.Name = "btnLaunchFirst";
            this.btnLaunchFirst.Size = new Size(190, 46);
            this.btnLaunchFirst.Text = "1. 첫 Roblox 실행";
            this.btnLaunchFirst.UseVisualStyleBackColor = false;
            this.btnLaunchFirst.Click += new System.EventHandler(this.btnLaunchFirst_Click);
            //
            // btnSelectWindow
            //
            this.btnSelectWindow.BackColor = Color.FromArgb(104, 73, 163);
            this.btnSelectWindow.FlatAppearance.BorderSize = 0;
            this.btnSelectWindow.FlatStyle = FlatStyle.Flat;
            this.btnSelectWindow.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnSelectWindow.ForeColor = Color.White;
            this.btnSelectWindow.Location = new Point(225, 228);
            this.btnSelectWindow.Name = "btnSelectWindow";
            this.btnSelectWindow.Size = new Size(220, 46);
            this.btnSelectWindow.Text = "2. 대상 창 찾기";
            this.btnSelectWindow.UseVisualStyleBackColor = false;
            this.btnSelectWindow.Click += new System.EventHandler(this.btnSelectWindow_Click);
            //
            // btnLaunchSecond
            //
            this.btnLaunchSecond.BackColor = Color.FromArgb(34, 139, 94);
            this.btnLaunchSecond.Enabled = false;
            this.btnLaunchSecond.FlatAppearance.BorderSize = 0;
            this.btnLaunchSecond.FlatStyle = FlatStyle.Flat;
            this.btnLaunchSecond.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnLaunchSecond.ForeColor = Color.White;
            this.btnLaunchSecond.Location = new Point(455, 228);
            this.btnLaunchSecond.Name = "btnLaunchSecond";
            this.btnLaunchSecond.Size = new Size(170, 46);
            this.btnLaunchSecond.Text = "남은 Roblox 다시 실행";
            this.btnLaunchSecond.UseVisualStyleBackColor = false;
            this.btnLaunchSecond.Click += new System.EventHandler(this.btnLaunchSecond_Click);
            //
            // btnKillRoblox
            //
            this.btnKillRoblox.BackColor = Color.FromArgb(165, 55, 55);
            this.btnKillRoblox.FlatAppearance.BorderSize = 0;
            this.btnKillRoblox.FlatStyle = FlatStyle.Flat;
            this.btnKillRoblox.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnKillRoblox.ForeColor = Color.White;
            this.btnKillRoblox.Location = new Point(635, 228);
            this.btnKillRoblox.Name = "btnKillRoblox";
            this.btnKillRoblox.Size = new Size(175, 46);
            this.btnKillRoblox.Text = "Roblox 모두 종료";
            this.btnKillRoblox.UseVisualStyleBackColor = false;
            this.btnKillRoblox.Click += new System.EventHandler(this.btnKillRoblox_Click);
            //
            // lblStatusText
            //
            this.lblStatusText.AutoSize = true;
            this.lblStatusText.Font = new Font("Segoe UI", 10F);
            this.lblStatusText.ForeColor = Color.Gainsboro;
            this.lblStatusText.Location = new Point(22, 294);
            this.lblStatusText.Name = "lblStatusText";
            this.lblStatusText.Size = new Size(74, 19);
            this.lblStatusText.Text = "현재 상태:";
            //
            // lblStatus
            //
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            this.lblStatus.ForeColor = Color.Gray;
            this.lblStatus.Location = new Point(102, 294);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new Size(50, 19);
            this.lblStatus.Text = "대기 중";
            //
            // progressBar
            //
            this.progressBar.Location = new Point(25, 321);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new Size(785, 10);
            //
            // lblTargetTitle
            //
            this.lblTargetTitle.AutoSize = true;
            this.lblTargetTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            this.lblTargetTitle.ForeColor = Color.Gainsboro;
            this.lblTargetTitle.Location = new Point(22, 350);
            this.lblTargetTitle.Name = "lblTargetTitle";
            this.lblTargetTitle.Size = new Size(91, 19);
            this.lblTargetTitle.Text = "선택한 대상";
            //
            // txtTargetInfo
            //
            this.txtTargetInfo.BackColor = Color.FromArgb(35, 35, 38);
            this.txtTargetInfo.BorderStyle = BorderStyle.FixedSingle;
            this.txtTargetInfo.Font = new Font("Consolas", 9F);
            this.txtTargetInfo.ForeColor = Color.Gainsboro;
            this.txtTargetInfo.Location = new Point(25, 375);
            this.txtTargetInfo.Multiline = true;
            this.txtTargetInfo.Name = "txtTargetInfo";
            this.txtTargetInfo.ReadOnly = true;
            this.txtTargetInfo.ScrollBars = ScrollBars.Vertical;
            this.txtTargetInfo.Size = new Size(785, 130);
            //
            // lblLogTitle
            //
            this.lblLogTitle.AutoSize = true;
            this.lblLogTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            this.lblLogTitle.ForeColor = Color.Gainsboro;
            this.lblLogTitle.Location = new Point(22, 525);
            this.lblLogTitle.Name = "lblLogTitle";
            this.lblLogTitle.Size = new Size(67, 19);
            this.lblLogTitle.Text = "진행 로그";
            //
            // txtLog
            //
            this.txtLog.BackColor = Color.FromArgb(22, 22, 24);
            this.txtLog.BorderStyle = BorderStyle.FixedSingle;
            this.txtLog.Font = new Font("Consolas", 9F);
            this.txtLog.ForeColor = Color.Gainsboro;
            this.txtLog.Location = new Point(25, 550);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = ScrollBars.Vertical;
            this.txtLog.Size = new Size(785, 235);
            //
            // MainForm
            //
            this.AutoScaleDimensions = new SizeF(7F, 12F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.ClientSize = new Size(840, 810);
            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.lblLogTitle);
            this.Controls.Add(this.txtTargetInfo);
            this.Controls.Add(this.lblTargetTitle);
            this.Controls.Add(this.progressBar);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.lblStatusText);
            this.Controls.Add(this.btnKillRoblox);
            this.Controls.Add(this.btnLaunchSecond);
            this.Controls.Add(this.btnSelectWindow);
            this.Controls.Add(this.btnLaunchFirst);
            this.Controls.Add(this.txtLaunchArguments);
            this.Controls.Add(this.lblArgsTitle);
            this.Controls.Add(this.btnAutoDetectExe);
            this.Controls.Add(this.btnBrowseExe);
            this.Controls.Add(this.txtExePath);
            this.Controls.Add(this.lblExeTitle);
            this.Controls.Add(this.lblDescription);
            this.Controls.Add(this.headerPanel);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Roblox Multi Instance Auto Launcher";
            this.headerPanel.ResumeLayout(false);
            this.headerPanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
