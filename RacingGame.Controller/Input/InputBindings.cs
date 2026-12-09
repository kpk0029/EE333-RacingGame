namespace RacingGame.Controller.Input;

// Immutable key-to-action map.
public sealed class InputBindings
{
    private readonly Dictionary<InputKey, InputAction> _actionByKey = new Dictionary<InputKey, InputAction>();

    public InputBindings(params (InputKey Key, InputAction Action)[] bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        foreach ((InputKey key, InputAction action) in bindings)
        {
            if (key == InputKey.None || !Enum.IsDefined(key))
            {
                throw new ArgumentException($"'{key}' is not a key that can be bound.", nameof(bindings));
            }

            if (!Enum.IsDefined(action))
            {
                throw new ArgumentException($"'{action}' is not a known action.", nameof(bindings));
            }

            if (!_actionByKey.TryAdd(key, action))
            {
                throw new ArgumentException($"Key '{key}' is bound more than once.", nameof(bindings));
            }
        }
    }

    public static InputBindings Wasd { get; } = new InputBindings(
        (InputKey.W, InputAction.Accelerate),
        (InputKey.S, InputAction.Brake),
        (InputKey.A, InputAction.SteerLeft),
        (InputKey.D, InputAction.SteerRight),
        (InputKey.Escape, InputAction.Pause),
        (InputKey.Enter, InputAction.Confirm),
        (InputKey.Space, InputAction.Confirm));

    public static InputBindings Arrows { get; } = new InputBindings(
        (InputKey.Up, InputAction.Accelerate),
        (InputKey.Down, InputAction.Brake),
        (InputKey.Left, InputAction.SteerLeft),
        (InputKey.Right, InputAction.SteerRight));

    public int Count
    {
        get { return _actionByKey.Count; }
    }

    public bool IsBound(InputKey key)
    {
        return _actionByKey.ContainsKey(key);
    }

    public bool TryGetAction(InputKey key, out InputAction action)
    {
        return _actionByKey.TryGetValue(key, out action);
    }
}
