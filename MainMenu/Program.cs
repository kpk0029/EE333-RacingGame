namespace MainMenu
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            try
            {
                Application.Run(new Form1());
            }
            catch (Exception ex)
            {
                // Without this, a failure while the game is starting closes it with nothing on screen.
                MessageBox.Show("The game could not start.\n\n" + ex, "Racing Game", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
