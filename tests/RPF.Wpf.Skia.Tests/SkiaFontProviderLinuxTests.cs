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

    /// <summary>Common Liberation font package directories.</summary>
    private static readonly string[] LiberationDirectories =
        ["/usr/share/fonts/truetype/liberation2", "/usr/share/fonts/truetype/liberation", "/usr/share/fonts/liberation-sans-fonts"];

    /// <summary>Checks that two installed sans families do not collapse to one fallback face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveInstalledFamiliesReturnsEachRequestedFamily()
    {
        var installed = GetInstalledFiles();
        using var dejavu = LoadInstalled(installed, "DejaVuSans.ttf", "/usr/share/fonts/truetype/dejavu", "/usr/share/fonts/dejavu-sans-fonts");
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
    }

    /// <summary>Checks that cache pressure cannot make installed families share a logical fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveAfterManyRequestsStillHonorsInstalledFamilies()
    {
        var installed = GetInstalledFiles();
        using var dejavu = LoadInstalled(installed, "DejaVuSans.ttf", "/usr/share/fonts/truetype/dejavu", "/usr/share/fonts/dejavu-sans-fonts");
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
