using System.Diagnostics.CodeAnalysis;

namespace Dral.Optics;

/// Focuses on one variant of a union: `TryDowncast` gets the variant's value out (if it is that variant),
/// `Upcast` wraps a value back into the union. Implemented by `[Dral.Optics.Generate.Prism]` records.
public interface IPrism<Outer, Inner>
{
    bool TryDowncast(Outer outer, [MaybeNullWhen(false)] out Inner inner);
    Outer Upcast(Inner inner);
}
