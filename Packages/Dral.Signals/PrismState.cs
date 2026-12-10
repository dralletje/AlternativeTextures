using Dral.Optics;

namespace Dral.Signals;

/// Views a state holding a union (e.g. `GridMenu.FocusElement?`) as a state of one of its variants,
/// through a generated prism. Reading gives null when the union holds another variant (or nothing);
/// writing a value stores that variant, writing null clears the union.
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
