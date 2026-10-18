using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Media;

public static class ColorConverterContractCalls
{
    public const int ExpectedChecks = 49;
    public static int Observe()
    {
        int checks = 0;
        void Require(bool condition, int number, string label)
        {
            if (number != checks + 1) throw new InvalidOperationException("Noncontiguous check " + number);
            if (!condition) throw new InvalidOperationException("Converter contract " + number + ": " + label);
            checks++;
        }
        var converter = new ColorConverter(); // Genuine implicit public constructor.
        TypeConverter polymorphic = converter;
        var invariant = CultureInfo.InvariantCulture;
        var french = CultureInfo.GetCultureInfo("fr-FR");
        Require(converter.CanConvertFrom(td: null, t: typeof(string)), 1, "td/t named override");
        Require(!converter.CanConvertFrom(td: null, t: typeof(Color)), 2, "Color source rejected");
        Require(!converter.CanConvertFrom(td: null, t: typeof(int)), 3, "integer source rejected");
        Require(converter.CanConvertTo(context: null, destinationType: typeof(string)), 4, "string capability");
        Require(converter.CanConvertTo(context: null, destinationType: typeof(InstanceDescriptor)), 5, "descriptor capability");
        Require(!converter.CanConvertTo(context: null, destinationType: typeof(int)), 6, "integer destination rejected");
        var parsed = (Color)converter.ConvertFrom(td: null, ci: invariant, value: "#80402010");
        Require(parsed.A == 128 && parsed.R == 64 && parsed.G == 32 && parsed.B == 16, 7, "td/ci/value named input");
        Require((string)converter.ConvertTo(context: null, culture: french, value: parsed, destinationType: typeof(string)) == "#80402010", 8, "all named output byte text");
        Require((Color)ColorConverter.ConvertFromString(value: "#123") == Color.FromRgb(17, 34, 51), 9, "static helper named value");
        Require(ColorConverter.ConvertFromString(value: null!) is null, 10, "static null returns null");
        Require(Throws<NotSupportedException>(() => polymorphic.ConvertFromString(text: null!)), 11, "base one-argument overload null dispatch throws");
        Require((Color)polymorphic.ConvertFromString(text: "#123")! == Color.FromRgb(17, 34, 51), 12, "base one-argument overload string dispatch");
        Require((Color)polymorphic.ConvertFrom(context: null, culture: invariant, value: "Red")! == Color.FromRgb(255, 0, 0), 13, "base named parameter binding dispatch");
        Require(polymorphic.CanConvertFrom(context: null, sourceType: typeof(string)), 14, "base capability dispatch");
        Require(polymorphic.CanConvertTo(context: null, destinationType: typeof(InstanceDescriptor)), 15, "base destination dispatch");
        Require(Throws<ArgumentException>(() => converter.ConvertFrom(td: null, ci: invariant, value: 42), "value"), 16, "nonstring argument name");
        Require(Throws<NotSupportedException>(() => converter.ConvertFrom(td: null, ci: invariant, value: null!)), 17, "instance null throws");
        Require(Throws<ArgumentNullException>(() => converter.ConvertTo(context: null, culture: invariant, value: parsed, destinationType: null!), "destinationType"), 18, "null destination");
        Require(Throws<NotSupportedException>(() => converter.ConvertTo(context: null, culture: invariant, value: parsed, destinationType: typeof(int))), 19, "unsupported output");
        var sc = Color.FromScRgb(.25f, .5f, .75f, 1f);
        Require((string)converter.ConvertTo(null, invariant, sc, typeof(string)) == "sc#0.25, 0.5, 0.75, 1", 20, "fixed invariant sc text");
        Require((string)converter.ConvertTo(null, french, sc, typeof(string)) == "sc#0,25; 0,5; 0,75; 1", 21, "fixed French sc text");
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = french;
            Require((string)converter.ConvertTo(null, null, sc, typeof(string)) == "sc#0,25; 0,5; 0,75; 1", 22, "ambient French output");
            var ambient = (Color)ColorConverter.ConvertFromString(value: "sc#0,25;0,5;0,75;1");
            Require(ambient.ScA == .25f && ambient.ScR == .5f && ambient.ScG == .75f && ambient.ScB == 1f, 23, "static ambient input");
            var explicitSc = (Color)converter.ConvertFrom(td: null, ci: invariant, value: "sc#0.25,0.5,0.75,1");
            Require(explicitSc.ScA == .25f && explicitSc.ScR == .5f, 24, "explicit culture overrides ambient");
            Require((string)polymorphic.ConvertTo(context: null, culture: invariant, value: sc, destinationType: typeof(string))! == "sc#0.25, 0.5, 0.75, 1", 25, "base output dispatch");
            var serializer = ValueSerializer.GetSerializerFor(typeof(Color));
            Require(serializer is not null, 26, "existing serializer adapter discovery");
            Require(serializer!.CanConvertFromString("#123", null), 27, "serializer input capability");
            Require(serializer.CanConvertToString(sc, null), 28, "serializer output capability");
            Require(serializer.ConvertToString(sc, null) == "sc#0.25, 0.5, 0.75, 1", 29, "serializer invariant sc output under French");
            Require(serializer.ConvertToString(parsed, null) == "#80402010", 30, "serializer fixed byte output");
            var serializedInput = (Color)serializer.ConvertFromString("sc#0.25,0.5,0.75,1", null);
            Require(serializedInput.ScA == .25f && serializedInput.ScR == .5f, 31, "serializer invariant input");
        }
        finally { CultureInfo.CurrentCulture = old; }
        var descriptor = (InstanceDescriptor)converter.ConvertTo(context: null, culture: french, value: sc, destinationType: typeof(InstanceDescriptor));
        Require(descriptor.MemberInfo is MethodInfo mi && mi.DeclaringType == typeof(Color) && mi.Name == "FromArgb" && mi.IsStatic && mi.ReturnType == typeof(Color), 32, "descriptor factory identity");
        Require(((MethodInfo)descriptor.MemberInfo!).GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(byte), typeof(byte), typeof(byte), typeof(byte) }), 33, "descriptor factory signature");
        var arguments = descriptor.Arguments.Cast<object>().ToArray();
        Require(arguments.Length == 4 && arguments.All(a => a is byte), 34, "four boxed byte arguments");
        Require((byte)arguments[0] == 64 && (byte)arguments[1] == 188 && (byte)arguments[2] == 225 && (byte)arguments[3] == 255, 35, "literal quantized argument order");
        Require(descriptor.IsComplete, 36, "descriptor complete");
        var rebuilt = (Color)descriptor.Invoke()!;
        Require(rebuilt.A == 64 && rebuilt.R == 188 && rebuilt.G == 225 && rebuilt.B == 255, 37, "descriptor reconstructed bytes");
        Require((string)converter.ConvertTo(null, french, rebuilt, typeof(string)) == "#40BCE1FF", 38, "reconstruction byte provenance");
        Require((string)converter.ConvertTo(null, invariant, sc, typeof(string)) == "sc#0.25, 0.5, 0.75, 1", 39, "descriptor leaves original sc provenance");
        var byteDescriptor = (InstanceDescriptor)polymorphic.ConvertTo(null, invariant, parsed, typeof(InstanceDescriptor))!;
        Require((Color)byteDescriptor.Invoke()! == parsed && byteDescriptor.IsComplete, 40, "byte source descriptor reconstruction");
        Color mutated = default; mutated.ScA = .5f; mutated.ScR = .5f; mutated.ScG = float.NaN; mutated.ScB = float.PositiveInfinity;
        var mutatedDescriptor = (InstanceDescriptor)converter.ConvertTo(null, invariant, mutated, typeof(InstanceDescriptor));
        Require(mutatedDescriptor.Arguments.Cast<object>().SequenceEqual(new object[] { mutated.A, mutated.R, mutated.G, mutated.B }), 41, "setter and nonfinite source uses byte arguments");
        Require(((Color)mutatedDescriptor.Invoke()!).ToString(invariant) == "#7FBC00FF", 42, "setter nonfinite reconstruction fixed text");
        var attr = (TypeConverterAttribute?)TypeDescriptor.GetAttributes(typeof(Color))[typeof(TypeConverterAttribute)];
        Require(attr is not null && attr.ConverterTypeName == typeof(ColorConverter).AssemblyQualifiedName, 43, "Color converter attribute");
        var discovered = TypeDescriptor.GetConverter(typeof(Color));
        Require(discovered.GetType() == typeof(ColorConverter), 44, "TypeDescriptor converter identity");
        Require((Color)discovered.ConvertFromInvariantString("#123")! == Color.FromRgb(17, 34, 51), 45, "discovered converter dispatch");
        Require(discovered.ConvertToInvariantString(sc) == "sc#0.25, 0.5, 0.75, 1", 46, "discovered invariant output");
        Require((string)converter.ConvertTo(null, invariant, null, typeof(string)) == "", 47, "base null string output");
        Require((string)converter.ConvertTo(null, invariant, 42, typeof(string)) == "42", 48, "base noncolor string fallback");
        Require(checks == ExpectedChecks - 1, 49, "explicit final count");
        if (checks != ExpectedChecks) throw new InvalidOperationException("Wrong total");
        return checks;
    }
    static bool Throws<T>(Action action, string? parameter = null) where T : Exception
    {
        try { action(); }
        catch (Exception error) { return error.GetType() == typeof(T) && (parameter is null || error is ArgumentException a && a.ParamName == parameter); }
        return false;
    }
}
