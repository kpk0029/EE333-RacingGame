namespace RacingGame.Controller.Input;

// Held-key state turned into ControlInput. Thread-safe.
public sealed class KeyboardInputSource : IInputSource
{
    private readonly object _gate = new object();
    private readonly HashSet<InputKey> _heldKeys = new HashSet<InputKey>();

    public KeyboardInputSource(InputBindings? bindings = null)
    {
        if (bindings is null)
        {
            Bindings = InputBindings.Wasd;
        }
        else
        {
            Bindings = bindings;
        }
    }

    public InputBindings Bindings { get; }

    public bool KeyDown(InputKey key)
    {
        if (!Bindings.IsBound(key))
        {
            return false;
        }

        lock (_gate)
        {
            return _heldKeys.Add(key);
        }
    }

    public bool KeyUp(InputKey key)
    {
        lock (_gate)
        {
            return _heldKeys.Remove(key);
        }
    }

    public void ReleaseAll()
    {
        lock (_gate)
        {
            _heldKeys.Clear();
        }
    }

    public bool IsHeld(InputKey key)
    {
        lock (_gate)
        {
            return _heldKeys.Contains(key);
        }
    }

    public ControlInput Poll()
    {
        bool accelerate = false;
        bool brake = false;
        bool left = false;
        bool right = false;

        lock (_gate)
        {
            foreach (InputKey key in _heldKeys)
            {
                if (!Bindings.TryGetAction(key, out InputAction action))
                {
                    continue;
                }

                switch (action)
                {
                    case InputAction.Accelerate:
                        accelerate = true;
                        break;
                    case InputAction.Brake:
                        brake = true;
                        break;
                    case InputAction.SteerLeft:
                        left = true;
                        break;
                    case InputAction.SteerRight:
                        right = true;
                        break;
                }
            }
        }

        // Left and right cancel out.
        float steer = AmountFor(right) - AmountFor(left);
        return new ControlInput(AmountFor(accelerate), AmountFor(brake), steer);
    }

    private static float AmountFor(bool held)
    {
        if (held)
        {
            return 1f;
        }
        else
        {
            return 0f;
        }
    }
}
