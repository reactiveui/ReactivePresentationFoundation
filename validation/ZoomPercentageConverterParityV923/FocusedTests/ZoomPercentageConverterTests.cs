using System.Globalization;
using System.Windows;
using System.Windows.Documents;

public sealed class ZoomPercentageConverterTests
{
    private readonly ZoomPercentageConverter converter = new();

    [Test]
    public void GenuineReferenceConsumer() => Equal("reference-converter-and-unset-identity-preserved", ZoomPercentageConverterReferenceCalls.Run());

    [Test]
    public void ForwardConversionUsesCurrentCultureAndRejectsUnsupportedValues()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Equal("12,35%", converter.Convert(12.345, typeof(string), new object(), CultureInfo.GetCultureInfo("en-US")));
            Equal("-12,5%", converter.Convert(-12.5, typeof(object), null!, null!));
            Equal("0%", converter.Convert(0.0, typeof(string), null!, null!));
            foreach (var value in new object?[] { null, 1, "12", new object(), DependencyProperty.UnsetValue })
                Unset(converter.Convert(value!, typeof(string), null!, null!));
            Unset(converter.Convert(1.0, null!, null!, null!));
            Unset(converter.Convert(1.0, typeof(int), null!, null!));
            foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Unset(converter.Convert(value, typeof(string), null!, null!));
                Equal(value, converter.Convert(value, typeof(double), null!, null!));
            }
            Equal(12.5, converter.Convert(12.5, typeof(double), null!, null!));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public void ReverseConversionCoversTypesNullsAndParsing()
    {
        Equal(17.0, Back(17));
        foreach (var value in new[] { -4.25, double.NaN, double.PositiveInfinity, double.NegativeInfinity }) Equal(value, Back(value));
        foreach (var value in new object?[] { null, 1L, 1m, true, new object(), DependencyProperty.UnsetValue, "", " ", "wrong", "12%%" }) Unset(Back(value));
        Unset(converter.ConvertBack(1, typeof(string), null!, null!));
        Unset(converter.ConvertBack(1, null!, null!, null!));
        Unset(converter.ConvertBack("12", typeof(double), null!, null!));
        Equal(12.0, Back("12"));
        Equal(12.5, Back(" 12.5% "));
        Equal(12.5, Back("12,5 %", CultureInfo.GetCultureInfo("fr-FR")));
        Equal(1234.5, Back("1,234.5%"));
        Equal(12.0, Back("12", CultureInfo.GetCultureInfo("en")));
        Unset(Back("12%", CultureInfo.GetCultureInfo("en")));
        Equal(double.NaN, Back("NaN"));
        Equal(double.PositiveInfinity, Back("1e9999"));
    }

    [Test]
    public void PercentPatternsPreserveCanonicalSingleCharacterRemoval()
    {
        for (var pattern = 0; pattern <= 3; pattern++)
        {
            var culture = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
            culture.NumberFormat.PercentPositivePattern = pattern;
            Equal(12.0, Back("12", culture));
            if (pattern <= 1) Equal(12.0, Back("12%", culture));
            else if (pattern == 2) Equal(12.0, Back("%12", culture));
            else Unset(Back("% 12", culture));
            Unset(Back(pattern == 2 ? "12%" : "%12", culture));
            culture.NumberFormat.PercentSymbol = "pct";
            Unset(Back(pattern == 2 ? "pct12" : "12pct", culture));
        }
        var empty = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        empty.NumberFormat.PercentSymbol = "";
        empty.NumberFormat.PercentPositivePattern = 2;
        Equal(2.0, Back("12", empty));
        Equal(12.0, Back("12", new MissingFormatCulture()));
    }

    [Test]
    public void ExpectedParseExceptionsReturnTheUnsetSentinel()
    {
        foreach (var exception in new Exception[] { new ArgumentOutOfRangeException(), new ArgumentNullException(), new FormatException(), new OverflowException() })
            Unset(Back("12", new ThrowingCulture(exception)));
        try { Back("12", new ThrowingCulture(new InvalidOperationException("propagate"))); }
        catch (InvalidOperationException error) when (error.Message == "propagate") { return; }
        throw new InvalidOperationException("Unexpected exceptions must propagate.");
    }

    private object Back(object? value, CultureInfo? culture = null) => converter.ConvertBack(value!, typeof(double), new object(), culture ?? CultureInfo.GetCultureInfo("en-US"));
    private static void Unset(object value)
    {
        if (!ReferenceEquals(value, DependencyProperty.UnsetValue)) throw new InvalidOperationException("Expected the DependencyProperty.UnsetValue singleton.");
    }
    private static void Equal(object expected, object actual)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected}; received {actual}.");
    }
    private sealed class ThrowingCulture(Exception error) : CultureInfo("en-US")
    {
        public override NumberFormatInfo NumberFormat { get => throw error; set => throw error; }
    }
    private sealed class MissingFormatCulture : CultureInfo
    {
        public MissingFormatCulture() : base("en-US") { }
        public override NumberFormatInfo NumberFormat { get => null!; set { } }
        public override object? GetFormat(Type? formatType) => CultureInfo.InvariantCulture.GetFormat(formatType);
    }
}
