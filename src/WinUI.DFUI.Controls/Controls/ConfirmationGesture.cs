namespace WinUI.DFUI.Controls;

internal enum ConfirmationInput { None, PointerHold, KeyboardHold, PointerSlide, KeyboardSlide, Assisted }

// No XAML or wall clock dependency. Input identity survives timer and release races.
internal sealed class ConfirmationGesture
{
    public ConfirmationInput Input { get; private set; }
    public long Token { get; private set; }
    public double Progress { get; private set; }
    public bool IsReady => Input != ConfirmationInput.None && Progress >= 1;
    private TimeSpan _duration;

    public static bool ValidDuration(TimeSpan duration) => duration >= TimeSpan.FromMilliseconds(250) && duration <= TimeSpan.FromSeconds(30);
    public bool Begin(ConfirmationInput input, long token, TimeSpan duration)
    {
        if (input is <= ConfirmationInput.None or > ConfirmationInput.Assisted || token <= 0 || !ValidDuration(duration)) return false;
        if (Input != ConfirmationInput.None) return false;
        Input = input; Token = token; Progress = 0; _duration = duration; return true;
    }
    public void AdvanceHold(long token, TimeSpan elapsed)
    {
        if (Token != token || Input is not (ConfirmationInput.PointerHold or ConfirmationInput.KeyboardHold or ConfirmationInput.Assisted)) return;
        Progress = Math.Max(Progress, Math.Clamp(elapsed.TotalMilliseconds / _duration.TotalMilliseconds, 0, 1));
    }
    public void MoveSlide(long token, double value)
    {
        if (Token != token || Input is not (ConfirmationInput.PointerSlide or ConfirmationInput.KeyboardSlide)) return;
        if (!double.IsFinite(value)) { Cancel(); return; }
        Progress = Math.Clamp(value, 0, 1);
    }
    public bool Complete(ConfirmationInput input, long token)
    {
        if (input != Input || token != Token || !IsReady) return false;
        Cancel(); return true;
    }
    public void Cancel() { Input = ConfirmationInput.None; Token = 0; Progress = 0; _duration = default; }
}
