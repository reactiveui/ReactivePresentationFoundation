using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using FontStretchValueParityValidation;

public sealed class Contracts
{
    private static readonly string[] Names = ["UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded"];

    [Test]
    public void ActorIdentityMatchesIndependentPrelaunchReceipt()
    {
        var actor = typeof(FontStretch).Assembly;
        Equal(Environment.GetEnvironmentVariable("FONT_STRETCH_EXPECTED_ACTOR_PATH"), actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("FONT_STRETCH_EXPECTED_MVID")!), actor.ManifestModule.ModuleVersionId);
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("FONT_STRETCH_EXECUTION_RECEIPT")!));
        Equal(Environment.GetEnvironmentVariable("FONT_STRETCH_ORIGINAL_SHA256"), receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString());
        if (Environment.GetEnvironmentVariable("FONT_STRETCH_COVERAGE") != "1") Equal(Environment.GetEnvironmentVariable("FONT_STRETCH_ORIGINAL_SHA256"), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
    }

    [Test]
    public void EveryNamedValueAndNormalAliasHasExpectedWidthHashAndPhysicalStorage()
    {
        Equal(4, Calls.ManagedSize());
        Equal(4, Calls.NativeSize());
        var named = Calls.NamedValues();
        Equal(9, named.Length);
        for (var index = 0; index < named.Length; index++)
        {
            var width = index + 1;
            Equal(width, Calls.Width(named[index]));
            Equal(width, Calls.Hash(named[index]));
            Equal(width - 5, Calls.OffsetStorage(named[index]));
            Equal(Calls.Create(width), named[index]);
        }
        foreach (var normal in Calls.NormalValues())
        {
            Equal(5, Calls.Width(normal));
            Equal(5, Calls.Hash(normal));
            Equal(0, Calls.OffsetStorage(normal));
            Equal("Normal", Calls.Text(normal));
        }
    }

    [Test]
    public void ComparisonUsesExactWidthDifferenceAndAllOperatorsAgreeForEveryPair()
    {
        for (var leftWidth = 1; leftWidth <= 9; leftWidth++)
        {
            for (var rightWidth = 1; rightWidth <= 9; rightWidth++)
            {
                var left = Calls.Create(leftWidth);
                var right = Calls.Create(rightWidth);
                Equal(leftWidth - rightWidth, Calls.Compare(left, right));
                Equal(leftWidth == rightWidth, Calls.Equal(left, right));
                Equal(leftWidth != rightWidth, Calls.Unequal(left, right));
                Equal(leftWidth < rightWidth, Calls.Less(left, right));
                Equal(leftWidth <= rightWidth, Calls.LessOrEqual(left, right));
                Equal(leftWidth > rightWidth, Calls.Greater(left, right));
                Equal(leftWidth >= rightWidth, Calls.GreaterOrEqual(left, right));
                Equal(leftWidth == rightWidth, Calls.TypedEqual(left, right));
                Equal(leftWidth == rightWidth, Calls.BoxedEqual(left, right));
            }
        }
    }

    [Test]
    public void ObjectEqualityRejectsNullAndOtherTypesAndSupportsManagedCollections()
    {
        foreach (var value in Calls.NamedValues())
        {
            foreach (var other in new object?[] { null, Calls.Width(value), Names[Calls.Width(value) - 1], new object(), FontWeights.Normal }) Equal(false, Calls.BoxedEqual(value, other));
        }
        var set = new HashSet<FontStretch>(Calls.NamedValues());
        foreach (var normal in Calls.NormalValues()) Equal(false, set.Add(normal));
        Equal(9, set.Count);
        var dictionary = Calls.NamedValues().ToDictionary(Calls.Hash, Calls.Text);
        Equal("Normal", dictionary[Calls.Hash(default)]);
    }

    [Test]
    public void FormattingAlwaysUsesCanonicalNamesAndIgnoresFormatAndProvider()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("fr-FR") })
            {
                CultureInfo.CurrentCulture = culture;
                for (var width = 1; width <= 9; width++)
                {
                    var value = Calls.Create(width);
                    Equal(Names[width - 1], Calls.Text(value));
                    Equal("[" + Names[width - 1] + "]", Calls.Composite(value, culture));
                    foreach (var format in new string?[] { null, "", "G", "D99", "unsupported", "\0" })
                    {
                        foreach (var provider in new IFormatProvider?[] { null, culture, new UntouchedProvider() }) Equal(Names[width - 1], Calls.Formatted(value, format, provider));
                    }
                }
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public void FactoryRejectsBothRangeEdgesWithCanonicalParameterAndActualValue()
    {
        foreach (var width in new[] { int.MinValue, -1, 0, 10, int.MaxValue })
        {
            var error = Throws<ArgumentOutOfRangeException>(() => Calls.Create(width));
            Equal("stretchValue", error.ParamName);
            Equal(width, error.ActualValue);
        }
        Equal(1, Calls.Width(Calls.Create(1)));
        Equal(9, Calls.Width(Calls.Create(9)));
    }

    [Test]
    public void DeclarationDiscoveryAndReferenceNullabilityMatchCanonicalContract()
    {
        var type = typeof(FontStretch);
        Equal("System.IFormattable", string.Join(",", type.GetInterfaces().Select(t => t.FullName)));
        Equal(false, type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute)));
        Equal(0, type.GetConstructors().Length);
        Equal(0, type.GetProperties().Length);
        Equal(typeof(FontStretchConverter), TypeDescriptor.GetConverter(type).GetType());
        var attribute = type.CustomAttributes.Single(a => a.AttributeType == typeof(TypeConverterAttribute));
        Equal(typeof(Type), attribute.Constructor.GetParameters().Single().ParameterType);
        Equal(typeof(FontStretchConverter), attribute.ConstructorArguments.Single().Value);
        Equal(LocalizationCategory.None, type.GetCustomAttribute<LocalizabilityAttribute>()!.Category);
        var nullability = new NullabilityInfoContext();
        var boxedEquals = type.GetMethod("Equals", [typeof(object)])!;
        Equal("obj", boxedEquals.GetParameters().Single().Name);
        Equal(NullabilityState.Unknown, nullability.Create(boxedEquals.GetParameters().Single()).ReadState);
        var formatted = type.GetInterfaceMap(typeof(IFormattable)).TargetMethods.Single();
        Equal(true, formatted.IsPrivate);
        Equal("format,provider", string.Join(",", formatted.GetParameters().Select(p => p.Name)));
        foreach (var parameter in formatted.GetParameters()) Equal(NullabilityState.Unknown, nullability.Create(parameter).ReadState);
    }

    private static void Equal(object? expected, object? actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class UntouchedProvider : IFormatProvider
    {
        public object? GetFormat(Type? formatType) => throw new InvalidOperationException("The provider must not be consulted.");
    }
}
