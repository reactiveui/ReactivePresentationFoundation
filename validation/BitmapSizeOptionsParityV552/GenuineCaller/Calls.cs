using System.Globalization;
using System.Text.Json;
using System.Windows.Media.Imaging;

// Only public factory/getter calls establish behavioral evidence. No product or private APIs.
public static class BitmapOptionsReferenceCalls
{
    public static string Availability()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        var rows = new List<object>();
        Observe(rows, "empty", BitmapSizeOptions.FromEmptyOptions);
        Observe(rows, "width", () => BitmapSizeOptions.FromWidth(1));
        Observe(rows, "height", () => BitmapSizeOptions.FromHeight(1));
        Observe(rows, "pair", () => BitmapSizeOptions.FromWidthAndHeight(1, 2));
        Observe(rows, "rotation", () => BitmapSizeOptions.FromRotation(Rotation.Rotate90));
        return JsonSerializer.Serialize(rows);
    }

    public static string Run()
    {
        var rows = new List<object>();
        var priorCulture = CultureInfo.CurrentCulture;
        var priorUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var name in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
                Observe(rows, "empty", BitmapSizeOptions.FromEmptyOptions);
                foreach (int n in new[] { int.MinValue, -1, 0, 1, 2, 32768, int.MaxValue })
                {
                    Observe(rows, "width/" + n.ToString(CultureInfo.InvariantCulture), () => BitmapSizeOptions.FromWidth(n));
                    Observe(rows, "height/" + n.ToString(CultureInfo.InvariantCulture), () => BitmapSizeOptions.FromHeight(n));
                }
                foreach (int w in new[] { int.MinValue, -1, 0, 1, 2, 32768, int.MaxValue })
                    foreach (int h in new[] { int.MinValue, -1, 0, 1, 2, 32768, int.MaxValue })
                        Observe(rows, FormattableString.Invariant($"pair/{w}/{h}"), () => BitmapSizeOptions.FromWidthAndHeight(w, h));
                foreach (int r in new[] { int.MinValue, -1, 0, 1, 2, 3, 4, 90, 180, 270, int.MaxValue })
                    Observe(rows, "rotation/" + r.ToString(CultureInfo.InvariantCulture), () => BitmapSizeOptions.FromRotation((Rotation)r));
                var empty = BitmapSizeOptions.FromEmptyOptions();
                var zero = BitmapSizeOptions.FromRotation(Rotation.Rotate0);
                rows.Add(new { culture = name, id = "empty-vs-rotate0", sameReference = ReferenceEquals(empty, zero), empty = State(empty), zero = State(zero) });
            }
        }
        finally { CultureInfo.CurrentCulture = priorCulture; CultureInfo.CurrentUICulture = priorUi; }
        return JsonSerializer.Serialize(new { rowCount = rows.Count, rows });
    }

    private static object State(BitmapSizeOptions value) => new
    {
        preservesAspectRatio = value.PreservesAspectRatio, pixelWidth = value.PixelWidth,
        pixelHeight = value.PixelHeight, rotation = (int)value.Rotation,
    };

    private static void Observe(List<object> rows, string id, Func<BitmapSizeOptions> factory)
    {
        try
        {
            var first = factory();
            var second = factory();
            rows.Add(new { culture = CultureInfo.CurrentCulture.Name, id, first = State(first), second = State(second), sameReference = ReferenceEquals(first, second), error = (object?)null });
        }
        catch (Exception exception)
        {
            // Nine stable fields; stack traces, float bits and serialization constructors do not belong to this integer-only contract.
            rows.Add(new { culture = CultureInfo.CurrentCulture.Name, id, error = new
            {
                type = exception.GetType().FullName, message = exception.Message, hresult = exception.HResult,
                paramName = (exception as ArgumentException)?.ParamName,
                actualValue = exception is ArgumentOutOfRangeException range ? range.ActualValue : null,
                actualValueType = exception is ArgumentOutOfRangeException range2 ? range2.ActualValue?.GetType().FullName : null,
                source = exception.Source, helpLink = exception.HelpLink, innerType = exception.InnerException?.GetType().FullName,
            } });
        }
    }
}
