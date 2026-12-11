namespace Dral.Extensions;

public static class EnumerableExtensions
{
    /// The items that aren't null
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : class => source.Where(x => x is not null)!;

    /// The values of the items that aren't null
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : struct => source.Where(x => x.HasValue).Select(x => x!.Value);
}
