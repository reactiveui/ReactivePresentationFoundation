using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

public sealed class MenuScrollingVisibilityConverterTests
{
    private readonly IMultiValueConverter converter = new MenuScrollingVisibilityConverter();

    [Test]
    public void GenuineReferenceConsumer() => Equal("reference-converter-and-unset-identity-preserved", MenuScrollingVisibilityConverterReferenceCalls.Run());

    [Test]
    public void ValidationIncludesEveryPositionAndPrecedesParsing()
    {
        Unset(converter.Convert(null!, null!, 0.0, null!));
        Unset(converter.Convert(Values(), null!, null!, null!));
        foreach (var length in new[] { 0, 1, 3, 5 }) Unset(converter.Convert(new object[length], null!, "bad", null!));
        foreach (var invalid in new object?[] { null, "0", 0, true, DependencyProperty.UnsetValue, Binding.DoNothing })
        {
            for (var i = 0; i < 4; i++)
            {
                var values = Values();
                values[i] = invalid!;
                Unset(converter.Convert(values, null!, "bad", null!));
            }
        }
        foreach (var invalid in new object[] { 0, true, new object(), DependencyProperty.UnsetValue }) Unset(converter.Convert(Values(), null!, invalid, null!));
    }

    [Test]
    public void VisibilityAndZeroRangeShortCircuitInSourceOrder()
    {
        foreach (var visibility in new[] { Visibility.Hidden, Visibility.Collapsed, (Visibility)42 })
            Equal(Visibility.Collapsed, Call(0, 200, 100, "bad", visibility));
        Equal(Visibility.Visible, Call(0, 100, 100, 0.0));
        Equal(Visibility.Visible, Call(0, double.PositiveInfinity, double.PositiveInfinity, 0.0));
        ThrowsFormat(() => Call(0, 100, 100, "bad"));
        Equal(Visibility.Visible, converter.Convert(Values(), typeof(int), 50.0, null!));
    }

    [Test]
    public void ClampsPercentAndUsesExactRelativeTolerance()
    {
        Equal(Visibility.Collapsed, Call(-1, 200, 100, 0.0));
        Equal(Visibility.Collapsed, Call(101, 200, 100, 100.0));
        Equal(Visibility.Collapsed, Call(50, 200, 100, 50.0));
        Equal(Visibility.Collapsed, Call(50, 200, 100, Math.BitIncrement(50.0)));
        Equal(Visibility.Visible, Call(50, 200, 100, 50.00001));
        Equal(Visibility.Visible, Call(50, 200, 100, 49.99999));
        Equal(Visibility.Collapsed, Call(-50, 100, 200, 50.0));
        Equal(Visibility.Collapsed, Call(double.MaxValue, 200, 100, 100.0));
        Equal(Visibility.Collapsed, Call(double.NegativeInfinity, 200, 100, 0.0));
        Equal(Visibility.Collapsed, Call(double.PositiveInfinity, 200, 100, 100.0));
        Equal(Visibility.Collapsed, Call(double.Epsilon, 200, 100, 0.0));
        foreach (var target in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) Equal(Visibility.Visible, Call(0, 200, 100, target));
        for (var index = 1; index < 4; index++)
        {
            var values = Values(); values[index] = double.NaN;
            Equal(Visibility.Visible, converter.Convert(values, null!, 0.0, null!));
        }
    }

    [Test]
    public void ParsingIsInvariantAndFormatFailuresComeFromBcl()
    {
        var prior = CultureInfo.CurrentCulture;
        try
        {
            foreach (var name in new[] { "en-US", "fr-FR", "de-DE", "ja-JP", "ar-SA", "cs-CZ", "es-ES", "it-IT", "ko-KR", "pl-PL", "pt-BR", "ru-RU", "tr-TR", "zh-CN", "zh-TW" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                Equal(Visibility.Collapsed, Call(12.5, 200, 100, " 12.5 "));
                Equal(Visibility.Visible, Call(0, 200, 100, "1e9999"));
                Equal(Visibility.Visible, Call(0, 200, 100, "NaN"));
                Equal(Visibility.Collapsed, Call(100, 200, 100, "1,00"));
                foreach (var text in new[] { "", "bad", "12%" })
                {
                    string expected;
                    try { double.Parse(text, NumberFormatInfo.InvariantInfo); throw new InvalidOperationException(); }
                    catch (FormatException error) { expected = error.Message; }
                    try { Call(0, 200, 100, text); throw new InvalidOperationException(); }
                    catch (FormatException error) { Equal(expected, error.Message); }
                }
            }
        }
        finally { CultureInfo.CurrentCulture = prior; }
    }

    [Test]
    public void ConvertBackAlwaysAllocatesOneSharedSentinel()
    {
        var first = converter.ConvertBack(null!, null!, null!, null!);
        var second = converter.ConvertBack(new object(), [typeof(int), typeof(string)], "bad", CultureInfo.InvariantCulture);
        Equal(1, first.Length); Equal(1, second.Length);
        if (ReferenceEquals(first, second) || !ReferenceEquals(first[0], Binding.DoNothing) || !ReferenceEquals(second[0], Binding.DoNothing)) throw new InvalidOperationException("ConvertBack identity mismatch.");
    }

    private static object[] Values() => [Visibility.Visible, 0.0, 200.0, 100.0];
    private object Call(double offset, double extent, double viewport, object parameter, Visibility visibility = Visibility.Visible) => converter.Convert([visibility, offset, extent, viewport], null!, parameter, CultureInfo.GetCultureInfo("fr-FR"));
    private static void Equal(object expected, object actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected}, actual {actual}"); }
    private static void Unset(object actual) { if (!ReferenceEquals(actual, DependencyProperty.UnsetValue)) throw new InvalidOperationException("Unset identity mismatch."); }
    private static void ThrowsFormat(Action action) { try { action(); } catch (FormatException) { return; } throw new InvalidOperationException("Expected FormatException."); }
}
