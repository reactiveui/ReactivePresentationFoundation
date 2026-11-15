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
