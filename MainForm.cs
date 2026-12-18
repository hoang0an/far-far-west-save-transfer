using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FarFarWestSaveTransfer
{
    public class MainForm : Form
    {
        private TextBox txtSourceFile;
        private Button btnBrowseSource;
        private TextBox txtSourceId;
        private Button btnCheckSource;
        private Label lblSourceStatus;

        private TextBox txtTargetId;
        private Button btnDetectTarget;
        private RadioButton rbInstallLocal;
        private CheckBox chkBackupClean;
        private RadioButton rbExportCustom;
        private TextBox txtExportDir;
        private Button btnBrowseExport;

        private Button btnConvert;
        private Button btnOpenSaveDir;
        private TextBox txtLog;
        private ContextMenuStrip detectMenu;

        public MainForm()
        {
            InitializeUi();
            TryAutoPopulateDefaults();
        }

        private void InitializeUi()
        {
            Panel header = new Panel();
            GroupBox grpSource = new GroupBox();
            GroupBox grpTarget = new GroupBox();

            header.SuspendLayout();
            grpSource.SuspendLayout();
            grpTarget.SuspendLayout();
            this.SuspendLayout();

            this.Text = "Far Far West - Chuyển Save Đổi Tài Khoản";
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.AllowDrop = true;

            this.DragEnter += delegate(object sender, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                }
            };
            this.DragDrop += delegate(object sender, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        SetSourceFile(files[0]);
                    }
                }
            };

            // Header panel
            header.Dock = DockStyle.Top;
            header.Height = 72;
            header.BackColor = Color.FromArgb(30, 41, 59);
            this.Controls.Add(header);

            Label lblTitle = new Label();
            lblTitle.Text = "Far Far West — Chuyển Save Đổi Tài Khoản";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 11);
            header.Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "Giải mã & mã hóa lại file save theo SteamID mới (giữ nguyên tiến trình && checksum FFWT)";
            lblSubtitle.ForeColor = Color.FromArgb(203, 213, 225);
            lblSubtitle.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(17, 40);
            header.Controls.Add(lblSubtitle);

            // Group 1: Source Save
            grpSource.Text = "1. File save nguồn (tài khoản cũ — có thể kéo thả file vào cửa sổ)";
            grpSource.Location = new Point(16, 84);
            grpSource.Size = new Size(668, 146);
            this.Controls.Add(grpSource);

            Label lblSrcFile = new Label();
            lblSrcFile.Text = "File save nguồn:";
            lblSrcFile.AutoSize = true;
            lblSrcFile.Location = new Point(14, 30);
            grpSource.Controls.Add(lblSrcFile);

            txtSourceFile = new TextBox();
            txtSourceFile.Location = new Point(134, 27);
            txtSourceFile.Size = new Size(404, 24);
            grpSource.Controls.Add(txtSourceFile);

            btnBrowseSource = new Button();
            btnBrowseSource.Text = "Chọn file...";
            btnBrowseSource.Location = new Point(546, 25);
            btnBrowseSource.Size = new Size(108, 28);
            btnBrowseSource.Click += delegate(object sender, EventArgs e) { BrowseSourceFile(); };
            grpSource.Controls.Add(btnBrowseSource);

            Label lblSrcId = new Label();
            lblSrcId.Text = "SteamID nguồn:";
            lblSrcId.AutoSize = true;
            lblSrcId.Location = new Point(14, 68);
            grpSource.Controls.Add(lblSrcId);

            txtSourceId = new TextBox();
            txtSourceId.Location = new Point(134, 65);
            txtSourceId.Size = new Size(268, 24);
            grpSource.Controls.Add(txtSourceId);

            btnCheckSource = new Button();
            btnCheckSource.Text = "Kiểm tra file";
            btnCheckSource.Location = new Point(410, 63);
            btnCheckSource.Size = new Size(128, 28);
            btnCheckSource.Click += delegate(object sender, EventArgs e) { InspectCurrentSource(true); };
            grpSource.Controls.Add(btnCheckSource);

            lblSourceStatus = new Label();
            lblSourceStatus.AutoSize = false;
            lblSourceStatus.Text = "Chọn file .save hoặc .save.bak để kiểm tra.";
            lblSourceStatus.ForeColor = Color.FromArgb(100, 116, 139);
            lblSourceStatus.Location = new Point(134, 100);
            lblSourceStatus.Size = new Size(520, 38);
            grpSource.Controls.Add(lblSourceStatus);

            // Group 2: Target Account
            grpTarget.Text = "2. Tài khoản đích (tài khoản mới sẽ dùng file save này)";
            grpTarget.Location = new Point(16, 240);
            grpTarget.Size = new Size(668, 188);
            this.Controls.Add(grpTarget);

            Label lblDstId = new Label();
            lblDstId.Text = "SteamID đích:";
            lblDstId.AutoSize = true;
            lblDstId.Location = new Point(14, 30);
            grpTarget.Controls.Add(lblDstId);

            txtTargetId = new TextBox();
            txtTargetId.Location = new Point(134, 27);
            txtTargetId.Size = new Size(268, 24);
            grpTarget.Controls.Add(txtTargetId);

            btnDetectTarget = new Button();
            btnDetectTarget.Text = "Tự nhận từ máy này";
            btnDetectTarget.Location = new Point(410, 25);
            btnDetectTarget.Size = new Size(184, 28);
            btnDetectTarget.Click += delegate(object sender, EventArgs e) { DetectTargetSteamId(); };
            grpTarget.Controls.Add(btnDetectTarget);

            rbInstallLocal = new RadioButton();
            rbInstallLocal.Text = "Cài trực tiếp vào thư mục SaveGames của máy này";
            rbInstallLocal.AutoSize = true;
            rbInstallLocal.Location = new Point(16, 66);
            rbInstallLocal.Checked = true;
            rbInstallLocal.CheckedChanged += delegate(object sender, EventArgs e) { UpdateDestinationModeUi(); };
            grpTarget.Controls.Add(rbInstallLocal);

            chkBackupClean = new CheckBox();
            chkBackupClean.Text = "Tự động sao lưu SaveGames cũ && dọn file backup lệch SteamID";
            chkBackupClean.AutoSize = true;
            chkBackupClean.Location = new Point(38, 96);
            chkBackupClean.Checked = true;
            grpTarget.Controls.Add(chkBackupClean);

            rbExportCustom = new RadioButton();
            rbExportCustom.Text = "Xuất ra thư mục khác (để gửi file cho người khác)";
            rbExportCustom.AutoSize = true;
            rbExportCustom.Location = new Point(16, 126);
            rbExportCustom.CheckedChanged += delegate(object sender, EventArgs e) { UpdateDestinationModeUi(); };
            grpTarget.Controls.Add(rbExportCustom);

            txtExportDir = new TextBox();
            txtExportDir.Location = new Point(38, 154);
            txtExportDir.Size = new Size(478, 24);
            txtExportDir.Text = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            grpTarget.Controls.Add(txtExportDir);

            btnBrowseExport = new Button();
            btnBrowseExport.Text = "Chọn thư mục...";
            btnBrowseExport.Location = new Point(524, 152);
            btnBrowseExport.Size = new Size(130, 28);
            btnBrowseExport.Click += delegate(object sender, EventArgs e) { BrowseExportFolder(); };
            grpTarget.Controls.Add(btnBrowseExport);

            // Action buttons
            btnConvert = new Button();
            btnConvert.Text = "Chuyển đổi file Save";
            btnConvert.Location = new Point(16, 440);
            btnConvert.Size = new Size(436, 40);
            btnConvert.BackColor = Color.FromArgb(37, 99, 235);
            btnConvert.ForeColor = Color.White;
            btnConvert.FlatStyle = FlatStyle.Flat;
            btnConvert.FlatAppearance.BorderSize = 0;
            btnConvert.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnConvert.Cursor = Cursors.Hand;
            btnConvert.Click += delegate(object sender, EventArgs e) { RunConvert(); };
            this.Controls.Add(btnConvert);

            btnOpenSaveDir = new Button();
            btnOpenSaveDir.Text = "Mở thư mục SaveGames";
            btnOpenSaveDir.Location = new Point(464, 440);
            btnOpenSaveDir.Size = new Size(220, 40);
            btnOpenSaveDir.Click += delegate(object sender, EventArgs e) { OpenSaveGamesFolder(); };
            this.Controls.Add(btnOpenSaveDir);

            // Log box
            txtLog = new TextBox();
            txtLog.Location = new Point(16, 492);
            txtLog.Size = new Size(668, 130);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.Font = new Font("Consolas", 9f, FontStyle.Regular);
            this.Controls.Add(txtLog);

            detectMenu = new ContextMenuStrip();

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(700, 636);

            header.ResumeLayout(false);
            header.PerformLayout();
            grpSource.ResumeLayout(false);
            grpSource.PerformLayout();
            grpTarget.ResumeLayout(false);
            grpTarget.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

            UpdateDestinationModeUi();
            AppendLog("Lưu ý: Hãy tắt game và tắt Steam Cloud của Far Far West trước khi mở lại game để tránh bị ghi đè.");
        }

        private void TryAutoPopulateDefaults()
        {
            string saveDir = SaveCrypto.GetDefaultSaveDir();
            if (!Directory.Exists(saveDir))
            {
                return;
            }

            List<DetectedAccount> detected = SaveCrypto.DetectLocalSteamIds(saveDir);
            if (detected.Count > 0)
            {
                txtTargetId.Text = detected[0].SteamId;
                AppendLog(string.Format("Đã phát hiện tài khoản hiện tại trên máy: {0}", detected[0].ToString()));
            }
        }

        private void UpdateDestinationModeUi()
        {
            bool isLocal = rbInstallLocal.Checked;
            chkBackupClean.Enabled = isLocal;
            txtExportDir.Enabled = !isLocal;
            btnBrowseExport.Enabled = !isLocal;
        }

        private void AppendLog(string message)
        {
            string line = string.Format("[{0}] {1}", DateTime.Now.ToString("HH:mm:ss"), message);
            if (txtLog.TextLength > 0)
            {
                txtLog.AppendText(Environment.NewLine);
            }
            txtLog.AppendText(line);
        }

        private void SetSourceFile(string path)
        {
            txtSourceFile.Text = path;
            string autoId = SaveCrypto.TryExtractSteamIdFromFilename(path);
            if (!string.IsNullOrEmpty(autoId))
            {
                txtSourceId.Text = autoId;
            }
            if (!string.IsNullOrEmpty(txtSourceId.Text.Trim()))
            {
                InspectCurrentSource(false);
            }
            else
            {
                lblSourceStatus.ForeColor = Color.FromArgb(180, 83, 9);
                lblSourceStatus.Text = "Tên file không chứa SteamID. Hãy nhập SteamID nguồn (acc cũ) rồi bấm Kiểm tra file.";
            }
        }

        private void BrowseSourceFile()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Chọn file save Far Far West cần chuyển";
                dlg.Filter = "Far Far West Save (*.save;*.bak;*.sav)|*.save;*.bak;*.sav|Tất cả (*.*)|*.*";
                string defaultDir = SaveCrypto.GetDefaultSaveDir();
                if (Directory.Exists(defaultDir))
                {
                    dlg.InitialDirectory = defaultDir;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    SetSourceFile(dlg.FileName);
                }
            }
        }

        private bool InspectCurrentSource(bool logResult)
        {
            string filePath = txtSourceFile.Text.Trim();
            string srcId = txtSourceId.Text.Trim();

            SaveInspectResult res = SaveCrypto.InspectSave(filePath, srcId);
            if (res.IsValid)
            {
                uint ffwtType = res.FfwtVersion & 0xFFFFu;
                lblSourceStatus.ForeColor = Color.FromArgb(21, 128, 61);
                lblSourceStatus.Text = string.Format(
                    "✓ Hợp lệ (FFWT v{0}, {1} bytes, CRC32={2:X8}). Sẵn sàng chuyển đổi.",
                    ffwtType, res.FileSize, res.Crc32);
                if (logResult)
                {
                    AppendLog(string.Format("Kiểm tra OK: {0} (SteamID nguồn {1}, CRC32={2:X8})",
                        Path.GetFileName(filePath), srcId, res.Crc32));
                }
                return true;
            }
            else
            {
                lblSourceStatus.ForeColor = Color.FromArgb(185, 28, 28);
                lblSourceStatus.Text = "✗ " + res.ErrorMessage;
                if (logResult)
                {
                    AppendLog("Kiểm tra thất bại: " + res.ErrorMessage);
                }
                return false;
            }
        }

        private void DetectTargetSteamId()
        {
            string saveDir = SaveCrypto.GetDefaultSaveDir();
            List<DetectedAccount> accounts = SaveCrypto.DetectLocalSteamIds(saveDir);

            if (accounts.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "Không tìm thấy file steam_autocloud.vdf hay *.save trong:\n" + saveDir +
                    "\n\nHãy mở game bằng tài khoản mới một lần tới menu chính rồi thoát game, hoặc nhập tay SteamID đích.",
                    "Không tìm thấy SteamID",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (accounts.Count == 1)
            {
                txtTargetId.Text = accounts[0].SteamId;
                AppendLog("Đã nhận SteamID đích: " + accounts[0].ToString());
                return;
            }

            detectMenu.Items.Clear();
            for (int i = 0; i < accounts.Count; i++)
            {
                DetectedAccount acc = accounts[i];
                ToolStripMenuItem item = new ToolStripMenuItem(acc.ToString());
                item.Tag = acc;
                item.Click += delegate(object s, EventArgs ev)
                {
                    ToolStripMenuItem clicked = (ToolStripMenuItem)s;
                    DetectedAccount picked = (DetectedAccount)clicked.Tag;
                    txtTargetId.Text = picked.SteamId;
                    AppendLog("Đã chọn SteamID đích: " + picked.ToString());
                };
                detectMenu.Items.Add(item);
            }
            detectMenu.Show(btnDetectTarget, new Point(0, btnDetectTarget.Height));
        }

        private void BrowseExportFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Chọn thư mục lưu file <SteamID_đích>.save";
                if (!string.IsNullOrEmpty(txtExportDir.Text.Trim()) && Directory.Exists(txtExportDir.Text.Trim()))
                {
                    dlg.SelectedPath = txtExportDir.Text.Trim();
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtExportDir.Text = dlg.SelectedPath;
                }
            }
        }

        private void OpenSaveGamesFolder()
        {
            string saveDir = SaveCrypto.GetDefaultSaveDir();
            if (!Directory.Exists(saveDir))
            {
                MessageBox.Show(
                    this,
                    "Thư mục SaveGames chưa tồn tại trên máy này:\n" + saveDir,
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            Process.Start("explorer.exe", saveDir);
        }

        private void RunConvert()
        {
            string srcFile = txtSourceFile.Text.Trim();
            string srcId = txtSourceId.Text.Trim();
            string dstId = txtTargetId.Text.Trim();

            if (!InspectCurrentSource(false))
            {
                MessageBox.Show(this, lblSourceStatus.Text, "File nguồn chưa hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!SaveCrypto.ValidateSteamId(dstId))
            {
                MessageBox.Show(this, "SteamID đích phải là dãy số (5–20 chữ số).", "SteamID đích không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTargetId.Focus();
                return;
            }

            if (string.Equals(srcId, dstId, StringComparison.Ordinal))
            {
                DialogResult confirmSame = MessageBox.Show(
                    this,
                    "SteamID nguồn và SteamID đích đang giống hệt nhau (" + dstId + ").\nBạn vẫn muốn tiếp tục xuất/mã hóa lại?",
                    "Trùng SteamID",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (confirmSame != DialogResult.Yes)
                {
                    return;
                }
            }

            bool installLocal = rbInstallLocal.Checked;
            if (installLocal && SaveCrypto.IsGameRunning())
            {
                MessageBox.Show(
                    this,
                    "Game Far Far West đang chạy! Hãy thoát hẳn game rồi bấm Chuyển đổi lại để tránh game ghi đè file.",
                    "Game đang mở",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string targetDir;
            bool writeBak;
            bool backupAndClean;

            if (installLocal)
            {
                targetDir = SaveCrypto.GetDefaultSaveDir();
                writeBak = true;
                backupAndClean = chkBackupClean.Checked;
            }
            else
            {
                targetDir = txtExportDir.Text.Trim();
                if (string.IsNullOrEmpty(targetDir))
                {
                    MessageBox.Show(this, "Hãy chọn thư mục xuất file.", "Thiếu thư mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                writeBak = false;
                backupAndClean = false;
            }

            string outputPath = Path.Combine(targetDir, dstId + ".save");

            try
            {
                TransferResult tr = SaveCrypto.TransferToFile(
                    srcFile,
                    srcId,
                    dstId,
                    outputPath,
                    writeBak,
                    backupAndClean);

                AppendLog(string.Format("THÀNH CÔNG: Đã tạo {0} ({1} bytes)", tr.OutputPath, tr.OutputSize));
                if (!string.IsNullOrEmpty(tr.BackupFolder))
                {
                    AppendLog("Đã sao lưu thư mục cũ tại: " + tr.BackupFolder);
                }
                if (tr.CleanedFiles.Count > 0)
                {
                    AppendLog("Đã dọn các file lệch SteamID: " + string.Join(", ", tr.CleanedFiles.ToArray()));
                }

                string msg = "Chuyển đổi file save thành công!\n\nFile mới:\n" + tr.OutputPath;
                if (!string.IsNullOrEmpty(tr.BackupFolder))
                {
                    msg += "\n\nThư mục sao lưu cũ:\n" + tr.BackupFolder;
                }
                msg += "\n\nNhớ tắt Steam Cloud cho Far Far West trước khi mở lại game nhé!";

                MessageBox.Show(this, msg, "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("LỖI: " + ex.Message);
                MessageBox.Show(this, "Không thể chuyển đổi file save:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
