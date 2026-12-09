using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using RacingGame.Controller;
using RacingGame.Controller.Tracks;
using RacingGame.Controller.WinForms;
using RacingGame.Model;

namespace MainMenu
{
    // Race window. Draws what the controller sends and passes keys back to it.
    public partial class RaceForm : Form
    {
        // Car on the track, in track pixels. Wall hits treat the car as a circle 8 pixels in
        // radius, so draw the picture about that wide.
        private const float CarLength = 26f;
        private const float CarWidth = 16f;

        // How long the red edge shows after a wall hit, in seconds of race time.
        private const double WallFlashSeconds = 0.3;

        private static readonly Brush GrassBrush = new SolidBrush(Color.FromArgb(46, 125, 50));
        private static readonly Brush RoadBrush = new SolidBrush(Color.FromArgb(72, 72, 78));
        private static readonly Brush CheckpointBrush = new SolidBrush(Color.FromArgb(36, 255, 255, 255));
        private static readonly Brush ShadeBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        private static readonly Color OutsideColor = Color.FromArgb(24, 24, 28);

        // car.png, cut down to the car itself and shrunk once. Null if the picture is missing,
        // and then the car is drawn as the red rectangle it used to be.
        private static Bitmap? carImage;
        private static bool carImageLoaded;

        private readonly IGameController game;
        private readonly Dictionary<string, Image?> backgrounds = new Dictionary<string, Image?>();

        // Keys that are down right now, so a key that is held does not act again and again.
        private readonly HashSet<Keys> keysDown = new HashSet<Keys>();

        // Latest frame from the controller; everything drawn comes from it.
        private RaceSnapshot? frame;
        private string lapMessage = "";
        private double wallFlashUntil;

        // A level's picture, already shrunk or stretched to the size it is drawn at, so that
        // work is done once per window size and not on every frame.
        private Bitmap? fittedPicture;
        private Image? fittedPictureSource;

        // G shows where the walls, the start/finish line and the checkpoints really are.
        private bool showWalls;

        public RaceForm(IGameController game)
        {
            this.game = game;

            InitializeComponent();
            this.Size = StartingSize();
            this.MinimumSize = new Size(640, 420);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Racing Game - Drive with WASD!";

            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.KeyPreview = true;
            this.ImeMode = ImeMode.Disable; // the letter keys drive the car, they do not type

            LoadCarImage();

            // Controller to view.
            game.FrameReady += OnFrameReady;
            game.StateChanged += OnStateChanged;
            game.LapCompleted += OnLapCompleted;
            game.WallHit += OnWallHit;

            // View to controller.
            this.KeyDown += OnKeyDown;
            this.KeyUp += OnKeyUp;
            this.Deactivate += OnDeactivate;
            this.FormClosed += OnFormClosed;
            this.Disposed += OnDisposed;
        }

        // 1280 x 750 as before, made larger on a high-DPI screen, and kept inside the screen.
        private Size StartingSize()
        {
            float dpiScale = this.DeviceDpi / 96f;
            int width = (int)(1280 * dpiScale);
            int height = (int)(750 * dpiScale);

            Screen? screen = Screen.PrimaryScreen;
            if (screen != null)
            {
                width = Math.Min(width, screen.WorkingArea.Width * 9 / 10);
                height = Math.Min(height, screen.WorkingArea.Height * 9 / 10);
            }

            return new Size(width, height);
        }

        // ----- what the controller tells the view

        private void OnFrameReady(object? sender, RaceFrameEventArgs e)
        {
            frame = e.Snapshot;
            this.Invalidate();
        }

        private void OnStateChanged(object? sender, GameStateChangedEventArgs e)
        {
            if (e.Snapshot == null)
            {
                return; // back in the menu: this window is on its way out
            }

            frame = e.Snapshot;
            this.Text = e.Snapshot.Track.Name + " - Drive with WASD!";

            bool newAttempt = e.Current == GameState.Countdown
                || (e.Current == GameState.Racing && e.Previous != GameState.Paused);
            if (newAttempt)
            {
                lapMessage = "";
                wallFlashUntil = 0.0;
            }

            this.Invalidate();
        }

        private void OnLapCompleted(object? sender, LapCompletedEventArgs e)
        {
            lapMessage = $"Lap {e.LapNumber} of {e.TotalLaps}: {e.LapSeconds:0.00} s";
        }

        private void OnWallHit(object? sender, WallHitEventArgs e)
        {
            if (frame != null)
            {
                wallFlashUntil = frame.ElapsedSeconds + WallFlashSeconds;
            }
        }

