namespace Dral.Extensions;

/// A block as an expression: `var x = Function.Run(() => { ...; return value; });`
public static class Function
{
    public static T Run<T>(Func<T> function) => function();

    /// The same as Run
    public static T Tap<T>(Func<T> function) => function();
}
