using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using FontWeightValueParity.Genuine;
namespace FontWeightValueParity.Contracts;
[NotInParallel]
public sealed class Contracts
{
    static Contracts() => RuntimeGuard.Verify();
    private static readonly string[] PropertyNames = ["Thin", "ExtraLight", "UltraLight", "Light", "Normal", "Regular", "Medium", "DemiBold", "SemiBold", "Bold", "ExtraBold", "UltraBold", "Black", "Heavy", "ExtraBlack", "UltraBlack"];
    private static readonly int[] PropertyWeights = [100, 200, 200, 300, 400, 400, 500, 600, 600, 700, 800, 800, 900, 900, 950, 950];
    private static readonly Dictionary<int, string> Names = new() { [100] = "Thin", [200] = "ExtraLight", [300] = "Light", [400] = "Normal", [500] = "Medium", [600] = "SemiBold", [700] = "Bold", [800] = "ExtraBold", [900] = "Black", [950] = "ExtraBlack" };
    [Test]
    public void EveryOpenTypeValuePreservesFactoryHashNameAndBinaryCalls()
    {
        Require(default(FontWeight).ToOpenTypeWeight() == 400 && Calls.OpenType(Calls.Default()) == 400);
        Require(default(FontWeight) == FontWeights.Normal && new FontWeight() == FontWeights.Regular);
        foreach (var number in Enumerable.Range(1, 999))
        {
            var weight = FontWeight.FromOpenTypeWeight(number);
            var binary = Calls.Create(number);
            var text = Names.GetValueOrDefault(number, number.ToString(CultureInfo.CurrentCulture));
            Require(weight.ToOpenTypeWeight() == number && Calls.OpenType(binary) == number);
            Require(weight.GetHashCode() == number && Calls.Hash(binary) == number);
            Require(weight == binary && weight.ToString() == text && Calls.Text(binary) == text);
            Require(((IFormattable)weight).ToString("bad format", CultureInfo.InvariantCulture) == text);
        }
    }
    [Test]
    public void FactoryRejectsBothRangeEndsAndExtremeIntegers()
    {
        foreach (var number in new[] { int.MinValue, -400, -1, 0, 1000, int.MaxValue })
        foreach (var binary in new[] { false, true })
        {
            try { _ = binary ? Calls.Create(number) : FontWeight.FromOpenTypeWeight(number); throw new InvalidOperationException("Missing range failure."); }
            catch (ArgumentOutOfRangeException e) { Require(e.ParamName == "weightValue" && Equals(e.ActualValue, number) && e.Data.Count == 0); }
        }
    }
    [Test]
    public void ComparisonReturnsNumericalDifferenceAndAllOperatorsAgree()
    {
        foreach (var leftNumber in Enumerable.Range(1, 999))
        foreach (var rightNumber in new[] { 1, 200, 400, 700, 950, 999, leftNumber })
        {
            var left = FontWeight.FromOpenTypeWeight(leftNumber); var right = FontWeight.FromOpenTypeWeight(rightNumber); var difference = leftNumber - rightNumber;
            Require(FontWeight.Compare(left, right) == difference);
            Require((left == right) == (difference == 0) && (left != right) == (difference != 0));
            Require((left < right) == (difference < 0) && (left <= right) == (difference <= 0));
            Require((left > right) == (difference > 0) && (left >= right) == (difference >= 0));
            Require(left.Equals(right) == (difference == 0) && left.Equals((object)right) == (difference == 0));
            Require(Calls.Compare(left, right) == (difference, difference == 0, difference != 0, difference < 0, difference <= 0, difference > 0, difference >= 0, difference == 0));
            Require(Calls.ObjectEquals(left, right) == (difference == 0));
        }
        foreach (var other in new object?[] { null, "Normal", 400, 400d, new object(), DayOfWeek.Monday }) Require(!default(FontWeight).Equals(other) && !Calls.ObjectEquals(default, other));
    }
    [Test]
    public void AliasesPreserveCanonicalNamesAndOpenTypeValues()
    {
        var standard = Calls.Standard();
        for (var index = 0; index < PropertyNames.Length; index++)
        {
            var value = (FontWeight)typeof(FontWeights).GetProperty(PropertyNames[index])!.GetValue(null)!;
            Require(value.ToOpenTypeWeight() == PropertyWeights[index] && standard[index] == value && value.ToString() == Names[PropertyWeights[index]]);
        }
    }
    [Test]
    public void FormattableIgnoresFormatAndConsultsProviderOnlyForNumericWeights()
    {
        var prior = CultureInfo.CurrentCulture;
        var provider = new RecordingProvider();
        try
        {
            foreach (var cultureName in new[] { "", "fr-FR", "ar-SA" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                foreach (var number in new[] { 1, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950, 999 })
                foreach (var format in new string?[] { null, "", "X", "D9", "invalid" })
                {
                    var weight = FontWeight.FromOpenTypeWeight(number); var named = Names.TryGetValue(number, out var name);
                    var expected = named ? name! : number.ToString(CultureInfo.CurrentCulture);
                    Require(weight.ToString() == expected && Calls.Format(weight, format, null) == expected);
                    provider.Calls = 0;
                    _ = number.ToString(provider);
                    var numericCalls = provider.Calls;
                    provider.Calls = 0;
                    Require(((IFormattable)weight).ToString(format, provider) == expected);
                    Require(provider.Calls == (named ? 0 : numericCalls));
                    provider.Calls = 0;
                    Require(Calls.Format(weight, format, provider) == expected && provider.Calls == (named ? 0 : numericCalls));
                }
            }
        }
        finally { CultureInfo.CurrentCulture = prior; }
    }
    [Test]
    public void DeclarationNullabilityLayoutAndConverterConstructorMatchCanonical()
    {
        var type = typeof(FontWeight);
        Require(type.IsPublic && type.IsValueType && type.IsSealed && type.IsLayoutSequential && Marshal.SizeOf<FontWeight>() == sizeof(int));
        Require(type.GetInterfaces().SequenceEqual([typeof(IFormattable)]));
        var converter = type.GetCustomAttributesData().Single(a => a.AttributeType == typeof(TypeConverterAttribute));
        Require(converter.Constructor.GetParameters().Single().ParameterType == typeof(Type) && (Type)converter.ConstructorArguments.Single().Value! == typeof(FontWeightConverter));
        Require(type.GetCustomAttribute<LocalizabilityAttribute>()!.Category == LocalizationCategory.None);
        Require(!type.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"));
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Require(methods.Length == 13 && methods.All(m => m.GetCustomAttributesData().Count == 0));
        var nullability = new NullabilityInfoContext();
        Require(nullability.Create(type.GetMethod("Equals", [typeof(object)])!.GetParameters().Single()).ReadState == NullabilityState.Unknown);
        Require(nullability.Create(type.GetMethod("ToString")!.ReturnParameter).ReadState == NullabilityState.Unknown);
        Require(type.GetMethod("Equals", [typeof(object)])!.GetParameters().Single().Name == "obj");
        foreach (var method in methods.Where(m => m.Name.StartsWith("op_", StringComparison.Ordinal) || m.Name == "Compare")) Require(method.GetParameters().Select(p => p.Name).SequenceEqual(["left", "right"]));
        Require(type.GetMethod("FromOpenTypeWeight")!.GetParameters().Single().Name == "weightValue");
        Require(typeof(FontWeights).GetProperties().Select(p => p.Name).Order().SequenceEqual(PropertyNames.Order()));
        Require(typeof(FontWeights).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 16);
    }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("FontWeight value parity failed."); }
    private sealed class RecordingProvider : IFormatProvider
    {
        public int Calls { get; set; }
        public object? GetFormat(Type? formatType) { Require(formatType == typeof(NumberFormatInfo)); Calls++; return CultureInfo.InvariantCulture.NumberFormat; }
    }
}
