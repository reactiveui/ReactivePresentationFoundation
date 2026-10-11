// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks Linux fontconfig family lookup against installed font files.</summary>
[NotInParallel]
public sealed class SkiaFontProviderLinuxTests
{
    /// <summary>The number of distinct requests used to fill the requested-face cache.</summary>
    private const int ChurnCount = 40;

    /// <summary>The font size used for fallback measurement.</summary>
    private const float TestFontSize = 16;

    /// <summary>The common truetype directory for Debian-style DejaVu font packages.</summary>
    private const string DejaVuDirectory = "/usr/share/fonts/truetype/dejavu";

    /// <summary>The requested family used to exercise glyphs absent from Liberation Sans.</summary>
    private const string LiberationSans = "Liberation Sans";

    /// <summary>Common Liberation font package directories.</summary>
    private static readonly string[] LiberationDirectories =
        ["/usr/share/fonts/truetype/liberation2", "/usr/share/fonts/truetype/liberation", "/usr/share/fonts/liberation-sans-fonts"];

    /// <summary>Checks that two installed sans families do not collapse to one fallback face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveInstalledFamiliesReturnsEachRequestedFamily()
    {
        var installed = GetInstalledFiles();
        using var dejavu = LoadInstalled(installed, "DejaVuSans.ttf", DejaVuDirectory, "/usr/share/fonts/dejavu-sans-fonts");
        using var liberation = LoadInstalled(installed, "LiberationSans-Regular.ttf", LiberationDirectories);

        var first = SkiaFontProvider.Resolve(new(dejavu.FamilyName));
        var second = SkiaFontProvider.Resolve(new(liberation.FamilyName));

        await Assert.That(string.Equals(first.FamilyName, dejavu.FamilyName, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(string.Equals(second.FamilyName, liberation.FamilyName, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(string.Equals(first.FamilyName, second.FamilyName, StringComparison.OrdinalIgnoreCase)).IsFalse();
        await Assert.That(ReferenceEquals(second, SkiaFontProvider.Resolve(new(liberation.FamilyName.ToUpperInvariant())))).IsTrue();
    }

    /// <summary>Checks that installed bold and italic faces retain their style and family.</summary>
    /// <param name="bold">Whether the requested face is bold.</param>
    /// <param name="italic">Whether the requested face is italic.</param>
    /// <param name="file">The installed reference filename.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false, "LiberationSans-Bold.ttf")]
    [Arguments(false, true, "LiberationSans-Italic.ttf")]
    [Arguments(true, true, "LiberationSans-BoldItalic.ttf")]
    public async Task ResolveInstalledVariantsSelectsMatchingStyle(bool bold, bool italic, string file)
    {
        var installed = GetInstalledFiles();
        using var reference = LoadInstalled(installed, file, LiberationDirectories);
        var request = new Typeface(new(reference.FamilyName), italic ? FontStyles.Italic : FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);

        var actual = SkiaFontProvider.Resolve(request);

        await Assert.That(string.Equals(actual.FamilyName, reference.FamilyName, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(actual.FontWeight).IsEqualTo(reference.FontWeight);
        await Assert.That(actual.FontSlant).IsEqualTo(reference.FontSlant);
        var resolved = SkiaFontProvider.ResolveFont(request);
        await Assert.That(resolved.Style.Embolden).IsFalse();
        await Assert.That(resolved.Style.SkewX).IsEqualTo(0);
    }

    /// <summary>Checks synthetic adjustments on a family shipped with only an upright regular face.</summary>
    /// <param name="bold">Whether to request bold.</param>
    /// <param name="italic">Whether to request italic.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ResolveSyntheticVariantsAdjustsMeasuredAndDrawnInk(bool bold, bool italic)
    {
        const string family = "DejaVu Math TeX Gyre";
        const string sample = "HH";
        const int size = 60;
        const int bitmapWidth = 180;
        const int bitmapHeight = 120;
        const int offset = 12;
        var installed = GetInstalledFiles();
        using var reference = LoadInstalled(installed, "DejaVuMathTeXGyre.ttf", DejaVuDirectory, "/usr/share/fonts/dejavu-serif-fonts");
        var request = new Typeface(new(family), italic ? FontStyles.Italic : FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        var resolved = SkiaFontProvider.ResolveFont(request);
        await Assert.That(resolved.Face.FontWeight).IsEqualTo(reference.FontWeight);
        await Assert.That(resolved.Face.FontSlant).IsEqualTo(reference.FontSlant);
        await Assert.That(resolved.Style.Embolden).IsEqualTo(bold);
        await Assert.That(resolved.Style.SkewX < 0).IsEqualTo(italic);

        using var standard = SkiaTextLayout.Create(sample, size, new(family));
        using var synthetic = SkiaTextLayout.Create(sample, size, request);
        var standardInk = standard.GetInkBounds(size);
        var syntheticInk = synthetic.GetInkBounds(size);
        await Assert.That(syntheticInk.Width).IsGreaterThan(standardInk.Width);

        using var standardBitmap = new SKBitmap(bitmapWidth, bitmapHeight);
        using var syntheticBitmap = new SKBitmap(bitmapWidth, bitmapHeight);
        using var standardCanvas = new SKCanvas(standardBitmap);
        using var syntheticCanvas = new SKCanvas(syntheticBitmap);
        using var paint = new SKPaint { Color = SKColors.Black };
        standardCanvas.Clear(SKColors.Transparent);
        syntheticCanvas.Clear(SKColors.Transparent);
        standard.Draw(standardCanvas, offset, offset, size, paint);
        synthetic.Draw(syntheticCanvas, offset, offset, size, paint);
        await Assert.That(standardBitmap.Pixels.SequenceEqual(syntheticBitmap.Pixels)).IsFalse();
    }

    /// <summary>Checks that CJK glyph fallback uses the selected face and its own rendering style.</summary>
    /// <param name="bold">Whether the fallback should use the physical bold file.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResolveItalicCjkFallbackUsesSelectedPhysicalFaceAndShear(bool bold)
    {
        const string sample = "日本語";
        const int size = 60;
        var installed = GetInstalledFiles();
        var weight = bold ? FontWeights.Bold : FontWeights.Normal;
        var file = bold ? "NotoSansCJK-Bold.ttc" : "NotoSansCJK-Regular.ttc";
        var path = GetFallbackPath(installed, [$"/usr/share/fonts/opentype/noto/{file}", $"/usr/share/fonts/google-noto-sans-cjk-fonts/{file}"]);
        var requested = new Typeface(new(LiberationSans), FontStyles.Italic, weight, FontStretches.Normal);
        var upright = new Typeface(requested.FontFamily, FontStyles.Normal, weight, FontStretches.Normal);
        var ownedFaces = new List<SKTypeface>();
        var regularFallback = await Assert.That(SkiaFontProvider.ResolveFallback(upright, sample, ownedFaces)).IsNotNull();
        var italicFallback = await Assert.That(SkiaFontProvider.ResolveFallback(requested, sample, ownedFaces)).IsNotNull();

        using var reference = SKTypeface.FromFile(path);
        var uprightStyle = GetExpectedStyle(path, bold, false);
        var italicStyle = GetExpectedStyle(path, bold, true);
        await Assert.That(italicFallback.Face.FamilyName).IsEqualTo(reference.FamilyName);
        await Assert.That(italicFallback.Face.FontWeight).IsEqualTo(reference.FontWeight);
        await Assert.That(ReferenceEquals(regularFallback.Face, italicFallback.Face)).IsTrue();
        await Assert.That(regularFallback.Style).IsEqualTo(uprightStyle);
        await Assert.That(italicFallback.Style).IsEqualTo(italicStyle);
        await Assert.That(ownedFaces.Count).IsEqualTo(0);

        using var primary = SkiaFontProvider.ResolveFont(requested).CreateFont(size);
        await Assert.That(SkiaFontProvider.Covers(primary, sample)).IsFalse();
        using var standard = SkiaTextLayout.Create(sample, size, upright);
        using var synthetic = SkiaTextLayout.Create(sample, size, requested);
        await Assert.That(Draw(synthetic, size).SequenceEqual(DrawReference(sample, reference, italicStyle, size, synthetic.Ascent))).IsTrue();
        await Assert.That(Draw(standard, size).SequenceEqual(DrawReference(sample, reference, uprightStyle, size, standard.Ascent))).IsTrue();
    }

    /// <summary>Checks that color emoji fallback uses its own face and style rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveEmojiFallbackUsesSelectedColorFaceStyle()
    {
        const string sample = "😀";
        const int size = 60;
        var installed = GetInstalledFiles();
        string[] paths =
        [
            "/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf",
            "/usr/share/fonts/google-noto-color-emoji-fonts/NotoColorEmoji.ttf",
            "/usr/share/fonts/google-noto-color-emoji-fonts/Noto-COLRv1.ttf",
        ];
        var path = GetFallbackPath(installed, paths);
        var requested = new Typeface(new(LiberationSans), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
        using var reference = SKTypeface.FromFile(path);
        var expectedStyle = GetExpectedStyle(path, true, true);
        var ownedFaces = new List<SKTypeface>();
        var fallback = await Assert.That(SkiaFontProvider.ResolveFallback(requested, sample, ownedFaces)).IsNotNull();
        await Assert.That(fallback.Face.FamilyName).IsEqualTo(reference.FamilyName);
        await Assert.That(fallback.Face.FontWeight).IsEqualTo(reference.FontWeight);
        await Assert.That(fallback.Style).IsEqualTo(expectedStyle);

        using var primary = SkiaFontProvider.ResolveFont(requested).CreateFont(size);
        await Assert.That(SkiaFontProvider.Covers(primary, sample)).IsFalse();
        using var layout = SkiaTextLayout.Create(sample, size, requested);
        var pixels = Draw(layout, size);
        await Assert.That(Array.Exists(pixels, static pixel => pixel.Alpha != 0)).IsTrue();
        await Assert.That(pixels.SequenceEqual(DrawReference(sample, reference, expectedStyle, size, layout.Ascent))).IsTrue();
    }

    /// <summary>Checks Fedora's variable Adwaita font retains its named bold instance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveInstalledVariableFontRetainsNamedBoldInstance()
    {
        const string family = "Adwaita Sans";
        const int regularValue = 400;
        const int boldValue = 700;
        var installed = GetInstalledFiles();
        var available = false;
        foreach (var path in installed)
        {
            using var candidate = SKTypeface.FromFile(path);
            if (candidate is not null
                && string.Equals(candidate.FamilyName, family, StringComparison.OrdinalIgnoreCase)
                && candidate.VariationDesignPositionCount > 0)
            {
                available = true;
                break;
            }
        }

        if (!available)
        {
            Skip.Test("The variable Adwaita Sans font is not installed and registered with fontconfig.");
        }

        using var regular = LinuxFontConfig.TryLoad(new(family));
        using var bold = LinuxFontConfig.TryLoad(new(new(family), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal));
        await Assert.That(regular).IsNotNull();
        await Assert.That(bold).IsNotNull();
        await Assert.That(regular!.FontWeight).IsEqualTo(regularValue);
        await Assert.That(bold!.FontWeight).IsEqualTo(boldValue);

        // Inspect the selected design coordinate as well as style metadata. Masking the
        // Fontconfig index changes this from 700 to the regular instance's 400.
        const uint weightAxis = 0x77676874; // OpenType 'wght'.
        var regularWeight = Array.Find(regular.VariationDesignPosition, static coordinate => coordinate.Axis == weightAxis).Value;
        var boldWeight = Array.Find(bold.VariationDesignPosition, static coordinate => coordinate.Axis == weightAxis).Value;
        await Assert.That(regularWeight).IsEqualTo((float)regularValue);
        await Assert.That(boldWeight).IsEqualTo((float)boldValue);
    }

    /// <summary>Checks that cache pressure cannot make installed families share a logical fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveAfterManyRequestsStillHonorsInstalledFamilies()
    {
        var installed = GetInstalledFiles();
        using var dejavu = LoadInstalled(installed, "DejaVuSans.ttf", DejaVuDirectory, "/usr/share/fonts/dejavu-sans-fonts");
        using var liberation = LoadInstalled(installed, "LiberationSans-Regular.ttf", LiberationDirectories);

        for (var index = 0; index < ChurnCount; index++)
        {
            _ = SkiaFontProvider.Resolve(new($"RPF Missing Font For Cache Pressure {index}"));
        }

        var first = SkiaFontProvider.Resolve(new(dejavu.FamilyName));
        var second = SkiaFontProvider.Resolve(new(liberation.FamilyName));

        await Assert.That(string.Equals(first.FamilyName, dejavu.FamilyName, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(string.Equals(second.FamilyName, liberation.FamilyName, StringComparison.OrdinalIgnoreCase)).IsTrue();
    }

    /// <summary>Checks that an unavailable family consistently resolves to a usable fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveMissingFamilyReturnsStableUsableFallback()
    {
        _ = GetInstalledFiles();
        var request = new Typeface("RPF Definitely Missing Font Family 5B8A2767");
        var first = SkiaFontProvider.Resolve(request);
        var second = SkiaFontProvider.Resolve(request);
        using var font = new SKFont(first, TestFontSize);

        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(string.IsNullOrWhiteSpace(first.FamilyName)).IsFalse();
        await Assert.That(font.MeasureText("A")).IsGreaterThan(0);
    }

    /// <summary>Checks that an installed font outside the known Noto files supplies a mathematical glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveInstalledMathFallbackUsesTheSameFaceForDrawingAndWarmRequests()
    {
        const string sample = "\U0001D49C";
        const int size = 60;
        var installed = GetInstalledFiles();
        using var reference = LoadInstalled(installed, "DejaVuMathTeXGyre.ttf", DejaVuDirectory, "/usr/share/fonts/dejavu-serif-fonts");
        var request = new Typeface(LiberationSans);
        using var primary = SkiaFontProvider.ResolveFont(request).CreateFont(size);
        using var math = new SKFont(reference, size);
        await Assert.That(SkiaFontProvider.Covers(primary, sample)).IsFalse();
        await Assert.That(SkiaFontProvider.Covers(math, sample)).IsTrue();

        var ownedFaces = new List<SKTypeface>();
        var first = await Assert.That(SkiaFontProvider.ResolveFallback(request, sample, ownedFaces)).IsNotNull();
        var repeated = await Assert.That(SkiaFontProvider.ResolveFallback(request, sample, ownedFaces)).IsNotNull();
        await Assert.That(ReferenceEquals(first.Face, repeated.Face)).IsTrue();
        await Assert.That(ownedFaces.Count).IsEqualTo(0);
        await Assert.That(first.Face.FamilyName.StartsWith("Noto Sans CJK", StringComparison.Ordinal)).IsFalse();
        await Assert.That(first.Face.FamilyName).IsNotEqualTo("Noto Color Emoji");

        using var layout = SkiaTextLayout.Create(sample, size, request);
        await Assert.That(Draw(layout, size).SequenceEqual(DrawReference(sample, first.Face, first.Style, size, layout.Ascent))).IsTrue();
    }

    /// <summary>Draws the layout at a fixed location on a transparent surface.</summary>
    /// <param name="layout">The laid out text.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The rendered pixels.</returns>
    private static SKColor[] Draw(SkiaTextLayout layout, int size)
    {
        const int width = 240;
        const int height = 120;
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Black };
        canvas.Clear(SKColors.Transparent);
        layout.Draw(canvas, TestFontSize, TestFontSize, size, paint);
        return bitmap.Pixels;
    }

    /// <summary>Renders a single fallback run using a physical face and the Fontconfig command-line renderer settings.</summary>
    /// <param name="text">The glyph sample.</param>
    /// <param name="face">The physical fallback face.</param>
    /// <param name="style">The independently matched adjustments.</param>
    /// <param name="size">The font size.</param>
    /// <param name="ascent">The tested layout's baseline offset.</param>
    /// <returns>The rendered pixels.</returns>
    private static SKColor[] DrawReference(string text, SKTypeface face, SkiaFontStyle style, int size, float ascent)
    {
        const int width = 240;
        const int height = 120;
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Black };
        using var font = new SKFont(face, size, 1, style.SkewX) { Embolden = style.Embolden };
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(face);
        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf8(text);
        buffer.GuessSegmentProperties();
        var run = shaper.Shape(buffer, font);
        using var builder = new SKTextBlobBuilder();
        var glyphs = Array.ConvertAll(run.Codepoints, static glyph => checked((ushort)glyph));
        builder.AddPositionedRun(glyphs, font, run.Points);
        using var blob = builder.Build();
        canvas.Clear(SKColors.Transparent);
        canvas.DrawText(blob, TestFontSize, TestFontSize + ascent, paint);
        return bitmap.Pixels;
    }

    /// <summary>Finds the preferred path from the supported distro font locations.</summary>
    /// <param name="installed">The registered files.</param>
    /// <param name="paths">The supported paths in selection order.</param>
    /// <returns>The path of the registered physical fallback.</returns>
    private static string GetFallbackPath(HashSet<string> installed, string[] paths)
    {
        foreach (var path in paths)
        {
            if (installed.Contains(path))
            {
                return path;
            }
        }

        Skip.Test("The reference Noto font is not installed and registered with Fontconfig.");
        throw new InvalidOperationException("The reference Noto font is unavailable.");
    }

    /// <summary>Matches the original request against only the selected physical file and collection face.</summary>
    /// <param name="path">The physical fallback selected by the fixture.</param>
    /// <param name="bold">Whether bold weight is requested.</param>
    /// <param name="italic">Whether italic slant is requested.</param>
    /// <returns>The settings reported by the Fontconfig CLI.</returns>
    private static SkiaFontStyle GetExpectedStyle(string path, bool bold, bool italic)
    {
        const string defaultConfig = "/etc/fonts/fonts.conf";
        var config = Environment.GetEnvironmentVariable("FONTCONFIG_FILE");
        if (string.IsNullOrWhiteSpace(config))
        {
            config = defaultConfig;
        }

        var directory = Directory.CreateTempSubdirectory();
        var fixture = Path.Combine(directory.FullName, "fonts.conf");
        try
        {
            File.WriteAllText(fixture, $"""
                <?xml version="1.0"?>
                <!DOCTYPE fontconfig SYSTEM "urn:fontconfig:fonts.dtd">
                <fontconfig>
                    <include>{System.Security.SecurityElement.Escape(config)}</include>
                    <selectfont>
                        <acceptfont>
                            <pattern>
                                <patelt name="file"><string>{System.Security.SecurityElement.Escape(path)}</string></patelt>
                                <patelt name="index"><int>0</int></patelt>
                            </pattern>
                        </acceptfont>
                        <rejectfont><pattern/></rejectfont>
                    </selectfont>
                </fontconfig>
                """);
            var start = new System.Diagnostics.ProcessStartInfo("fc-match") { RedirectStandardOutput = true, UseShellExecute = false };
            start.Environment["FONTCONFIG_FILE"] = fixture;
            start.ArgumentList.Add("--format=%{file}\\n%{index}\\n%{embolden}\\n%{matrix}\\n");
            const int regularWeight = 80;
            const int boldWeight = 200;
            const int italicSlant = 100;
            start.ArgumentList.Add($"Liberation Sans:weight={(bold ? boldWeight : regularWeight)}:slant={(italic ? italicSlant : 0)}:width=100");
            using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("Unable to start fc-match.");
            var lines = process.StandardOutput.ReadToEnd().Split('\n');
            const int fieldCount = 4;
            if (lines.Length < fieldCount || lines[0] != path || lines[1] != "0")
            {
                throw new InvalidOperationException("Fontconfig did not match the selected physical font face.");
            }

            return new(string.Equals(lines[2], "true", StringComparison.OrdinalIgnoreCase), GetExpectedSkew(lines[3]));
        }
        finally
        {
            File.Delete(fixture);
            directory.Delete();
        }
    }

    /// <summary>Converts the CLI's horizontal shear to Skia coordinates.</summary>
    /// <param name="matrix">The formatted Fontconfig matrix.</param>
    /// <returns>The horizontal shear used by the reference raster.</returns>
    private static float GetExpectedSkew(string matrix)
    {
        const int matrixSize = 4;
        var values = matrix.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return values.Length == matrixSize && values[0] == "1" && values[2] == "0" && values[3] == "1"
            ? -float.Parse(values[1], System.Globalization.CultureInfo.InvariantCulture)
            : 0;
    }

    /// <summary>Lists files fontconfig recognizes, skipping hosts without the test prerequisites.</summary>
    /// <returns>The installed font paths.</returns>
    private static HashSet<string> GetInstalledFiles()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Linux fontconfig lookup is only available on Linux.");
        }

        string[] overrides = ["RPF_FONT_PATH", "RPF_FONT_BOLD_PATH", "RPF_FONT_ITALIC_PATH", "RPF_FONT_BOLD_ITALIC_PATH"];
        if (Array.Exists(overrides, static name => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name))))
        {
            Skip.Test("Explicit RPF font overrides take precedence over installed-family lookup.");
        }

        var start = new System.Diagnostics.ProcessStartInfo("fc-list") { RedirectStandardOutput = true, UseShellExecute = false };
        start.ArgumentList.Add("--format=%{file}\\n");
        try
        {
            using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("Unable to start fc-list.");
            var output = process.StandardOutput.ReadToEnd();
#if NET11_0_OR_GREATER
            var status = process.WaitForExitStatus();
            if (!status.Canceled && status.Signal is null && status.ExitCode == 0)
#else
            process.WaitForExit();
            if (process.ExitCode == 0)
#endif
            {
                return new(output.Split('\n', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Skip.Test("The fc-list utility is unavailable.");
        }

        Skip.Test("Fontconfig could not enumerate installed fonts.");
        throw new InvalidOperationException("Fontconfig could not enumerate installed fonts.");
    }

    /// <summary>Loads a reference file only when it is registered with fontconfig.</summary>
    /// <param name="installed">The fontconfig file list.</param>
    /// <param name="file">The expected file name.</param>
    /// <param name="directories">The standard Linux package directories.</param>
    /// <returns>An owned reference face.</returns>
    private static SKTypeface LoadInstalled(HashSet<string> installed, string file, params string[] directories)
    {
        foreach (var directory in directories)
        {
            var path = Path.Combine(directory, file);
            if (installed.Contains(path) && SKTypeface.FromFile(path) is { } face)
            {
                return face;
            }
        }

        Skip.Test($"The reference font {file} is not installed and registered with fontconfig.");
        throw new InvalidOperationException("The reference font is unavailable.");
    }
}
