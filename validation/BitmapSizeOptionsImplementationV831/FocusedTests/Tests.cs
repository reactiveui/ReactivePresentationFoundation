using System.Reflection;
using System.Globalization;
using System.Resources;
using System.Windows.Media.Imaging;

public sealed class BitmapSizeOptionsTests
{
    [Test]
    public void RotationUsesUIResourcesAndParentAndInvariantFallback()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUI = CultureInfo.CurrentUICulture;
        const string english = "Bad Rotation parameter. Only Rotate0, Rotate90, Rotate180, and Rotate270 are supported.";
        const string french = "Paramètre Rotation erroné. Seuls Rotate0, Rotate90, Rotate180 et Rotate270 sont pris en charge.";
        const string turkish = "Yanlış Rotation parametresi. Yalnızca Rotate0, Rotate90, Rotate180 ve Rotate270 desteklenir.";
        var resources = new ResourceManager(typeof(BitmapSizeOptions));
        try
        {
            // A different formatting culture makes accidental CurrentCulture lookup observable.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            foreach (var (culture, expected) in new[]
            {
                ("", english), ("en-US", english), ("fr-FR", french), ("tr-TR", turkish),
                ("fr", french), ("fr-CA", french), ("tr", turkish), ("de-DE", english),
            })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                Check(resources.GetString("Image_SizeOptionsAngle", CultureInfo.CurrentUICulture) == expected, "Resource lookup or fallback differs for " + culture);
                foreach (var rotation in new[] { int.MinValue, -1, 4, 90, int.MaxValue })
                {
                    try { BitmapSizeOptions.FromRotation((Rotation)rotation); }
                    catch (ArgumentException e) when (e.GetType() == typeof(ArgumentException))
                    {
                        // Let CoreLib supply its own parameter suffix for the installed runtime.
                        Check(e.Message == new ArgumentException(expected, "rotation").Message, "Localized rotation message differs for " + culture);
                        Check(e.ParamName == "rotation", "Localized rotation parameter differs.");
                        continue;
                    }
                    throw new InvalidOperationException("Invalid localized rotation was accepted.");
                }
            }
            Check(resources.GetResourceSet(CultureInfo.InvariantCulture, true, false) is not null, "Neutral resource missing.");
            foreach (var culture in new[] { "fr", "tr" })
                Check(resources.GetResourceSet(CultureInfo.GetCultureInfo(culture), true, false) is not null, "Satellite resource missing: " + culture);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUI;
        }
    }

    [Test]
    public void FactoriesPreserveDimensionsAndOwnIndependentInstances()
    {
        var cases = new List<(Func<BitmapSizeOptions> Factory, bool Aspect, int Width, int Height, Rotation Rotation)>
        {
            (BitmapSizeOptions.FromEmptyOptions, true, 0, 0, Rotation.Rotate0),
        };
        foreach (var n in new[] { 1, 2, 32768, int.MaxValue })
        {
            cases.Add((() => BitmapSizeOptions.FromWidth(n), true, n, 0, Rotation.Rotate0));
            cases.Add((() => BitmapSizeOptions.FromHeight(n), true, 0, n, Rotation.Rotate0));
            foreach (var m in new[] { 1, 2, 32768, int.MaxValue })
                cases.Add((() => BitmapSizeOptions.FromWidthAndHeight(n, m), false, n, m, Rotation.Rotate0));
        }
        foreach (var rotation in new[] { Rotation.Rotate0, Rotation.Rotate90, Rotation.Rotate180, Rotation.Rotate270 })
            cases.Add((() => BitmapSizeOptions.FromRotation(rotation), true, 0, 0, rotation));
        var held = new List<BitmapSizeOptions>();
        foreach (var (factory, aspect, width, height, rotation) in cases)
        {
            var a = factory(); var b = factory();
            Check(!ReferenceEquals(a, b), "Factories must allocate independent instances.");
            Check(!held.Any(x => ReferenceEquals(x, a) || ReferenceEquals(x, b)), "Factories reuse an earlier instance.");
            held.Add(a); held.Add(b);
            foreach (var value in new[] { a, b })
                Check(value.PreservesAspectRatio == aspect && value.PixelWidth == width && value.PixelHeight == height && value.Rotation == rotation, "Factory state differs.");
        }
        Check(!ReferenceEquals(BitmapSizeOptions.FromEmptyOptions(), BitmapSizeOptions.FromRotation(Rotation.Rotate0)), "Equivalent factories share instances.");
    }

    [Test]
    public void NonpositiveDimensionsRetainActualValueAndWidthFirstValidation()
    {
        foreach (var n in new[] { int.MinValue, -1, 0 })
        {
            Range(() => BitmapSizeOptions.FromWidth(n), "pixelWidth", n);
            Range(() => BitmapSizeOptions.FromHeight(n), "pixelHeight", n);
            foreach (var m in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
                Range(() => BitmapSizeOptions.FromWidthAndHeight(n, m), "pixelWidth", n);
            foreach (var m in new[] { 1, int.MaxValue })
                Range(() => BitmapSizeOptions.FromWidthAndHeight(m, n), "pixelHeight", n);
        }
    }

    [Test]
    public void InvalidEnumValuesRejectWithoutDimensionState()
    {
        foreach (var n in new[] { int.MinValue, -1, 4, 90, 180, 270, int.MaxValue })
        {
            try { BitmapSizeOptions.FromRotation((Rotation)n); }
            catch (ArgumentException e) when (e.GetType() == typeof(ArgumentException))
            {
                Check(e.ParamName == "rotation" && e.HResult == -2147024809 && e.Source == "PresentationCore" && e.HelpLink is null && e.InnerException is null, "Rotation exception fields differ.");
                continue;
            }
            throw new InvalidOperationException("Invalid rotation was accepted.");
        }
    }

    [Test]
    public void PrivateConstructorAndGetterFlagsAreExact()
    {
        var t = typeof(BitmapSizeOptions);
        Check(t.IsPublic && !t.IsSealed && !t.IsAbstract && t.BaseType == typeof(object), "Type shape differs.");
        var constructors = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Check(constructors.Length == 1 && constructors[0].IsPrivate && constructors[0].GetParameters().Length == 0, "Constructor differs.");
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            var get = p.GetMethod!;
            Check(p.SetMethod is null && get.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "Getter metadata differs.");
        }
    }

    private static void Range(Action action, string parameter, int actual)
    {
        try { action(); }
        catch (ArgumentOutOfRangeException e)
        {
            Check(e.ParamName == parameter && e.ActualValue is int n && n == actual && e.HResult == -2146233086 && e.Source == "System.Private.CoreLib" && e.HelpLink is null && e.InnerException is null, "Dimension exception fields differ.");
            return;
        }
        throw new InvalidOperationException("Nonpositive dimension accepted.");
    }
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