        // ----- what the view tells the controller

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (IsMenuKey(e.KeyCode))
            {
                e.Handled = true;
                return;
            }

            // Windows repeats a key that is held. R, M and Enter act once per press.
            bool firstPress = keysDown.Add(e.KeyCode);
            if (firstPress)
            {
                if (e.KeyCode == Keys.M)
                {
                    this.Close(); // back to the menu
                    return;
                }

                if (e.KeyCode == Keys.R)
                {
                    game.RestartLevel();
                }
                else if (e.KeyCode == Keys.G)
                {
                    showWalls = !showWalls;
                    this.Invalidate();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    Confirm();
                    if (this.IsDisposed)
                    {
                        return; // Enter went back to the menu
                    }
                }
            }

            // Every key goes to the controller as well: W, A, S and D drive and Esc pauses.
            game.KeyDown(WinFormsKeys.ToInputKey(e.KeyCode));
        }

        private void OnKeyUp(object? sender, KeyEventArgs e)
        {
            if (IsMenuKey(e.KeyCode))
            {
                e.Handled = true;
                return;
            }

            keysDown.Remove(e.KeyCode);
            game.KeyUp(WinFormsKeys.ToInputKey(e.KeyCode));
        }

        // Alt or F10 on its own opens the window's system menu, which then eats the next key.
        // A thumb brushes Alt easily while steering. Alt+F4 still closes the window.
        private static bool IsMenuKey(Keys key)
        {
            return key == Keys.Menu || key == Keys.F10;
        }

        // Keyboard focus lost: another window was clicked, or a message box opened.
        private void OnDeactivate(object? sender, EventArgs e)
        {
            keysDown.Clear();
            game.ReleaseAllKeys(); // so a held key does not stick
            game.Pause();          // and the clock does not run while nobody is driving
        }

        // Enter does the next step for whatever screen is showing.
        private void Confirm()
        {
            switch (game.State)
            {
                case GameState.Paused:
                    game.Resume();
                    break;

                case GameState.Crashed:
                case GameState.Failed:
                    game.RestartLevel();
                    break;

                case GameState.Finished:
                    int next = NextLevelNumber();
                    if (next > 0)
                    {
                        game.StartLevel(next);
                    }
                    else
                    {
                        this.Close();
                    }

                    break;
            }
        }

        // Next playable level, or 0 if there is none.
        private int NextLevelNumber()
        {
            if (frame == null)
            {
                return 0;
            }

            foreach (LevelInfo level in game.Levels)
            {
                if (level.Number > frame.LevelNumber && level.IsAvailable && level.IsUnlocked)
                {
                    return level.Number;
                }
            }

            return 0;
        }

        private void OnFormClosed(object? sender, FormClosedEventArgs e)
        {
            StopListening();

            // On close: unload the level, stop the clock and release keys. A key still held
            // while leaving would otherwise stay down in the next race.
            game.ReleaseAllKeys();
            game.ReturnToMenu();
        }

        private void OnDisposed(object? sender, EventArgs e)
        {
            StopListening();
            foreach (Image? background in backgrounds.Values)
            {
                if (background != null)
                {
                    background.Dispose();
                }
            }

            backgrounds.Clear();

            if (fittedPicture != null)
            {
                fittedPicture.Dispose();
                fittedPicture = null;
            }
        }

        private void StopListening()
        {
            game.FrameReady -= OnFrameReady;
            game.StateChanged -= OnStateChanged;
            game.LapCompleted -= OnLapCompleted;
            game.WallHit -= OnWallHit;
        }

        // ----- drawing

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // OnPaint covers the whole window, so there is no background to paint first.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(OutsideColor);

            RaceSnapshot? shown = frame;
            if (shown == null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                return;
            }

            // Fit the whole track in the window and keep its shape. Everything the game
            // sends is in track pixels, with y growing downward.
            TrackDefinition track = shown.Track;
            float trackWidth = (float)track.Width;
            float trackHeight = (float)track.Height;
            float fit = Math.Min(ClientSize.Width / trackWidth, ClientSize.Height / trackHeight);
            int drawnWidth = Math.Max(1, (int)Math.Round(trackWidth * fit));
            int drawnHeight = Math.Max(1, (int)Math.Round(trackHeight * fit));
            int left = (ClientSize.Width - drawnWidth) / 2;
            int top = (ClientSize.Height - drawnHeight) / 2;

