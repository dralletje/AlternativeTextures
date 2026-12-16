using Dral.Optics;

namespace Dral.Signals;

/// A state of one variant of a union (e.g. `GridMenu.FocusElement?`), through a prism. It's null when the union is another variant,
/// and writing null clears the union.
public static class PrismState
{
    class PrismStateStruct<Outer, Inner>(IState<Outer?> state, IPrism<Outer, Inner> prism) : IState<Inner?>
        where Outer : class
        where Inner : struct
    {
        public Inner? Value
        {
            /// Careful: in a switch with an `x` arm, `default` would be `default(Inner)` (the first enum
            /// value), not null, and the element with that value would think it's focused.
            get => state.Value is { } notnull && prism.TryDowncast(notnull, out var x) ? x : (Inner?)null;
            set => state.Value = value is { } notnull ? prism.Upcast(notnull) : null;
        }
    }

    extension<From, To>(IPrism<From, To> prism)
        where From : class
        where To : struct
    {
        public IState<To?> ZoomStruct(IState<From?> outerState)
        {
            return new PrismStateStruct<From, To>(outerState, prism);
        }
    }
}
