namespace Dral.Extensions;

/// An IDisposable that runs an action when disposed
public sealed class ActionDisposable(Action dispose) : IDisposable
{
    public void Dispose() => dispose();
}
