namespace RPF.Wpf.Skia;

internal static class SkiaFontProvider
{
    // One immutable typeface is retained for the process lifetime and shared by measurement and drawing.
    private static readonly Lazy<SKTypeface> Typeface = new(Load);

    internal static SKTypeface Default => Typeface.Value;

    private static SKTypeface Load()
    {
        var configured = Environment.GetEnvironmentVariable("RPF_FONT_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
            return SKTypeface.FromFile(configured) ?? throw new InvalidOperationException($"RPF_FONT_PATH is not a readable font: {configured}");

        if (!OperatingSystem.IsLinux()) return SKTypeface.Default;

        // The Linux NoDependencies Skia build requires explicit fonts rather than fontconfig enumeration.
        foreach (var path in new[]
        {
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        })
        {
            if (File.Exists(path) && SKTypeface.FromFile(path) is { } font) return font;
        }

        foreach (var directory in new[] { "/usr/share/fonts", "/usr/local/share/fonts", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/fonts") })
        {
            if (!Directory.Exists(directory)) continue;
            foreach (var path in Directory.EnumerateFiles(directory, "*.ttf", SearchOption.AllDirectories))
                if (SKTypeface.FromFile(path) is { } font) return font;
        }

        throw new InvalidOperationException("RPF needs an installed TrueType font on Linux. Install a font package or set RPF_FONT_PATH to a readable font file.");
    }
}
