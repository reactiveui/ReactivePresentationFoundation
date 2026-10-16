using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using GridLengthValueParity.Genuine;
namespace GridLengthValueParity.Contracts;
[NotInParallel]
public sealed class Contracts
{
    private static double[] Finite => [0d, -0d, 1d, -1d, 1.5d, -1.5d, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, int.MaxValue, int.MinValue, (double)int.MaxValue + 1, (double)int.MinValue - 1, Math.BitIncrement(1d), Math.BitDecrement(1d)];
    private static GridUnitType[] Modes => [GridUnitType.Auto, GridUnitType.Pixel, GridUnitType.Star];
    [Test]
    public void FiniteConstructorsPreserveSignedValuesAndAutomaticNormalization()
    {
        foreach (var value in Finite) foreach (var mode in Modes)
        {
            var direct = new GridLength(value, mode);
            var binary = Calls.Create(value, mode);
            Require(Calls.Describe(direct) == Calls.Describe(binary));
            Require(direct.GridUnitType == mode && direct.IsAuto == (mode == GridUnitType.Auto) && direct.IsStar == (mode == GridUnitType.Star) && direct.IsAbsolute == (mode == GridUnitType.Pixel));
            Require(BitConverter.DoubleToInt64Bits(direct.Value) == BitConverter.DoubleToInt64Bits(mode == GridUnitType.Auto ? 1d : value));
            var hashValue = mode == GridUnitType.Auto ? 0d : value;
            Require(direct.GetHashCode() == unchecked((int)hashValue + (int)mode));
            Require(direct.ToString() == (mode == GridUnitType.Auto ? "Auto" : mode == GridUnitType.Star && Math.Abs(value - 1D) < 2.2204460492503131e-15 ? "*" : value.ToString(CultureInfo.InvariantCulture) + (mode == GridUnitType.Star ? "*" : "")));
        }
        foreach (var value in Finite)
        {
            var direct = new GridLength(value);
            Require(Calls.Describe(direct) == Calls.Describe(Calls.Pixels(value)));
            Require(direct.GridUnitType == GridUnitType.Pixel && BitConverter.DoubleToInt64Bits(direct.Value) == BitConverter.DoubleToInt64Bits(value));
        }
        Require(default(GridLength) == GridLength.Auto && Calls.Default() == Calls.Auto());
        Require(Calls.Describe(default) == (1d, GridUnitType.Auto, false, true, false, 0, "Auto"));
    }
    [Test]
    public void ConstructorFailuresRetainPrecedenceAndExceptionData()
    {
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1d, 0d })
        foreach (var mode in new[] { int.MinValue, -1, 0, 1, 2, 3, int.MaxValue })
        {
            if (double.IsFinite(value) && mode is >= 0 and <= 2) continue;
            var message = double.IsNaN(value) ? "'value' parameter cannot be NaN." : double.IsInfinity(value) ? "'value' parameter cannot be Infinity." : "'type' parameter is not valid. Valid values are GridUnitType.Auto, GridUnitType.Pixel, or GridUnitType.Star.";
            CheckFailure(() => new GridLength(value, (GridUnitType)mode), message);
            CheckFailure(() => Calls.Create(value, (GridUnitType)mode), message);
        }
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            var message = double.IsNaN(value) ? "'value' parameter cannot be NaN." : "'value' parameter cannot be Infinity.";
            CheckFailure(() => new GridLength(value), message);
            CheckFailure(() => Calls.Pixels(value), message);
        }
    }
    [Test]
    public void EqualityUsesTheSignedNumericValueAndSizingMode()
    {
        foreach (var leftValue in Finite) foreach (var rightValue in Finite) foreach (var leftMode in Modes) foreach (var rightMode in Modes)
        {
            var left = new GridLength(leftValue, leftMode); var right = new GridLength(rightValue, rightMode);
            var expected = leftMode == rightMode && (leftMode == GridUnitType.Auto || leftValue == rightValue);
            Require(left.Equals(right) == expected && left.Equals((object)right) == expected && (left == right) == expected && (left != right) != expected);
            Require(Calls.Compare(left, right) == (expected, expected, expected, !expected) && Calls.Equatable(left, right) == expected);
            if (expected) Require(left.GetHashCode() == right.GetHashCode());
        }
        foreach (var other in new object?[] {null, new object(), 1d, "Auto", DayOfWeek.Monday}) Require(!default(GridLength).Equals(other) && !Calls.CompareObject(default, other!));
    }
    [Test]
    public void StringFormattingIgnoresCurrentCulture()
    {
        var prior = CultureInfo.CurrentCulture;
        try { foreach (var name in new[] { "", "fr-FR", "de-DE", "ar-SA" }) { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name); Require(new GridLength(1.5, GridUnitType.Star).ToString() == "1.5*" && Calls.Describe(new GridLength(-1.5)).text == "-1.5"); } }
        finally { CultureInfo.CurrentCulture = prior; }
    }
    [Test]
    public void StarStringNormalizesOnlyWeightsWithinTheObservedOneTolerance()
    {
        for (var step = -16; step <= 16; step++)
        {
            var value = 1D + step * 2.2204460492503131e-16;
            var length = new GridLength(value, GridUnitType.Star);
            var expected = step is > -10 and < 10 ? "*" : value.ToString(CultureInfo.InvariantCulture) + "*";
            Require(length.ToString() == expected && Calls.Describe(length).text == expected);
            Require(length.Equals(new GridLength(1D, GridUnitType.Star)) == (step == 0));
        }
    }
    [Test]
    public void PublicDeclarationAndNullabilityMatchCanonicalContract()
    {
        var type = typeof(GridLength);
        Require(type.IsPublic && type.IsValueType && type.IsSealed && type.IsLayoutSequential);
        Require(type.GetInterfaces().SequenceEqual([typeof(IEquatable<GridLength>)]));
        Require(type.GetCustomAttributesData().Single().AttributeType == typeof(TypeConverterAttribute));
        Require(type.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName == typeof(GridLengthConverter).AssemblyQualifiedName);
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(p => p.Name).Order().SequenceEqual(new[] {"Auto", "GridUnitType", "IsAbsolute", "IsAuto", "IsStar", "Value"}.Order()));
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Require(methods.Length == 12 && methods.All(m => m.GetCustomAttributesData().Count == 0));
        var objEquals = type.GetMethod("Equals", [typeof(object)])!;
        Require(objEquals.GetParameters()[0].Name == "oCompare" && new NullabilityInfoContext().Create(objEquals.GetParameters()[0]).ReadState == NullabilityState.Unknown);
        Require(type.GetMethod("Equals", [type])!.GetParameters()[0].Name == "gridLength");
        foreach (var name in new[] {"op_Equality", "op_Inequality"}) Require(type.GetMethod(name)!.GetParameters().Select(p => p.Name).SequenceEqual(["gl1", "gl2"]));
        Require(new NullabilityInfoContext().Create(type.GetMethod("ToString")!.ReturnParameter).ReadState == NullabilityState.Unknown);
        Require(Enum.GetValues<GridUnitType>().SequenceEqual(Modes) && Enum.GetUnderlyingType(typeof(GridUnitType)) == typeof(int));
    }
    private static void CheckFailure(Action action, string message)
    {
        try { action(); throw new InvalidOperationException("Missing constructor failure."); }
        catch (ArgumentException e) { Require(e.GetType() == typeof(ArgumentException) && e.ParamName is null && e.Message == message && e.Data.Count == 0); }
    }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("GridLength parity contract failed."); }
}
