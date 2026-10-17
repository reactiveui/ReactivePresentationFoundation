using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;
using System.Windows.Media.Animation;

public static class Scenarios
{
    private static void Check(bool value) { if (!value) throw new InvalidDataException("KeySpline contract mismatch"); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidDataException("Expected " + typeof(T).Name);
    }

    public static void Verify()
    {
        VerifyLocalizedDiagnostics();
        var spline = new KeySpline();
        Check(spline.ControlPoint1 == new Point(0, 0) && spline.ControlPoint2 == new Point(1, 1));
        foreach (var x in new[] { -2.0, 0, .25, 1, 2, double.PositiveInfinity })
            Check(spline.GetSplineProgress(x) == x);
        Check(double.IsNaN(spline.GetSplineProgress(double.NaN)));
        int changes = 0;
        spline.Changed += (_, _) => changes++;
        spline.ControlPoint1 = new Point(0, 0);
        spline.ControlPoint2 = new Point(1, 1);
        Check(changes == 0);
        spline.ControlPoint1 = new Point(.25, -.5);
        spline.ControlPoint2 = new Point(.75, 1.5);
        Check(changes == 2);
        foreach (double invalid in new[] { -.01, 1.01, double.NaN, double.NegativeInfinity, double.PositiveInfinity })
        {
            Throws<ArgumentException>(() => new KeySpline(invalid, 0, 1, 1));
            Throws<ArgumentException>(() => new KeySpline(0, 0, invalid, 1));
            Throws<ArgumentException>(() => spline.ControlPoint1 = new Point(invalid, 0));
            Throws<ArgumentException>(() => spline.ControlPoint2 = new Point(invalid, 1));
        }
        foreach (var clone in new[] { spline.Clone(), spline.CloneCurrentValue(), spline.GetAsFrozen(), spline.GetCurrentValueAsFrozen() })
        {
            var value = (KeySpline)clone;
            Check(value.ControlPoint1 == spline.ControlPoint1 && value.ControlPoint2 == spline.ControlPoint2);
            Check(Math.Abs(value.GetSplineProgress(.5) - .5) < .003);
        }
        spline.ControlPoint1 = new Point(0, 0);
        spline.ControlPoint2 = new Point(1, 1);
        Check(spline.GetSplineProgress(.3) == .3);
        var converter = new KeySplineConverter();
        Check(converter.CanConvertFrom(null, typeof(string)) && !converter.CanConvertFrom(null, typeof(int)));
        Check(!converter.CanConvertFrom(null, null!));
        Check(converter.CanConvertTo(null, typeof(string)) && converter.CanConvertTo(null, typeof(InstanceDescriptor)));
        Check(!converter.CanConvertTo(null, typeof(int)) && !converter.CanConvertTo(null, null));
        Throws<NotSupportedException>(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!));
        foreach (object invalid in new object[] { 123, "", " ", "0,0,1", ",0,0,1", "0,,0,1,1", "0,0,1,1," })
            Throws<InvalidOperationException>(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, invalid));
        Throws<FormatException>(() => converter.ConvertFromInvariantString("x,0,1,1"));
        Throws<ArgumentException>(() => converter.ConvertFromInvariantString("2,0,1,1"));
        foreach (string text in new[] { "0,0,1,1", " 0  0 1 1 ", "0, 0, 1, 1 extra", "0,0,1,1,2" })
            Check(((KeySpline)converter.ConvertFromInvariantString(text)!).ControlPoint2 == new Point(1, 1));
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("en-US") })
        {
            var value = new KeySpline(.2, .3, .8, .9);
            string text = (string)converter.ConvertTo(null, culture, value, typeof(string))!;
            Check(((KeySpline)converter.ConvertFrom(null, culture, text)!).ControlPoint1 == value.ControlPoint1);
            Check(value.ToString(culture) == ((IFormattable)value).ToString("F8", culture));
            Check(value.ToString().Length > 0);
            var descriptor = (InstanceDescriptor)converter.ConvertTo(null, culture, value, typeof(InstanceDescriptor))!;
            Check(((KeySpline)descriptor.Invoke()!).ControlPoint2 == value.ControlPoint2);
        }
        Check((string)converter.ConvertTo(null, null, spline, typeof(string))! == "0,0,1,1");
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, spline, typeof(int)));
        Throws<ArgumentNullException>(() => converter.ConvertTo(null, null, spline, null!));
        Throws<NotSupportedException>(() => converter.ConvertTo(null, null, new object(), typeof(int)));
        Check((string)converter.ConvertTo(null, null, null, typeof(string))! == "");
        Exception? crossThread = null;
        var thread = new Thread(() => { try { spline.GetSplineProgress(.5); } catch (Exception e) { crossThread = e; } });
        thread.Start(); thread.Join();
        Check(crossThread is InvalidOperationException);
        spline.Freeze();
        Throws<InvalidOperationException>(() => spline.ControlPoint1 = new Point(0, 0));
        crossThread = null;
        thread = new Thread(() => { try { Check(spline.GetSplineProgress(.5) == .5); Check(spline.ControlPoint1 == new Point(0,0)); } catch (Exception e) { crossThread = e; } });
        thread.Start(); thread.Join();
        Check(crossThread is null);

        // Degenerate derivatives, clamped Newton steps, endpoints, out of range and NaN input.
        foreach (var points in new[] { (0.0, 0.0), (1.0, 1.0), (1.0, 0.0), (0.0, 1.0), (.01, .99), (.99, .01) })
        {
            var value = new KeySpline(points.Item1, .1, points.Item2, .9);
            foreach (double x in new[] { 0.0, 1, .5, .0000001, .9999999, .2, .8, -1, 2, double.NegativeInfinity, double.PositiveInfinity, double.NaN })
                _ = value.GetSplineProgress(x);
        }
        foreach (double y in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity })
            _ = new KeySpline(0, y, 1, y).GetSplineProgress(.5);
    }

    public static void Dump()
    {
        VerifyLocalizedDiagnostics(true);
        foreach (var points in new[] { (0.0, 0.0), (1.0, 1.0), (1.0, 0.0), (.25, .75), (.9, .1) })
        {
            var spline = new KeySpline(points.Item1, -.3, points.Item2, 1.3);
            foreach (double x in new[] { 0.0, 1, .5, .01, .99, .2, .8, -1, 2, double.NaN })
                Console.WriteLine(spline.GetSplineProgress(x).ToString("R", CultureInfo.InvariantCulture));
        }
    }

    // Expected strings come directly from retained official v10.0.0 XML, independently
    // of the candidate's resource manager, satellite assembly names and resource files.
    public static string OfficialDiagnostic(string key)
    {
        var culture = CultureInfo.CurrentUICulture;
        while (true)
        {
            string name = culture.Name.Length == 0 ? "Strings.resx" : "Strings." + culture.Name + ".xlf";
            using var stream = typeof(Scenarios).Assembly.GetManifestResourceStream("KeySpline.Official." + name);
            if (stream != null)
            {
                var document = System.Xml.Linq.XDocument.Load(stream);
                if (culture.Name.Length == 0)
                    return document.Descendants("data").Single(e => (string?)e.Attribute("name") == key).Element("value")!.Value;
                return document.Descendants().Single(e => e.Name.LocalName == "trans-unit" && (string?)e.Attribute("id") == key)
                    .Elements().Single(e => e.Name.LocalName == "target").Value;
            }
            if (culture.Name.Length == 0)
                throw new InvalidOperationException("Retained official KeySpline diagnostic fixture was not embedded.");
            culture = culture.Parent;
        }
    }

    public static void VerifyLocalizedDiagnostics(bool dump = false)
    {
        var savedCulture = CultureInfo.CurrentCulture;
        var savedUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string ui in new[] { "", "en-US", "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant", "cs-CZ", "de-DE", "es-ES", "fr-FR", "it-IT", "ja-JP", "ko-KR", "pl-PL", "ru-RU", "tr-TR", "zh-CN", "zh-TW" })
            foreach (string format in new[] { "en-US", "fr-FR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(format);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(ui);
                var converter = new KeySplineConverter();
                void Diagnostic(string scenario, Type type, string key, Action action, params object[] args)
                {
                    Exception? actual = null;
                    try { action(); } catch (Exception exception) { actual = exception; }
                    string expected = string.Format(CultureInfo.CurrentCulture, OfficialDiagnostic(key), args);
                    Check(actual != null && actual.GetType() == type && actual.Message == expected);
                    Check(actual is not ArgumentException argument || argument.ParamName == null);
                    if (dump)
                        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { ui, format, scenario, type = actual!.GetType().FullName, actual.Message, param = (actual as ArgumentException)?.ParamName }));
                }

                var invalid = new Point(1.25, .5);
                const string invalidKey = "Animation_KeySpline_InvalidValue";
                Diagnostic("point-ctor-first", typeof(ArgumentException), invalidKey, () => _ = new KeySpline(invalid, new Point(1, 1)), "controlPoint1", invalid);
                Diagnostic("point-ctor-second", typeof(ArgumentException), invalidKey, () => _ = new KeySpline(new Point(0, 0), invalid), "controlPoint2", invalid);
                Diagnostic("double-ctor-first", typeof(ArgumentException), invalidKey, () => _ = new KeySpline(1.25, .5, 1, 1), "controlPoint1", invalid);
                Diagnostic("double-ctor-second", typeof(ArgumentException), invalidKey, () => _ = new KeySpline(0, 0, 1.25, .5), "controlPoint2", invalid);
                var spline = new KeySpline();
                Diagnostic("setter-first", typeof(ArgumentException), invalidKey, () => spline.ControlPoint1 = invalid, "ControlPoint1", invalid);
                Diagnostic("setter-second", typeof(ArgumentException), invalidKey, () => spline.ControlPoint2 = invalid, "ControlPoint2", invalid);
                Diagnostic("null-conversion", typeof(NotSupportedException), "Converter_ConvertFromNotSupported", () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!));
                foreach (object input in new object[] { 123, "", " ", "0,0,1" })
                    Diagnostic("missing-token:" + input, typeof(InvalidOperationException), "TokenizerHelperPrematureStringTermination", () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, input), input as string ?? "");
                foreach (var input in new[] { (text: ",0,0,1", position: 1), (text: "0,,0,1,1", position: 3), (text: "0,0,1,1,", position: 8) })
                    Diagnostic("empty-token:" + input.text, typeof(InvalidOperationException), "TokenizerHelperEmptyToken", () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, input.text), input.position, input.text);
                Diagnostic("converter-invalid-point", typeof(ArgumentException), invalidKey, () => converter.ConvertFromInvariantString("1.25,0.5,1,1"), "controlPoint1", invalid);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = savedCulture;
            CultureInfo.CurrentUICulture = savedUiCulture;
        }
    }
}
