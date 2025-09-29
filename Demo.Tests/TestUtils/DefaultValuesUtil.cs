namespace Demo.Tests.TestUtils;

public static class DefaultValuesUtil
{
    private static Dictionary<Type, object> _primitivesDefaults = new Dictionary<Type, object>()
    {
        { typeof(int), 1 },
        { typeof(long), (long) 1 },
        { typeof(short), (short) 1 },
        { typeof(bool), true },
        { typeof(byte), (byte) 1 },
        { typeof(sbyte), (sbyte) 1 },
        { typeof(ushort), (ushort) 1 },
        { typeof(uint), (uint) 1 },
        { typeof(ulong), (ulong) 1 },
        { typeof(float), 1F },
        { typeof(double), 1D },
        { typeof(decimal), 1M },
        { typeof(char), 'a' },
        { typeof(string), "a" },
        { typeof(DateTime), new DateTime(2000, 1, 1) },
        { typeof(DateTimeOffset), new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero) },
        { typeof(DateOnly), new DateOnly(2000, 1, 1) },
        { typeof(TimeSpan), new TimeSpan(1, 1, 1, 1) },
        { typeof(TimeOnly), new TimeSpan(1, 1, 1, 1) },
        { typeof(CancellationToken), CancellationToken.None },
        { typeof(Guid), Guid.Empty }
    };

    public static object? GetDefaultPrimitive(Type type)
    {
        return type.IsGenericType && Nullable.GetUnderlyingType(type) != null
            ? _primitivesDefaults.GetValueOrDefault(Nullable.GetUnderlyingType(type))
            : _primitivesDefaults.GetValueOrDefault(type);
    }

    public static object? GenerateDefaultValue(Type type)
    {
        var defaultPrimitive = GetDefaultPrimitive(type);
        if (defaultPrimitive != null)
            return defaultPrimitive;

        if (type.IsValueType)
            return Activator.CreateInstance(type);

        // will work only for types with empty constructor
        try
        {
            return Activator.CreateInstance(type);
        }
        catch
        {
            return null;
        }
    }
}
