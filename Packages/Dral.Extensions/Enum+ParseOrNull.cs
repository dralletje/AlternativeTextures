namespace Dral.Extensions;

public static class EnumUtil
{
    extension(Enum _)
    {
        /// `Enum.ParseOrNull<Season>("Spring")`: the value, or null when the string isn't one
        public static TEnum? ParseOrNull<TEnum>(string value, bool ignoreCase = false)
            where TEnum : struct, Enum
        {
            return Enum.TryParse(value, ignoreCase, out TEnum result) ? result : null;
        }
    }
}