            // 1. Draw track: its picture if the level has one, or else its grid
            Image? picture = BackgroundOf(track);
            if (picture != null)
            {
                // Size is given, so the picture lands on exactly these pixels at any screen
                // scaling. It is already that size, so nothing is resampled here.
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(FittedPicture(picture, drawnWidth, drawnHeight), left, top, drawnWidth, drawnHeight);
            }

            GraphicsState state = g.Save();
            g.TranslateTransform(left, top);
            g.ScaleTransform(drawnWidth / trackWidth, drawnHeight / trackHeight);

            if (picture == null)
            {
                DrawTrackFromGrid(g, track);
            }

            if (showWalls)
            {
                DrawWalls(g, track);
            }

            // 2. Draw car
            DrawCar(g, shown);

            if (shown.State == GameState.Racing && shown.ElapsedSeconds < wallFlashUntil)
            {
                using (Pen flash = new Pen(Color.FromArgb(200, 255, 40, 40), 10f))
                {
                    g.DrawRectangle(flash, 5f, 5f, trackWidth - 10f, trackHeight - 10f);
                }
            }

            g.Restore(state);

            // 3. Draw the numbers and any message, in window pixels
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            DrawHud(g, shown);
            DrawMessage(g, shown);
        }

        // Level picture at the drawn size, rebuilt only when that size changes.
        private Bitmap FittedPicture(Image picture, int width, int height)
        {
            if (fittedPicture != null && fittedPictureSource == picture
                && fittedPicture.Width == width && fittedPicture.Height == height)
            {
                return fittedPicture;
            }

            if (fittedPicture != null)
            {
                fittedPicture.Dispose();
            }

            fittedPicture = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            fittedPictureSource = picture;
            using (Graphics g = Graphics.FromImage(fittedPicture))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(picture, new Rectangle(0, 0, width, height));
            }

            return fittedPicture;
        }

        // A level with no picture is drawn from its grid: one square per cell.
        private void DrawTrackFromGrid(Graphics g, TrackDefinition track)
        {
            float width = (float)track.Width;
            float height = (float)track.Height;

            g.SmoothingMode = SmoothingMode.None;
            float cell = (float)track.CellSize;
            g.FillRectangle(GrassBrush, 0f, 0f, width, height);

            for (int row = 0; row < track.Rows; row++)
            {
                // Road, a whole run of cells at a time
                int col = 0;
                while (col < track.Columns)
                {
                    if (track.IsWall(col, row))
                    {
                        col++;
                        continue;
                    }

                    int runStart = col;
                    while (col < track.Columns && !track.IsWall(col, row))
                    {
                        col++;
                    }

                    g.FillRectangle(RoadBrush, runStart * cell, row * cell, (col - runStart) * cell, cell);
                }
            }

            float kerb = cell / 8f;
            for (int row = 0; row < track.Rows; row++)
            {
                for (int col = 0; col < track.Columns; col++)
                {
                    TrackCell kind = track.CellAt(col, row);
                    if (kind == TrackCell.Wall)
                    {
                        continue;
                    }

                    float x = col * cell;
                    float y = row * cell;

                    if (kind == TrackCell.Finish)
                    {
                        DrawChecks(g, x, y, cell);
                    }
                    else if (kind == TrackCell.Checkpoint)
                    {
                        g.FillRectangle(CheckpointBrush, x, y, cell, cell);
                    }

                    // Red and white kerbs wherever the road meets a wall
                    Brush kerbBrush = Brushes.WhiteSmoke;
                    if ((col + row) % 2 == 0)
                    {
                        kerbBrush = Brushes.Firebrick;
                    }

                    if (track.IsWall(col, row - 1))
                    {
                        g.FillRectangle(kerbBrush, x, y, cell, kerb);
                    }

                    if (track.IsWall(col, row + 1))
                    {
                        g.FillRectangle(kerbBrush, x, y + cell - kerb, cell, kerb);
                    }

                    if (track.IsWall(col - 1, row))
                    {
                        g.FillRectangle(kerbBrush, x, y, kerb, cell);
                    }

                    if (track.IsWall(col + 1, row))
                    {
                        g.FillRectangle(kerbBrush, x + cell - kerb, y, kerb, cell);
                    }
                }
            }
        }

        // Game rules overlay: road edge at the walls, start/finish line in yellow, checkpoints
        // in blue. Use it to check a level's picture against its track file.
        private static void DrawWalls(Graphics g, TrackDefinition track)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.None;
            float cell = (float)track.CellSize;

            using (Brush lineBrush = new SolidBrush(Color.FromArgb(140, 255, 235, 0)))
            using (Brush checkpointBrush = new SolidBrush(Color.FromArgb(120, 0, 120, 255)))
            using (Pen edge = new Pen(Color.Cyan, 2f))
            {
                for (int row = 0; row < track.Rows; row++)
                {
                    for (int col = 0; col < track.Columns; col++)
                    {
                        TrackCell kind = track.CellAt(col, row);
                        if (kind == TrackCell.Wall)
                        {
                            continue;
                        }

                        float x = col * cell;
                        float y = row * cell;
                        if (kind == TrackCell.Finish)
                        {
                            g.FillRectangle(lineBrush, x, y, cell, cell);
                        }
                        else if (kind == TrackCell.Checkpoint)
                        {
                            g.FillRectangle(checkpointBrush, x, y, cell, cell);
                        }

                        if (track.IsWall(col, row - 1))
                        {
                            g.DrawLine(edge, x, y, x + cell, y);
                        }

                        if (track.IsWall(col, row + 1))
                        {
                            g.DrawLine(edge, x, y + cell, x + cell, y + cell);
                        }

                        if (track.IsWall(col - 1, row))
                        {
                            g.DrawLine(edge, x, y, x, y + cell);
                        }

                        if (track.IsWall(col + 1, row))
                        {
                            g.DrawLine(edge, x + cell, y, x + cell, y + cell);
                        }
                    }
                }
            }

            g.Restore(state);
        }

        // The start/finish line: black and white squares
        private static void DrawChecks(Graphics g, float x, float y, float cell)
        {
            const int squares = 4;
            float size = cell / squares;
            for (int i = 0; i < squares; i++)
            {
                for (int j = 0; j < squares; j++)
                {
                    Brush brush = Brushes.Black;
                    if ((i + j) % 2 == 0)
                    {
                        brush = Brushes.White;
                    }

                    g.FillRectangle(brush, x + i * size, y + j * size, size, size);
                }
            }
        }

        private void DrawCar(Graphics g, RaceSnapshot shown)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TranslateTransform((float)shown.CarX, (float)shown.CarY);

            if (carImage != null)
            {
                // car.png points up; heading 0 is to the right and grows clockwise.
                g.RotateTransform((float)shown.CarHeadingDegrees + 90f);
                g.DrawImage(carImage, -CarWidth / 2f, -CarLength / 2f, CarWidth, CarLength);
            }
            else
            {
                // Red car (facing +X / right in local coordinates before rotation)
                g.RotateTransform((float)shown.CarHeadingDegrees);

                // Main red body
                g.FillRectangle(Brushes.Red, -CarLength / 2f, -CarWidth / 2f, CarLength, CarWidth);
                g.DrawRectangle(Pens.Black, -CarLength / 2f, -CarWidth / 2f, CarLength, CarWidth);

                // Front windshield (on the right side = front of the car)
                g.FillRectangle(Brushes.LightSkyBlue, 3f, -CarWidth / 2f + 2.5f, 6f, CarWidth - 5f);
            }

            g.Restore(state);
        }

        private void DrawHud(Graphics g, RaceSnapshot shown)
        {
            // Sized from the window, and from its width too so a narrow window does not cut the line off.
            float size = Math.Max(11f, Math.Min(ClientSize.Height / 40f, ClientSize.Width / 75f));
            using (Font font = new Font(this.Font.FontFamily, size, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                string best = "none yet";
                if (shown.BestTimeSeconds is double bestSeconds)
                {
                    best = $"{bestSeconds:0.00} s";
                }

                string line = $"Lap {shown.CurrentLap}/{shown.TotalLaps}     Time {shown.ElapsedSeconds:0.00} s"
                    + $"     Left {shown.RemainingSeconds:0.0} s     Best {best}     {Math.Abs(shown.CarSpeed):0} px/s";
                if (lapMessage.Length > 0)
                {
                    line += "     " + lapMessage;
                }

                // Along the bottom, clear of the title a level's picture may have across its top.
                float barHeight = font.GetHeight(g) * 1.5f;
                float barTop = ClientSize.Height - barHeight;
                g.FillRectangle(ShadeBrush, 0f, barTop, ClientSize.Width, barHeight);
                g.DrawString(line, font, Brushes.White, font.GetHeight(g) * 0.5f, barTop + barHeight * 0.17f);
            }
        }

        // Big message in the middle: countdown, result, controls.
        private void DrawMessage(Graphics g, RaceSnapshot shown)
        {
            string title;
            string hint;
            switch (shown.State)
            {
                case GameState.Countdown:
                    title = Math.Ceiling(shown.CountdownSecondsRemaining).ToString("0");
                    hint = "Get ready";
                    break;
                case GameState.Paused:
                    title = "PAUSED";
                    hint = "Esc resume     R restart     M menu";
                    break;
                case GameState.Crashed:
                    title = "CRASHED";
                    hint = "Enter try again     M menu";
                    break;
                case GameState.Failed:
                    title = "OUT OF TIME";
                    hint = "Enter try again     M menu";
                    break;
                case GameState.Finished:
                    title = $"FINISHED  {shown.ElapsedSeconds:0.00} s";
                    bool newBest = shown.BestTimeSeconds == null || shown.ElapsedSeconds < shown.BestTimeSeconds.Value;
                    hint = "";
                    if (newBest)
                    {
                        hint = "New best time!     ";
                    }

                    if (NextLevelNumber() > 0)
                    {
                        hint += "Enter next level";
                    }
                    else
                    {
                        hint += "Enter menu";
                    }

                    hint += "     R drive it again     M menu";
                    break;
                default:
                    return; // racing: nothing in the way
            }

            float titleSize = Math.Max(24f, Math.Min(ClientSize.Height / 9f, ClientSize.Width / 14f));
            float hintSize = Math.Max(11f, Math.Min(ClientSize.Height / 34f, ClientSize.Width / 60f));
            using (Font titleFont = new Font(this.Font.FontFamily, titleSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font hintFont = new Font(this.Font.FontFamily, hintSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat centered = new StringFormat())
            {
                centered.Alignment = StringAlignment.Center;
                centered.LineAlignment = StringAlignment.Center;

                float boxHeight = titleFont.GetHeight(g) + hintFont.GetHeight(g) * 2.2f;
                RectangleF box = new RectangleF(0f, (ClientSize.Height - boxHeight) / 2f, ClientSize.Width, boxHeight);
                g.FillRectangle(ShadeBrush, box);

                RectangleF titleBox = new RectangleF(box.X, box.Y, box.Width, titleFont.GetHeight(g) * 1.1f);
                RectangleF hintBox = new RectangleF(box.X, titleBox.Bottom, box.Width, box.Bottom - titleBox.Bottom);
                g.DrawString(title, titleFont, Brushes.White, titleBox, centered);
                g.DrawString(hint, hintFont, Brushes.Gold, hintBox, centered);
            }
        }

        // ----- pictures

        // A level may name a background picture in its track file. Levels 1, 2 and 4 do.
        private Image? BackgroundOf(TrackDefinition track)
        {
            string? path = track.BackgroundImagePath;
            if (path == null)
            {
                return null;
            }

            if (!backgrounds.TryGetValue(path, out Image? image))
            {
                try
                {
                    image = Image.FromFile(path);
                }
                catch (Exception)
                {
                    image = null; // not a picture after all: the grid is drawn instead
                }

                backgrounds[path] = image;
            }

            return image;
        }

        private static void LoadCarImage()
        {
            if (carImageLoaded)
            {
                return;
            }

            carImageLoaded = true;
            string path = Path.Combine(AppContext.BaseDirectory, "car.png");
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                using (Bitmap whole = new Bitmap(path))
                {
                    // Picture has empty space around the car; find the car itself.
                    Rectangle car = OpaquePart(whole);
                    if (car.Width <= 0 || car.Height <= 0)
                    {
                        return;
                    }

                    // Shrink it once, carefully, so the small car on the track looks clean.
                    const int smallLength = 208;
                    int smallWidth = Math.Max(1, smallLength * car.Width / car.Height);
                    Bitmap small = new Bitmap(smallWidth, smallLength);
                    using (Graphics g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(whole, new Rectangle(0, 0, smallWidth, smallLength), car, GraphicsUnit.Pixel);
                    }

                    carImage = small;
                }
            }
            catch (Exception)
            {
                carImage = null; // the file is not a picture: fall back to the rectangle car
            }
        }

        // Smallest rectangle holding every non-transparent pixel.
        private static Rectangle OpaquePart(Bitmap image)
        {
            int minX = image.Width;
            int minY = image.Height;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < image.Height; y += 2)
            {
                for (int x = 0; x < image.Width; x += 2)
                {
                    if (image.GetPixel(x, y).A > 16)
                    {
                        minX = Math.Min(minX, x);
                        minY = Math.Min(minY, y);
                        maxX = Math.Max(maxX, x);
                        maxY = Math.Max(maxY, y);
                    }
                }
            }

            if (maxX < 0)
            {
                return Rectangle.Empty;
            }

            return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
