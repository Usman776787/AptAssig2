using System;
using System.Drawing;
using System.Windows.Forms;

namespace snake1
{
    // ================= DOUBLE BUFFERED PANEL (BLUR FIX) =================
    internal class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
            this.UpdateStyles();
        }
    }

    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlHeader;
        private DoubleBufferedPanel pnlMain; // 🔥 BLUR FIX HERE
        private Panel pnlRight;

        private Label lblTitle;
        private Label lblScore;
        private Label lblHighScore;
        private Label lblLevel;
        private Label lblFoodType;

        private ProgressBar pbLevelProgress;

        private Button btnStart;
        private Button btnPause;
        private Button btnSettings;
        private Button btnSoundToggle;

        private System.Windows.Forms.Timer tmrMain;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tmrMain = new System.Windows.Forms.Timer(components);
            tmrMain.Tick += tmrMain_Tick;

            // ================= FORM =================
            this.Text = "Snake Game";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(920, 560);
            this.BackColor = Color.FromArgb(18, 18, 18);
            this.Font = new Font("Segoe UI", 9F);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // ================= HEADER =================
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.FromArgb(25, 25, 25)
            };

            lblTitle = new Label
            {
                Text = "🐍  S N A K E   G A M E",
                ForeColor = Color.LimeGreen,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            pnlHeader.Controls.Add(lblTitle);

            // ================= GAME PANEL (BLUR FIXED) =================
            pnlMain = new DoubleBufferedPanel
            {
                Location = new Point(20, 90),
                Size = new Size(420, 420),
                BackColor = Color.FromArgb(18, 18, 18),
                BorderStyle = BorderStyle.FixedSingle,
                TabStop = true
            };
            pnlMain.Paint += pnlMain_Paint;

            // ================= RIGHT PANEL =================
            pnlRight = new Panel
            {
                Location = new Point(470, 90),
                Size = new Size(420, 420),
                BackColor = Color.FromArgb(25, 25, 25),
                BorderStyle = BorderStyle.FixedSingle
            };

            // ================= LABELS =================
            lblScore = CreateLabel("Score: 0", 20);
            lblHighScore = CreateLabel("High Score: 0", 60);
            lblLevel = CreateLabel("Level: 1", 100);
            lblFoodType = CreateLabel("Food: Normal", 140);

            // ================= PROGRESS BAR =================
            pbLevelProgress = new ProgressBar
            {
                Location = new Point(30, 175),
                Size = new Size(360, 18),
                Style = ProgressBarStyle.Continuous
            };

            // ================= BUTTONS =================
            btnStart = CreateButton("▶ Start / Restart", 220);
            btnStart.Click += btnStart_Click;

            btnPause = CreateButton("⏸ Pause", 270);
            btnPause.Click += btnPause_Click;

            btnSettings = CreateButton("⚙ Settings", 320);
            btnSettings.Click += btnSettings_Click;

            btnSoundToggle = CreateButton("🔊 Sound: On (S)", 370);
            btnSoundToggle.BackColor = Color.FromArgb(80, 180, 210);
            btnSoundToggle.Click += btnSoundToggle_Click;

            pnlRight.Controls.AddRange(new Control[]
            {
                lblScore, lblHighScore, lblLevel, lblFoodType,
                pbLevelProgress,
                btnStart, btnPause, btnSettings, btnSoundToggle
            });

            // ================= ADD CONTROLS =================
            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlMain);
            this.Controls.Add(pnlRight);
        }

        // ================= UI HELPERS =================
        private Label CreateLabel(string text, int top)
        {
            return new Label
            {
                Text = text,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(30, top),
                Size = new Size(360, 28)
            };
        }

        private Button CreateButton(string text, int top)
        {
            return new Button
            {
                Text = text,
                Location = new Point(30, top),
                Size = new Size(360, 40),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White
            };
        }
    }
}
