namespace Dral.Extensions;

public static class DictionaryExtensions
{
    extension<TKey, TValue>(IDictionary<TKey, TValue> dictionary)
        where TValue : class
    {
        public TValue? GetValueOrNull(TKey key) => dictionary.TryGetValue(key, out var value) ? value : null;
    }

    extension<TKey, TValue>(IDictionary<TKey, TValue> dictionary)
        where TValue : struct
    {
        public TValue? GetValueOrNullable(TKey key) => dictionary.TryGetValue(key, out var value) ? value : null;
    }
}
