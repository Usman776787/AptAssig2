using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace snake1
{
    public partial class Form1 : Form
    {
        // ------------------------------
        // Game state & configuration
        // ------------------------------
        private List<Point> snake = new List<Point>();
        private Point food = Point.Empty;
        private Random rand = new Random();

        private enum FoodType { Normal, Bonus, Slow }
        private FoodType currentFoodType = FoodType.Normal;

        private readonly int tileSize = 20;      // size of one cell in pixels
        private string direction = "right";

        private int score = 0;
        private int highScore = 0;

        private bool isPaused = false;
        private bool gameStarted = false;
        private bool gameOver = false;

        private int gameSpeed = 150; // interval ms
        private const int minSpeed = 50;
        private const int maxSpeed = 350;

        // Colors
        private Color snakeColor = Color.LimeGreen;
        private Color headColor = Color.FromArgb(0, 200, 0);
        private Color bgColor = Color.FromArgb(18, 18, 18);
        private Color gridColor = Color.FromArgb(40, 40, 40);

        // Sound
        private SoundPlayer eatSound;
        private SoundPlayer gameOverSound;
        private bool soundOn = true;

        // Persistence
        private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnakeGame");
        private readonly string hsFile;

        // Leveling
        private int level = 1;
        private const int pointsPerLevel = 50; // progress to next level

        public Form1()
        {
            InitializeComponent();

            // ensure data dir exists
            hsFile = Path.Combine(dataDir, "highscore.txt");
            try { Directory.CreateDirectory(dataDir); }
            catch { /* ignore */ }

            // load high score
            LoadHighScore();

            // safe sound loading
            try { eatSound = new SoundPlayer(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "eat.wav")); } catch { eatSound = null; }
            try { gameOverSound = new SoundPlayer(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gameover.wav")); } catch { gameOverSound = null; }

            // form settings
            KeyPreview = true;
            this.DoubleBuffered = true;

            // ensure panel size is multiple of tileSize for integer grid
            pnlMain.Width = (pnlMain.Width / tileSize) * tileSize;
            pnlMain.Height = (pnlMain.Height / tileSize) * tileSize;

            tmrMain.Interval = gameSpeed;
            pnlMain.TabStop = true;

            UpdateStatusUI();
            DrawInitialMessage();
        }

        // -------------------------
        // Start / Restart
        // -------------------------
        private void btnStart_Click(object sender, EventArgs e)
        {
            StartGame();
        }

        private void StartGame()
        {
            snake.Clear();

            int cols = pnlMain.Width / tileSize;
            int rows = pnlMain.Height / tileSize;

            Point head = new Point(cols / 2, rows / 2);
            snake.Add(head);
            snake.Add(new Point(head.X - 1, head.Y));
            snake.Add(new Point(head.X - 2, head.Y));

            direction = "right";
            score = 0;
            level = 1;
            gameSpeed = 150;
            gameOver = false;
            gameStarted = true;
            isPaused = false;

            lblScore.Text = "Score: 0";
            lblHighScore.Text = "High Score: " + highScore;
            lblLevel.Text = "Level: 1";
            pbLevelProgress.Value = 0;
            currentFoodType = FoodType.Normal;

            GenerateFood();
            tmrMain.Interval = gameSpeed;
            tmrMain.Start();

            btnPause.Text = "Pause";
            pnlMain.Focus();
            pnlMain.Invalidate();
        }

        // -------------------------
        // Pause
        // -------------------------
        private void btnPause_Click(object sender, EventArgs e)
        {
            if (!gameStarted || gameOver) return;
            TogglePause();
        }

        private void TogglePause()
        {
            isPaused = !isPaused;
            if (isPaused)
            {
                tmrMain.Stop();
                btnPause.Text = "Resume";
            }
            else
            {
                tmrMain.Start();
                btnPause.Text = "Pause";
                pnlMain.Focus();
            }
            pnlMain.Invalidate();
        }

        // -------------------------
        // Timer tick (game loop)
        // -------------------------
        private void tmrMain_Tick(object sender, EventArgs e)
        {
            if (!gameStarted || isPaused || gameOver) return;
            MoveSnake();
        }

        private void MoveSnake()
        {
            Point head = snake[0];
            Point newHead = head;

            switch (direction)
            {
                case "up": newHead.Y--; break;
                case "down": newHead.Y++; break;
                case "left": newHead.X--; break;
                case "right": newHead.X++; break;
            }

            int cols = pnlMain.Width / tileSize;
            int rows = pnlMain.Height / tileSize;

            // Wall collision
            if (newHead.X < 0 || newHead.Y < 0 ||
                newHead.X >= cols || newHead.Y >= rows)
            {
                EndGame();
                return;
            }

            // Self collision
            if (snake.Contains(newHead))
            {
                EndGame();
                return;
            }

            snake.Insert(0, newHead);

            // eat?
            if (newHead == food)
            {
                HandleFoodEat();
            }
            else
            {
                snake.RemoveAt(snake.Count - 1);
            }

            pnlMain.Invalidate();
        }

        // -------------------------
        // Food
        // -------------------------
        private void GenerateFood()
        {
            int cols = pnlMain.Width / tileSize;
            int rows = pnlMain.Height / tileSize;

            while (true)
            {
                Point p = new Point(rand.Next(cols), rand.Next(rows));
                if (!snake.Contains(p))
                {
                    food = p;
                    break;
                }
            }

            // Random food type
            int f = rand.Next(100);
            if (f < 70) currentFoodType = FoodType.Normal;
            else if (f < 90) currentFoodType = FoodType.Bonus;
            else currentFoodType = FoodType.Slow;

            lblFoodType.Text = "Food: " + currentFoodType.ToString();
        }

        private void HandleFoodEat()
        {
            try { if (soundOn) eatSound?.Play(); } catch { }

            switch (currentFoodType)
            {
                case FoodType.Normal:
                    score += 10;
                    break;
                case FoodType.Bonus:
                    score += 30;
                    break;
                case FoodType.Slow:
                    score += 5;
                    // slow food: increase interval (slower)
                    gameSpeed = Math.Min(maxSpeed, gameSpeed + 25);
                    tmrMain.Interval = gameSpeed;
                    break;
            }

            // Level progress + speed-up on level up
            UpdateScoreAndLevel();

            lblScore.Text = "Score: " + score;
            UpdateStatusUI();

            // Spawn next
            GenerateFood();
        }

        private void UpdateScoreAndLevel()
        {
            int oldLevel = level;
            level = Math.Max(1, (score / pointsPerLevel) + 1); // each pointsPerLevel points => next level
            if (level > oldLevel)
            {
                // speed up slightly on level up
                gameSpeed = Math.Max(minSpeed, gameSpeed - 12);
                tmrMain.Interval = gameSpeed;
            }

            // update progress bar: progress toward next level (0..pointsPerLevel)
            int progress = score % pointsPerLevel;
            pbLevelProgress.Value = Math.Min(pbLevelProgress.Maximum, progress);
            lblLevel.Text = "Level: " + level;
        }

        // -------------------------
        // End game
        // -------------------------
        private void EndGame()
        {
            try { if (soundOn) gameOverSound?.Play(); } catch { }

            tmrMain.Stop();
            gameOver = true;

            if (score > highScore)
            {
                highScore = score;
                lblHighScore.Text = "High Score: " + highScore;
                SaveHighScore();
            }

            pnlMain.Invalidate();

            // friendly overlay + message box
            MessageBox.Show($"GAME OVER\nYour Score: {score}", "Snake", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // -------------------------
        // Drawing
        // -------------------------
        private void pnlMain_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(bgColor);

            DrawGrid(g);
            DrawFood(g);
            DrawSnake(g);
            DrawOverlay(g);
        }

        private void DrawGrid(Graphics g)
        {
            using Pen p = new Pen(gridColor);
            for (int x = 0; x <= pnlMain.Width; x += tileSize)
                g.DrawLine(p, x, 0, x, pnlMain.Height);
            for (int y = 0; y <= pnlMain.Height; y += tileSize)
                g.DrawLine(p, 0, y, pnlMain.Width, y);
        }

        private void DrawSnake(Graphics g)
        {
            for (int i = 0; i < snake.Count; i++)
            {
                Point p = snake[i];
                Rectangle r = new Rectangle(p.X * tileSize, p.Y * tileSize, tileSize, tileSize);

                if (i == 0)
                {
                    // head with gradient-like effect (simple)
                    using Brush b = new SolidBrush(headColor);
                    g.FillRectangle(b, r);
                    using Pen pen = new Pen(Color.Black, 1);
                    g.DrawRectangle(pen, r);
                }
                else
                {
                    using Brush b = new SolidBrush(snakeColor);
                    g.FillRectangle(b, r);
                    g.DrawRectangle(Pens.Black, r);
                }
            }
        }

        private void DrawFood(Graphics g)
        {
            Rectangle r = new Rectangle(food.X * tileSize + 2, food.Y * tileSize + 2, tileSize - 4, tileSize - 4);
            Brush brush = Brushes.Red;
            if (currentFoodType == FoodType.Bonus) brush = Brushes.Gold;
            else if (currentFoodType == FoodType.Slow) brush = Brushes.LightBlue;
            g.FillEllipse(brush, r);
            g.DrawEllipse(Pens.Black, r);
        }

        private void DrawOverlay(Graphics g)
        {
            if (!gameStarted)
            {
                DrawCenterText(g, "Press Start to Begin");
            }
            else if (isPaused)
            {
                DrawCenterText(g, "PAUSED");
            }
            else if (gameOver)
            {
                DrawCenterText(g, "GAME OVER\nPress Start to Restart");
            }
        }

        private void DrawCenterText(Graphics g, string text)
        {
            using Font f = new Font("Segoe UI", 18, FontStyle.Bold);
            using StringFormat sf = new StringFormat()
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(text, f, Brushes.White, pnlMain.ClientRectangle, sf);
        }

        // -------------------------
        // Keyboard input and shortcuts
        // -------------------------
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            // allow movement during gameplay
            if (key == Keys.P)
            {
                if (gameStarted && !gameOver) TogglePause();
                return true;
            }

            if (key == Keys.R)
            {
                StartGame();
                return true;
            }

            if (key == Keys.S)
            {
                // toggle sound
                ToggleSound();
                return true;
            }

            if (!gameStarted || isPaused || gameOver)
                return base.ProcessCmdKey(ref msg, key);

            if (key == Keys.Up && direction != "down") direction = "up";
            else if (key == Keys.Down && direction != "up") direction = "down";
            else if (key == Keys.Left && direction != "right") direction = "left";
            else if (key == Keys.Right && direction != "left") direction = "right";

            return true;
        }

        // -------------------------
        // Settings button (color pickers + speed preset)
        // -------------------------
        private void btnSettings_Click(object sender, EventArgs e)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Settings";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(380, 220);
                dlg.MinimizeBox = false;
                dlg.MaximizeBox = false;
                dlg.ShowInTaskbar = false;

                // snake color
                Label l1 = new Label() { Text = "Snake Color:", Left = 8, Top = 12, Width = 120 };
                Button b1 = new Button() { Text = "Choose", Left = 140, Top = 8, Width = 80 };
                b1.Click += (s, ea) =>
                {
                    using ColorDialog cd = new ColorDialog() { Color = snakeColor };
                    if (cd.ShowDialog() == DialogResult.OK) snakeColor = cd.Color;
                };

                // background color
                Label l2 = new Label() { Text = "Background Color:", Left = 8, Top = 50, Width = 120 };
                Button b2 = new Button() { Text = "Choose", Left = 140, Top = 46, Width = 80 };
                b2.Click += (s, ea) =>
                {
                    using ColorDialog cd = new ColorDialog() { Color = bgColor };
                    if (cd.ShowDialog() == DialogResult.OK) { bgColor = cd.Color; pnlMain.BackColor = bgColor; }
                };

                // Speed presets
                Label l3 = new Label() { Text = "Speed Preset:", Left = 8, Top = 90, Width = 120 };
                ComboBox cb = new ComboBox() { Left = 140, Top = 86, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
                cb.Items.AddRange(new string[] { "Slow", "Normal", "Fast" });
                cb.SelectedIndex = (gameSpeed >= 200) ? 0 : (gameSpeed <= 90 ? 2 : 1);

                // OK
                Button ok = new Button() { Text = "OK", Left = 140, Top = 140, Width = 80, DialogResult = DialogResult.OK };
                dlg.Controls.AddRange(new Control[] { l1, b1, l2, b2, l3, cb, ok });
                dlg.AcceptButton = ok;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    int idx = cb.SelectedIndex;
                    if (idx == 0) gameSpeed = 220;
                    else if (idx == 1) gameSpeed = 150;
                    else if (idx == 2) gameSpeed = 90;
                    tmrMain.Interval = gameSpeed;
                }
            }
        }

        // -------------------------
        // Sound toggle
        // -------------------------
        private void btnSoundToggle_Click(object sender, EventArgs e) => ToggleSound();

        private void ToggleSound()
        {
            soundOn = !soundOn;
            btnSoundToggle.Text = soundOn ? "Sound: On (S)" : "Sound: Off (S)";
            btnSoundToggle.BackColor = soundOn ? Color.FromArgb(80, 180, 210) : Color.FromArgb(80, 80, 80);
        }

        // -------------------------
        // Persistence - high score
        // -------------------------
        private void LoadHighScore()
        {
            try
            {
                if (File.Exists(hsFile))
                {
                    string s = File.ReadAllText(hsFile);
                    if (int.TryParse(s, out int val)) highScore = val;
                }
            }
            catch { highScore = 0; }
            lblHighScore.Text = "High Score: " + highScore;
        }

        private void SaveHighScore()
        {
            try
            {
                File.WriteAllText(hsFile, highScore.ToString());
            }
            catch { /* ignore */ }
        }

        // -------------------------
        // UI helpers
        // -------------------------
        private void UpdateStatusUI()
        {
            lblScore.Text = "Score: " + score;
            lblHighScore.Text = "High Score: " + highScore;
            lblLevel.Text = "Level: " + level;
            pbLevelProgress.Maximum = pointsPerLevel;
            pbLevelProgress.Value = Math.Min(pbLevelProgress.Maximum, score % pointsPerLevel);
            lblFoodType.Text = "Food: " + currentFoodType.ToString();
        }

        private void DrawInitialMessage()
        {
            pnlMain.Invalidate();
        }

        
    }

    // ----------------------------------------
    // Simple speed settings dialog helper (kept for compatibility)
    // ----------------------------------------
    public class SettingsSpeedForm : Form
    {
        private int selectedIndex = 1;

        // Shows a modal dialog with 3 options and returns 0 = Slow, 1 = Normal, 2 = Fast
        public int ShowDialogWithOptions()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Choose Speed";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(300, 140);
                dlg.MinimizeBox = false;
                dlg.MaximizeBox = false;
                dlg.ShowInTaskbar = false;

                Label lbl = new Label()
                {
                    Text = "Select game speed:",
                    AutoSize = false,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Dock = DockStyle.Top,
                    Height = 30,
                    Padding = new Padding(8, 8, 0, 0)
                };
                dlg.Controls.Add(lbl);

                RadioButton rbSlow = new RadioButton() { Text = "Slow (easier)", Tag = 0, Left = 20, Top = 40, Width = 200 };
                RadioButton rbNormal = new RadioButton() { Text = "Normal", Tag = 1, Left = 20, Top = 65, Width = 200, Checked = true };
                RadioButton rbFast = new RadioButton() { Text = "Fast (hard)", Tag = 2, Left = 20, Top = 90, Width = 200 };

                dlg.Controls.Add(rbSlow);
                dlg.Controls.Add(rbNormal);
                dlg.Controls.Add(rbFast);

                Button ok = new Button() { Text = "OK", DialogResult = DialogResult.OK, Width = 80, Left = 110, Top = 110 };
                dlg.Controls.Add(ok);
                dlg.AcceptButton = ok;

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    if (rbSlow.Checked) selectedIndex = 0;
                    else if (rbNormal.Checked) selectedIndex = 1;
                    else if (rbFast.Checked) selectedIndex = 2;
                }

                return selectedIndex;
            }
        }
    }
}
