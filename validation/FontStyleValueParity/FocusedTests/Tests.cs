using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using FontStyleValueParityValidation;

public sealed class Tests
{
    [Test]
    public void ExecutionUsesFrozenActorAndUnchangedCanonicalCaller()
    {
        var actor = Environment.GetEnvironmentVariable("FONT_STYLE_ACTOR_ROOT") ?? throw new InvalidOperationException("FONT_STYLE_ACTOR_ROOT is required.");
        var records = Environment.GetEnvironmentVariable("FONT_STYLE_RECORDS") ?? throw new InvalidOperationException("FONT_STYLE_RECORDS is required.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        var product = typeof(FontStyle).Assembly;
        var caller = typeof(Calls).Assembly;
        var actorDll = Path.Combine(actor, "PresentationCore.dll");
        var actorPdb = Path.Combine(actor, "PresentationCore.pdb");
        manifest.VerifyOriginalsDuringCollection();
        manifest.VerifyLoaded("loaded-dll", product);
        manifest.VerifyLoaded("loaded-caller", caller);
        var frozenCaller = File.ReadAllLines(Path.Combine(records, "frozen-caller.sha256"))[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        Require(manifest.Find("canonical-caller").Sha256 == frozenCaller, "canonical caller DLL remains unchanged");
        File.WriteAllText(Path.Combine(records, "execution-inputs.json"), JsonSerializer.Serialize(new
        {
            actorDll,
            actorDllSha256 = manifest.Find("actor-dll").Sha256,
            actorPdb,
            actorPdbSha256 = manifest.Find("actor-pdb").Sha256,
            loadedProduct = product.Location,
            productMvid = product.ManifestModule.ModuleVersionId,
            loadedCaller = caller.Location,
            callerSha256 = frozenCaller,
            callerMvid = caller.ManifestModule.ModuleVersionId,
            runtimeOracleClaim = false
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void AllPublicValuesHaveCanonicalNamesHashesAndLayout()
    {
        var values = Calls.Values();
        string[] names = ["Normal", "Normal", "Normal", "Oblique", "Italic"];
        int[] hashes = [0, 0, 0, 1, 2];
        for (var index = 0; index < values.Length; index++)
        {
            Require(Calls.Text(values[index]) == names[index], "public name");
            Require(Calls.Hash(values[index]) == hashes[index], "canonical storage hash");
        }
        Require(Calls.ManagedSize() == sizeof(int), "managed layout");
        Require(Calls.NativeSize() == sizeof(int), "native layout");
        Require(typeof(FontStyle).IsLayoutSequential, "sequential layout");
    }

    [Test]
    public void EqualityOperatorsTypedAndBoxedEqualityAgreeForEveryPair()
    {
        var values = Calls.Values();
        for (var left = 0; left < values.Length; left++)
        {
            for (var right = 0; right < values.Length; right++)
            {
                var expected = left < 3 && right < 3 || left == right;
                Require(Calls.Equal(values[left], values[right]) == expected, "operator equality");
                Require(Calls.Unequal(values[left], values[right]) != expected, "operator inequality");
                Require(Calls.TypedEqual(values[left], values[right]) == expected, "typed equality");
                Require(Calls.BoxedEqual(values[left], values[right]) == expected, "boxed equality");
                if (expected) Require(Calls.Hash(values[left]) == Calls.Hash(values[right]), "equal hash");
            }
            Require(!Calls.BoxedEqual(values[left], null), "null differs");
            Require(!Calls.BoxedEqual(values[left], "Normal"), "string differs");
            Require(!Calls.BoxedEqual(values[left], Calls.Hash(values[left])), "underlying int differs");
            Require(!Calls.BoxedEqual(values[left], new object()), "object differs");
        }
    }

    [Test]
    public void FormattingIgnoresFormatAndProviderForEveryStyle()
    {
        CultureInfo[] cultures = [CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("ar-SA")];
        foreach (var style in Calls.Values())
        {
            foreach (var format in new string?[] { null, "", "G", "unrecognized {format}" })
            {
                Require(Calls.Formatted(style, format, null) == Calls.Text(style), "null provider");
                Require(Calls.Formatted(style, format, new ThrowingProvider()) == Calls.Text(style), "ignored provider");
                foreach (var culture in cultures)
                    Require(Calls.Formatted(style, format, culture) == Calls.Text(style), "culture independent name");
            }
            foreach (var culture in cultures)
                Require(Calls.Composite(style, culture) == "[" + Calls.Text(style) + "]", "composite formatting");
        }
    }

    [Test]
    public void PublicSurfaceMatchesCanonicalNonRecordValue()
    {
        Require(typeof(FontStyle).GetInterfaces().SequenceEqual([typeof(IFormattable)]), "sole canonical interface");
        Require(!typeof(FontStyle).IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute)), "canonical mutable declaration");
        Require(typeof(FontStyle).GetConstructors().Length == 0, "no public custom constructor");
        Require(typeof(FontStyle).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "no generated property");
        Require(typeof(FontStyle).GetMethod("ToString", [typeof(string), typeof(IFormatProvider)]) is null, "formatting explicit only");
        var localization = typeof(FontStyle).GetCustomAttribute<LocalizabilityAttribute>();
        Require(localization?.Category == LocalizationCategory.None, "canonical localization");
        var converter = typeof(FontStyle).GetCustomAttribute<System.ComponentModel.TypeConverterAttribute>();
        Require(converter?.ConverterTypeName == typeof(FontStyleConverter).AssemblyQualifiedName, "type constructor identifies actual converter");
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    private sealed class ThrowingProvider : IFormatProvider
    {
        public object? GetFormat(Type? formatType) => throw new InvalidOperationException("FontStyle must ignore the provider.");
    }
}
