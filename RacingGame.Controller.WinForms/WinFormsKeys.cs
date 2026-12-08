using RacingGame.Controller.Input;

namespace RacingGame.Controller.WinForms;

/// <summary>Turns WinForms keys into the controller's own <see cref="InputKey"/>.</summary>
/// <remarks>
/// Pass every key event straight through; the controller ignores the keys it has no use for.
/// Set the form's <c>KeyPreview</c> to true so the form sees W, A, S, D and Esc whichever
/// control has focus. The arrow keys, Tab and Enter are different: while a button has focus
/// WinForms uses them itself and no KeyDown arrives. Keep focus off buttons during a race,
/// or override the form's <c>ProcessCmdKey</c>, if the arrow-key bindings are ever used.
/// <code>
/// KeyDown += (_, e) =&gt; _game.KeyDown(WinFormsKeys.ToInputKey(e.KeyCode));
/// KeyUp += (_, e) =&gt; _game.KeyUp(WinFormsKeys.ToInputKey(e.KeyCode));
/// Deactivate += (_, _) =&gt; _game.ReleaseAllKeys();
/// </code>
/// </remarks>
public static class WinFormsKeys
{
    /// <summary>
    /// The controller's key for a WinForms key, or <see cref="InputKey.None"/> for a key the
    /// game does not use. Shift, Ctrl and Alt held with the key are ignored.
    /// </summary>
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
