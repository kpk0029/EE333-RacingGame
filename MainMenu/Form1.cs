using RacingGame.Controller;
using RacingGame.Controller.WinForms;
using RacingGame.Model;

namespace MainMenu
{
    // Main menu window.
    public partial class Form1 : Form
    {
        private const string ControlsText =
            "W            accelerate\n" +
            "S            brake, then reverse\n" +
            "A / D      steer left / right\n" +
            "Esc         pause and resume\n" +
            "R            start the level again\n" +
            "M           back to this menu\n" +
            "Enter      next level, or try again\n" +
            "G            show where the walls are\n\n" +
            "Finish every lap before the time runs out.\n" +
            "Finishing a level unlocks the next one.";

        // Use only IGameController here; do not reach past it into the game.
        private readonly WinFormsTimerTickSource tickSource;
        private readonly IGameController game;
        private readonly Button[] levelButtons;

        public Form1()
        {
            InitializeComponent();
            this.Text = "Racing Game";

            // Track files and saved progress load here. The timer belongs to the form;
            // the controller starts and stops it.
            tickSource = new WinFormsTimerTickSource();
            game = new GameController(tickSource);

            levelButtons = new Button[] { button1, button2, button3, button4, button5 };
            foreach (Button button in levelButtons)
            {
                button.UseMnemonic = false; // a level name may hold an & and should show it
            }

            game.ErrorOccurred += OnGameError;
            this.FormClosed += (s, e) =>
            {
                game.Dispose();
                tickSource.Dispose();
            };

            RefreshLevelButtons();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            StartLevel(1);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            StartLevel(2);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            StartLevel(3);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            StartLevel(4);
        }

        private void button5_Click(object sender, EventArgs e)
        {
            StartLevel(5);
        }

        private void buttonControls_Click(object sender, EventArgs e)
        {
            // Controls is a game state, so tell the controller before showing the box.
            game.ShowControls();
            MessageBox.Show(this, ControlsText, "Controls", MessageBoxButtons.OK, MessageBoxIcon.Information);
            game.ReturnToMenu();
        }

        private void StartLevel(int levelNumber)
        {
            // Build the race window first, so it is ready for the level start.
            RaceForm race = new RaceForm(game);
            game.StartLevel(levelNumber);

            if (game.State == GameState.MainMenu)
            {
                // Locked or bad track: the controller already reported why through ErrorOccurred.
                race.Dispose();
                return;
            }

            this.Hide();

            // Reopen the menu when the race window closes.
            race.FormClosed += (s, args) =>
            {
                RefreshLevelButtons();
                this.Show();

                // Clear focus so an Enter still held from the race does not click a button.
                this.ActiveControl = null;
            };
            race.Show();
        }

        // Level name and status on each button.
        private void RefreshLevelButtons()
        {
            IReadOnlyList<LevelInfo> levels = game.Levels;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (i >= levels.Count)
                {
                    levelButtons[i].Visible = false;
                    continue;
                }

                LevelInfo level = levels[i];
                string status;
                if (!level.IsAvailable)
                {
                    status = "Track file problem";
                }
                else if (!level.IsUnlocked)
                {
                    status = "Locked";
                }
                else if (level.BestTimeSeconds is double best)
                {
                    status = $"Best {best:0.00} s";
                }
                else
                {
                    status = "Not finished yet";
                }

                levelButtons[i].Text = level.Name + Environment.NewLine + status;
            }
        }

        // Controller warnings and errors: locked level, bad track file, failed save.
        // Game pauses while the box is open.
        private void OnGameError(object? sender, ControllerErrorEventArgs e)
        {
            MessageBoxIcon icon = MessageBoxIcon.Warning;
            if (e.Severity == ErrorSeverity.Error)
            {
                icon = MessageBoxIcon.Error;
            }

            MessageBox.Show(e.Message, "Racing Game", MessageBoxButtons.OK, icon);
        }
    }
}
