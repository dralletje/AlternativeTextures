namespace Dral.Extensions;

public static class EnumerableExtensions
{
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : class => source.Where(x => x is not null)!;

    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : struct => source.Where(x => x.HasValue).Select(x => x!.Value);
}
