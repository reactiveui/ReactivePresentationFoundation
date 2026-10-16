#pragma warning disable CA2263 // Exercise both generic and non-generic Enum contracts.
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

public static class Calls
{
    public static string Run()
    {
        var expected = new[] { "None", "StartObject", "GetObject", "EndObject", "StartMember", "EndMember", "Value", "NamespaceDeclaration" };
        Require(Enum.GetUnderlyingType(typeof(XamlNodeType)) == typeof(byte), "Underlying byte");
        Require(Enum.GetNames<XamlNodeType>().SequenceEqual(expected), "GetNames generic");
        Require(Enum.GetNames(typeof(XamlNodeType)).SequenceEqual(expected), "GetNames non-generic");
        Require(Enum.GetValues<XamlNodeType>().Select(v => (byte)v).SequenceEqual(Enumerable.Range(0, 8).Select(v => (byte)v)), "GetValues generic");
        Require(Enum.GetValues(typeof(XamlNodeType)).Cast<XamlNodeType>().SequenceEqual(Enum.GetValues<XamlNodeType>()), "GetValues non-generic");
        var constants = new[] { XamlNodeType.None, XamlNodeType.StartObject, XamlNodeType.GetObject, XamlNodeType.EndObject, XamlNodeType.StartMember, XamlNodeType.EndMember, XamlNodeType.Value, XamlNodeType.NamespaceDeclaration };
        Require(constants.SequenceEqual(Enum.GetValues<XamlNodeType>()), "Reference-compiled constants");
        Require(default(XamlNodeType) == XamlNodeType.None, "Default");
        var values = Enumerable.Range(0, 256).Select(i =>
        {
            var value = (XamlNodeType)(byte)i;
            object boxed = value;
            Require(boxed.GetType() == typeof(XamlNodeType) && (XamlNodeType)boxed == value, "Box/unbox");
            Require(boxed.Equals(value) && !boxed.Equals((byte)i), "Box equality");
            Require(Enum.IsDefined(value) == (i < 8), "IsDefined");
            Require(Enum.Parse<XamlNodeType>(i.ToString(CultureInfo.InvariantCulture)) == value, "Parse numeric");
            Require(Enum.TryParse<XamlNodeType>(i.ToString(CultureInfo.InvariantCulture), out var parsed) && parsed == value, "TryParse numeric");
            Require((XamlNodeType)Enum.ToObject(typeof(XamlNodeType), (byte)i) == value, "ToObject");
            Require(((IConvertible)boxed).ToByte(CultureInfo.InvariantCulture) == i, "IConvertible");
            var g = value.ToString("G");
            Require(g == (i < 8 ? expected[i] : i.ToString(CultureInfo.InvariantCulture)), "G format");
            Require(value.ToString("D") == i.ToString(CultureInfo.InvariantCulture), "D format");
            Require(value.ToString("X") == i.ToString("X2", CultureInfo.InvariantCulture), "X format");
            return new { number = i, g, d = value.ToString("D"), x = value.ToString("X"), f = value.ToString("F"), hash = value.GetHashCode(), compare = value.CompareTo(XamlNodeType.StartMember) };
        }).ToArray();
        foreach (var name in expected)
        {
            Require(Enum.Parse<XamlNodeType>(name).ToString() == name, "Parse name");
            Require(Enum.Parse<XamlNodeType>(name.ToLowerInvariant(), true).ToString() == name, "Parse ignore case");
        }
        var inputs = new string?[] { null, "", " ", "None", "none", " StartObject ", "NamespaceDeclaration", "255", "256", "-1", "+7", "Value, StartObject", "StartObject, GetObject", "unknown", "1.0", "0x01" };
        var parse = inputs.Select(input => new { input, sensitive = Parse(input, false), insensitive = Parse(input, true), trySensitive = Try(input, false), tryInsensitive = Try(input, true) }).ToArray();
        Require(Throws(() => ((XamlNodeType)1).ToString("Q")) == "System.FormatException", "Invalid format");
        Require(Throws(() => ((XamlNodeType)1).CompareTo((byte)1)) == "System.ArgumentException", "Invalid compare");
        var serialized = JsonSerializer.SerializeToUtf8Bytes(values);
        return JsonSerializer.Serialize(new { type = typeof(XamlNodeType).FullName, assembly = typeof(XamlNodeType).Assembly.FullName, underlying = Enum.GetUnderlyingType(typeof(XamlNodeType)).FullName, names = expected, attributes = typeof(XamlNodeType).GetCustomAttributesData().Select(a => a.AttributeType.FullName).ToArray(), byteValuesChecked = values.Length, exhaustiveSha256 = Convert.ToHexStringLower(SHA256.HashData(serialized)), samples = values.Where(v => v.number < 10 || v.number == 255), parse, assertions = "passed" }, new JsonSerializerOptions { WriteIndented = true });
    }
    private static string Parse(string? text, bool ignoreCase) { try { return ((byte)Enum.Parse<XamlNodeType>(text!, ignoreCase)).ToString(CultureInfo.InvariantCulture); } catch (ArgumentException e) { return e.GetType().FullName!; } catch (OverflowException e) { return e.GetType().FullName!; } }
    private static string Try(string? text, bool ignoreCase) => Enum.TryParse<XamlNodeType>(text, ignoreCase, out var result) + ":" + (byte)result;
    private static string Throws(Action action) { try { action(); return "none"; } catch (ArgumentException e) { return e.GetType().FullName!; } catch (FormatException e) { return e.GetType().FullName!; } }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
