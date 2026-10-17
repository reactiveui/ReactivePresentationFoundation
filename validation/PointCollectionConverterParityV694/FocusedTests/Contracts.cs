using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media;

public sealed class Contracts
{
    static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Contract failed"); }
    static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T));
    }
    [Test]
    public void OperationalConversionAndFallbacks()
    {
        var c = new PointCollectionConverter();
        Require(TypeDescriptor.GetConverter(typeof(PointCollection)) is PointCollectionConverter);
        Require(c.CanConvertFrom(null, typeof(string)));
        Require(c.CanConvertFrom(null, typeof(InstanceDescriptor)));
        Require(!c.CanConvertFrom(null, typeof(int)));
        Require(c.CanConvertTo(null, typeof(string)));
        Require(!c.CanConvertTo(null, typeof(int)));
        Require(!c.CanConvertTo(null, null));
        var p = (PointCollection)c.ConvertFrom(null, new CultureInfo("fr-FR"), "1.5,-2.75 3,4");
        Require(p.Count == 2 && p[0].X == 1.5 && p[0].Y == -2.75);
        Require((string)c.ConvertTo(null, CultureInfo.InvariantCulture, p, typeof(string)) == "1.5,-2.75 3,4");
        Require((string)c.ConvertTo(null, new CultureInfo("fr-FR"), p, typeof(string)) == "1,5;-2,75 3;4");
        Require(((PointCollection)c.ConvertFrom(null, null, "")).Count == 0);
        Throws<NotSupportedException>(() => c.ConvertFrom(null, null, null!));
        Throws<NotSupportedException>(() => c.ConvertFrom(null, null, 42));
        Throws<FormatException>(() => c.ConvertFrom(null, null, "1"));
        Throws<FormatException>(() => c.ConvertFrom(null, null, "bad,2"));
        Throws<NotSupportedException>(() => c.ConvertTo(null, null, p, typeof(int)));
        Throws<ArgumentNullException>(() => c.ConvertTo(null, null, p, null!));
        Require((string)c.ConvertTo(null, null, 42, typeof(string)) == "42");
        Require((string)c.ConvertTo(null, null, null, typeof(string)) == "");
        var descriptor = new InstanceDescriptor(typeof(PointCollectionConverterReferenceCalls).GetMethod("Text"), Array.Empty<object>());
        Require((string)c.ConvertFrom(null, null, descriptor) == "1,2");
    }
    [Test]
    public void FrozenReferenceCallerMatrixRemainsReachable()
    {
        using var result = JsonDocument.Parse(PointCollectionConverterReferenceCalls.Run());
        Require(result.RootElement.GetArrayLength() > 500);
        foreach (var row in result.RootElement.EnumerateArray())
            if (row.GetProperty("id").GetString() is "construct" or "parse" or "format" or "discovery")
                Require(row.GetProperty("error").ValueKind == JsonValueKind.Null);
    }
    [Test]
    public void DeclaredMetadata()
    {
        var t = typeof(PointCollectionConverter);
        Require(t.IsPublic && t.IsSealed && t.BaseType == typeof(TypeConverter));
        Require(t.GetConstructors().Single().GetParameters().Length == 0);
        var methods = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(methods.Length == 4);
        foreach (var m in methods)
        {
            Require(m.IsVirtual && !m.IsFinal && m.GetBaseDefinition().DeclaringType == typeof(TypeConverter));
            var expected = m.Name switch { "CanConvertFrom" => new[] { "context", "sourceType" }, "CanConvertTo" => new[] { "context", "destinationType" }, "ConvertFrom" => new[] { "context", "culture", "value" }, _ => new[] { "context", "culture", "value", "destinationType" } };
            Require(m.GetParameters().Select(p => p.Name).SequenceEqual(expected));
            Require(m.GetParameters().All(p => !p.IsOptional && !p.HasDefaultValue && new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown));
        }
    }
}
