using RacingGame.Controller.Input;

namespace RacingGame.Controller.WinForms;

// Maps WinForms keys to the controller's key enum.
public static class WinFormsKeys
{
    public static InputKey ToInputKey(Keys key)
    {
        switch (key & Keys.KeyCode)
        {
            case Keys.W:
                return InputKey.W;
            case Keys.A:
                return InputKey.A;
            case Keys.S:
                return InputKey.S;
            case Keys.D:
                return InputKey.D;
            case Keys.Up:
                return InputKey.Up;
            case Keys.Down:
                return InputKey.Down;
            case Keys.Left:
                return InputKey.Left;
            case Keys.Right:
                return InputKey.Right;
            case Keys.Escape:
                return InputKey.Escape;
            case Keys.Enter:
                return InputKey.Enter;
            case Keys.Space:
                return InputKey.Space;
            default:
                return InputKey.None;
        }
    }
}
