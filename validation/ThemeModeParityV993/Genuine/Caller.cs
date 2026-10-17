using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

public static class Caller
{
    public static void VerifyValues()
    {
        ThemeMode empty = default;
        Equal("None", empty.Value);
        Equal("None", ThemeMode.None.ToString());
        Equal("Light", ThemeMode.Light.Value);
        Equal("Dark", ThemeMode.Dark.Value);
        Equal("System", ThemeMode.System.Value);
        Equal("None", new ThemeMode(null!).Value);
        Equal("", new ThemeMode("").Value);
        Equal("custom", new ThemeMode("custom").ToString());
        Check(empty.Equals(ThemeMode.None));
        Check(empty.Equals(new ThemeMode("None")));
        Check(empty.Equals((object)ThemeMode.None));
        Check(!empty.Equals((object?)null));
        Check(!empty.Equals("None"));
        Check(!ThemeMode.Light.Equals(ThemeMode.Dark));
        Check(ThemeMode.Light == new ThemeMode("Light"));
        Check(!(ThemeMode.Light == ThemeMode.Dark));
        Check(ThemeMode.Light != ThemeMode.Dark);
        Check(!(ThemeMode.Light != new ThemeMode("Light")));
        Check(new ThemeMode("light") != ThemeMode.Light);
        Equal(0, empty.GetHashCode());
        Equal(StringComparer.Ordinal.GetHashCode("None"), new ThemeMode("None").GetHashCode());
        Equal(StringComparer.Ordinal.GetHashCode("Light"), ThemeMode.Light.GetHashCode());
    }

    public static void VerifyCapabilities()
    {
        var converter = new ThemeModeConverter();
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(ThemeMode), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), converter.CanConvertFrom(null, type!));
            Equal(type == typeof(string) || type == typeof(InstanceDescriptor), converter.CanConvertTo(null, type));
        }
        Equal(typeof(TypeConverter), typeof(ThemeModeConverter).BaseType);
        Check(!TypeDescriptor.GetConverter(typeof(ThemeMode)).GetType().Equals(typeof(ThemeModeConverter)));
    }

    public static void VerifyConversions()
    {
        var converter = new ThemeModeConverter();
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR") })
        {
            foreach (var text in new[] { "None", "Light", "Dark", "System", "light", " Light ", "", "arbitrary" })
            {
                var value = (ThemeMode)converter.ConvertFrom(null, culture, text)!;
                Equal(text, value.Value);
                Equal(text, converter.ConvertTo(null, culture, value, typeof(string)));
            }
            Equal("42", ((ThemeMode)converter.ConvertFrom(null, culture, 42)!).Value);
            Equal("None", ((ThemeMode)converter.ConvertFrom(null, culture, new NullString())!).Value);
            Equal("custom", ((ThemeMode)converter.ConvertFrom(null, culture, new CustomString())!).Value);
            var descriptor = (InstanceDescriptor)converter.ConvertTo(null, culture, ThemeMode.Dark, typeof(InstanceDescriptor))!;
            Equal(typeof(ThemeMode).GetConstructor([typeof(string)]), descriptor.MemberInfo);
            Check(descriptor.IsComplete);
            Equal(1, descriptor.Arguments.Count);
            Equal((object)ThemeMode.Dark, descriptor.Arguments.Cast<object>().Single());
            Throws<ArgumentException>(() => descriptor.Invoke());
        }
        Throws<NotSupportedException>(() => converter.ConvertFrom(null, null, null!));
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, null, typeof(string)));
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, "Light", typeof(string)));
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, ThemeMode.Light, typeof(int)));
        var exception = Throws<ArgumentNullException>(() => converter.ConvertTo(null, null, ThemeMode.Light, null!));
        Equal("destinationType", exception.ParamName);
        Equal("destinationType", Throws<ArgumentNullException>(() => converter.ConvertTo(null, null, null, null!)).ParamName);
    }

    public static void Verify() { VerifyValues(); VerifyCapabilities(); VerifyConversions(); }
    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Contract assertion failed."); }
    private static void Equal(object? expected, object? actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected '{expected}', got '{actual}'."); }
    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new InvalidOperationException("Expected " + typeof(T).FullName);
    }
    private sealed class NullString { public override string ToString() => null!; }
    private sealed class CustomString { public override string ToString() => "custom"; }
}
