using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media.Media3D;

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
        var c = new QuaternionConverter();
        Require(TypeDescriptor.GetConverter(typeof(Quaternion)) is QuaternionConverter);
        Require(c.CanConvertFrom(null, typeof(string)));
        Require(c.CanConvertFrom(null, typeof(InstanceDescriptor)));
        Require(!c.CanConvertFrom(null, typeof(int)));
        Require(!c.CanConvertFrom(null, null!));
        Require(c.CanConvertTo(null, typeof(string)));
        Require(!c.CanConvertTo(null, typeof(int)));
        Require(!c.CanConvertTo(null, null));
        var p = (Quaternion)c.ConvertFrom(null, new CultureInfo("fr-FR"), "1.5,-2.75,3,4");
        Require(p.X == 1.5 && p.Y == -2.75 && p.Z == 3 && p.W == 4);
        Require((string)c.ConvertTo(null, CultureInfo.InvariantCulture, p, typeof(string)) == "1.5,-2.75,3,4");
        Require((string)c.ConvertTo(null, new CultureInfo("fr-FR"), p, typeof(string)) == "1,5;-2,75;3;4");
        Require(((Quaternion)c.ConvertFrom(null, new CultureInfo("fr-FR"), "Identity")).IsIdentity);
        Require((string)c.ConvertTo(null, new CultureInfo("fr-FR"), Quaternion.Identity, typeof(string)) == "Identity");
        Throws<FormatException>(() => c.ConvertFrom(null, new CultureInfo("fr-FR"), "1,5;2;3;4"));
        Throws<FormatException>(() => c.ConvertFrom(null, null, ""));
        Throws<NotSupportedException>(() => c.ConvertFrom(null, null, null!));
        Throws<NotSupportedException>(() => c.ConvertFrom(null, null, 42));
        Throws<FormatException>(() => c.ConvertFrom(null, null, "1"));
        Throws<FormatException>(() => c.ConvertFrom(null, null, "bad,2"));
        Throws<NotSupportedException>(() => c.ConvertTo(null, null, p, typeof(int)));
        Throws<ArgumentNullException>(() => c.ConvertTo(null, null, p, null!));
        Require((string)c.ConvertTo(null, null, 42, typeof(string)) == "42");
        Require((string)c.ConvertTo(null, null, null, typeof(string)) == "");
        var descriptor = new InstanceDescriptor(typeof(QuaternionConverterReferenceCalls).GetMethod("Text"), Array.Empty<object>());
        Require((string)c.ConvertFrom(null, null, descriptor) == "1,2,3,4");
        descriptor = new InstanceDescriptor(typeof(QuaternionConverterReferenceCalls).GetMethod("Points"), Array.Empty<object>(), false);
        Require(((Quaternion)c.ConvertFrom(null, null, descriptor)).Equals(p));
        descriptor = new InstanceDescriptor(typeof(QuaternionConverterReferenceCalls).GetMethod("Nothing"), Array.Empty<object>());
        Require(c.ConvertFrom(null, null, descriptor) is null);
    }
    [Test]
    public void FrozenReferenceCallerMatrixRemainsReachable()
    {
        using var result = JsonDocument.Parse(QuaternionConverterReferenceCalls.Run());
        Require(result.RootElement.GetArrayLength() > 500);
        foreach (var row in result.RootElement.EnumerateArray())
            if (row.GetProperty("id").GetString() is "construct" or "parse" or "format" or "discovery")
                Require(row.GetProperty("error").ValueKind == JsonValueKind.Null);
    }
    [Test]
    public void DeclaredMetadata()
    {
        var t = typeof(QuaternionConverter);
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
