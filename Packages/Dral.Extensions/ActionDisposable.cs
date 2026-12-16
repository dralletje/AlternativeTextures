namespace Dral.Extensions;

public sealed class ActionDisposable(Action dispose) : IDisposable
{
    public void Dispose() => dispose();
}
