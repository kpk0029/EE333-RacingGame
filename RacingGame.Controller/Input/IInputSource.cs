namespace RacingGame.Controller.Input;

// Source of driving input. Polled once per fixed step.
public interface IInputSource
{
    ControlInput Poll();
}
