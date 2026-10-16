using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using FontStretchConverterValidation;

public sealed class Contracts
{
    private static readonly string[] Names = ["UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded"];

    [Test]
    public void LoadedActorMatchesIndependentPrelaunchReceipt()
    {
        var actor = typeof(FontStretchConverter).Assembly;
        var expectedPath = Environment.GetEnvironmentVariable("FONT_STRETCH_EXPECTED_ACTOR_PATH") ?? throw new InvalidOperationException("Run through Evidence to pin the actor before launch.");
        var expectedMvid = Guid.Parse(Environment.GetEnvironmentVariable("FONT_STRETCH_EXPECTED_MVID")!);
        var originalHash = Environment.GetEnvironmentVariable("FONT_STRETCH_ORIGINAL_SHA256");
        var coverage = Environment.GetEnvironmentVariable("FONT_STRETCH_COVERAGE") == "1";
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("FONT_STRETCH_EXECUTION_RECEIPT")!));
        Equal(expectedPath, actor.Location);
        Equal(expectedMvid, actor.ManifestModule.ModuleVersionId);
        Equal(originalHash, receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString());
        Equal(coverage, receipt.RootElement.GetProperty("coverage").GetBoolean());
        if (!coverage) Equal(originalHash, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
    }

    [Test]
    public void CapabilityMatrixUsesCanonicalCaller()
    {
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(FontStretch), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(new UntouchedContext(), type));
            Equal(type == typeof(string) || type == typeof(InstanceDescriptor), Calls.CanWrite(new UntouchedContext(), type));
        }
    }

    [Test]
    public void KnownNamesAndMediumAliasAreOrdinalAcrossCultures()
    {
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
        {
            for (var width = 1; width <= Names.Length; width++)
            {
                foreach (var text in new[] { Names[width - 1], Names[width - 1].ToLowerInvariant(), Names[width - 1].ToUpperInvariant() }) Equal(Calls.Stretch(width), Calls.Read(new UntouchedContext(), culture, text));
            }
            foreach (var text in new[] { "Medium", "medium", "MEDIUM" }) Equal(Calls.Stretch(5), Calls.Read(new UntouchedContext(), culture, text));
        }
    }

    [Test]
    public void IntegerParsingUsesCultureAndFactoryRange()
    {
        var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        custom.NumberFormat.PositiveSign = "plus";
        custom.NumberFormat.NegativeSign = "minus";
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), custom })
        {
            for (var width = 1; width <= 9; width++) Equal(Calls.Stretch(width), Calls.Read(new UntouchedContext(), culture, " \t0" + width + "\r\n"));
            foreach (var text in new[] { "0", "10", "2147483647" }) Equal("stretchValue", Throws<ArgumentOutOfRangeException>(() => Calls.Read(null, culture, text)).ParamName);
        }
        Equal(Calls.Stretch(7), Calls.Read(null, custom, "plus7"));
        Equal("stretchValue", Throws<ArgumentOutOfRangeException>(() => Calls.Read(null, custom, "minus1")).ParamName);
        Throws<FormatException>(() => Calls.Read(null, custom, "+7"));
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = custom; Equal(Calls.Stretch(3), Calls.Read(null, null, "plus3")); }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public void InvalidSourcesAndTokensPreserveExceptionCategories()
    {
        Throws<NotSupportedException>(() => Calls.Read(new UntouchedContext(), null, null));
        foreach (var value in new object[] { 1, true, new object(), Calls.Stretch(5), new InstanceDescriptor(typeof(string).GetConstructor([typeof(char), typeof(int)]), new object[] { 'x', 3 }) })
        {
            var error = Throws<ArgumentException>(() => Calls.Read(new UntouchedContext(), null, value));
            Equal("value", error.ParamName);
            Equal("The object passed to 'ConvertFrom' is not a valid type. (Parameter 'value')", error.Message);
        }
        foreach (var text in new[] { "", " ", " Normal ", "Expanded\n", "Regular", "Semi-Condensed", "Extra Expanded", "Normal\0", "1.0", "1,0", "1e0", "2147483648", "-2147483649", "٤", "４", "Medıum", "MEDİUM", "\u00a0Normal\u00a0" }) Equal("Token is not valid.", Throws<FormatException>(() => Calls.Read(new UntouchedContext(), null, text)).Message);
    }

    [Test]
    public void EveryPublicWidthRoundTripsThroughTextAndFactoryDescriptors()
    {
        for (var width = 1; width <= 9; width++)
        {
            var value = Calls.Stretch(width);
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR") })
            {
                Equal(Names[width - 1], Calls.Write(new UntouchedContext(), culture, value, typeof(string)));
                var descriptor = (InstanceDescriptor)Calls.Write(new UntouchedContext(), culture, value, typeof(InstanceDescriptor))!;
                Equal(typeof(FontStretch).GetMethod("FromOpenTypeStretch"), descriptor.MemberInfo);
                Equal(true, descriptor.IsComplete);
                Equal(width, descriptor.Arguments.Cast<object>().Single());
                Equal(value, descriptor.Invoke());
            }
            Equal(value, Calls.Read(null, null, Calls.Text(value)));
            Equal(value, Calls.Descriptor(value)!.Invoke());
        }
        Equal("Normal", Calls.Text(default));
    }

    [Test]
    public void UnsupportedDestinationsUseBaseConversion()
    {
        foreach (var destination in new[] { typeof(int), typeof(object), typeof(FontStretch) }) Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, Calls.Stretch(2), destination));
        foreach (var value in new object?[] { null, 1, "Expanded", new object() })
        {
            foreach (var destination in new[] { typeof(InstanceDescriptor), typeof(object) }) Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, value, destination));
            Equal(value?.ToString() ?? string.Empty, Calls.Write(new UntouchedContext(), null, value, typeof(string)));
        }
        foreach (var value in new object?[] { null, "Expanded", Calls.Stretch(7) }) Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(null, null, value, null)).ParamName);
    }

    [Test]
    public void DiscoveryAndNullableObliviousDeclarationMatchCanonicalSurface()
    {
        var converter = Calls.Discover();
        Equal(typeof(FontStretchConverter), converter.GetType());
        Equal(Calls.Stretch(2), converter.ConvertFromInvariantString("extraCondensed"));
        Equal("UltraExpanded", converter.ConvertToInvariantString(Calls.Stretch(9)));
        Equal(typeof(FontStretchConverter), Calls.Create().GetType());
        Equal(true, typeof(FontStretchConverter).IsSealed);
        Equal("System.Windows.FontStretchConverter", typeof(FontStretch).GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName);
        var expected = new Dictionary<string, string[]> { ["CanConvertFrom"] = ["td", "t"], ["CanConvertTo"] = ["context", "destinationType"], ["ConvertFrom"] = ["td", "ci", "value"], ["ConvertTo"] = ["context", "culture", "value", "destinationType"] };
        var nullability = new NullabilityInfoContext();
        foreach (var (name, parameterNames) in expected)
        {
            var method = typeof(FontStretchConverter).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single(m => m.Name == name);
            Equal(string.Join(",", parameterNames), string.Join(",", method.GetParameters().Select(p => p.Name)));
            foreach (var parameter in method.GetParameters()) Equal(NullabilityState.Unknown, nullability.Create(parameter).ReadState);
        }
    }

    private static void Equal(object? expected, object? actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class UntouchedContext : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
        public object? Instance => throw new InvalidOperationException("Unexpected context access");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
    }
}
