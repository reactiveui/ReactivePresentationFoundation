// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks Height and Baseline against WPF 10.0.13 observations on independent SFNT tables.</summary>
public sealed class GlyphTypefaceLineMetricContractTests
{
    /// <summary>Checks independently observed native metric cases, group 1.</summary>
    /// <param name="observation">Twelve SFNT inputs followed by observed baseline and height design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,0,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,1,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,3,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,4,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,5,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,0,-1,65535,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,0,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,1,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,3,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,4,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,5,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,64,-1,65535,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,0,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,1,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,3,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,4,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,5,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-1,65535,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,0,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,1,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,3,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,4,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,5,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,192,-1,65535,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,-2,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,0,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,63,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,64,4,701,912")]
    public Task NativeLineMetricsGroup1(string observation) => VerifyObservation(observation);

    /// <summary>Checks independently observed native metric cases, group 2.</summary>
    /// <param name="observation">Twelve SFNT inputs followed by observed baseline and height design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,67,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,68,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,69,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,70,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,71,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,72,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,73,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,74,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,75,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,76,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,77,4,701,912")]
    [Arguments("1000,701,-211,91,601,-131,53,911,311,128,78,4,601,732")]
    [Arguments("1000,701,-211,-91,601,-131,-53,911,311,0,-1,4,911,1222")]
    [Arguments("1000,0,0,0,0,0,0,0,0,0,-1,4,0,0")]
    [Arguments("1000,-701,211,91,-601,131,53,911,311,0,-1,4,911,1222")]
    [Arguments("1000,701,-211,91,601,-131,53,0,0,0,-1,4,701,912")]
    [Arguments("1000,32767,-32768,32767,32767,-32768,32767,65535,65535,0,-1,4,65535,65536")]
    [Arguments("1000,701,-211,-91,601,-131,-53,911,311,128,-1,4,601,732")]
    [Arguments("1000,0,0,0,0,0,0,0,0,128,-1,4,0,0")]
    [Arguments("1000,-701,211,91,-601,131,53,911,311,128,-1,4,0,0")]
    [Arguments("1000,701,-211,91,601,-131,53,0,0,128,-1,4,601,732")]
    [Arguments("1000,32767,-32768,32767,32767,-32768,32767,65535,65535,128,-1,4,32767,65535")]
    [Arguments("16,701,-211,91,601,-131,53,911,311,0,-1,4,911,1222")]
    [Arguments("16,701,-211,91,601,-131,53,911,311,128,-1,4,601,732")]
    [Arguments("25,701,-211,91,601,-131,53,911,311,0,-1,4,911,1222")]
    [Arguments("25,701,-211,91,601,-131,53,911,311,128,-1,4,601,732")]
    [Arguments("1001,701,-211,91,601,-131,53,911,311,0,-1,4,911,1222")]
    [Arguments("1001,701,-211,91,601,-131,53,911,311,128,-1,4,601,732")]
    public Task NativeLineMetricsGroup2(string observation) => NativeLineMetricsGroup1(observation);

    /// <summary>Checks independently observed native metric cases, group 3.</summary>
    /// <param name="observation">Twelve SFNT inputs followed by observed baseline and height design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("2048,701,-211,91,601,-131,53,911,311,0,-1,4,911,1222")]
    [Arguments("2048,701,-211,91,601,-131,53,911,311,128,-1,4,601,732")]
    [Arguments("1000,701,-211,91,601,-131,53,0,311,0,-1,4,0,311")]
    [Arguments("1000,701,-211,91,601,-131,53,911,0,0,-1,4,911,911")]
    [Arguments("1000,701,-211,91,601,-131,53,32767,32767,0,-1,4,32767,65534")]
    [Arguments("1000,701,-211,91,601,-131,53,32768,32768,0,-1,4,32768,65536")]
    [Arguments("1000,701,-211,91,601,-131,53,40000,30000,0,-1,4,40000,70000")]
    [Arguments("1000,701,-211,91,601,-131,53,65535,1,0,-1,4,65535,65536")]
    [Arguments("1000,701,-211,91,601,-131,53,65535,2,0,-1,4,65535,65537")]
    [Arguments("1000,701,-211,91,601,-131,53,1,65535,0,-1,4,1,2")]
    [Arguments("1000,701,-211,91,601,-131,53,0,65535,0,-1,4,0,1")]
    [Arguments("1000,701,-211,91,601,-131,53,65535,0,0,-1,4,65535,65535")]
    [Arguments("1000,701,-211,91,-601,-131,53,911,311,128,-1,4,0,131")]
    [Arguments("1000,701,-211,91,601,131,53,911,311,128,-1,4,601,601")]
    [Arguments("1000,701,-211,91,-601,131,53,911,311,128,-1,4,0,0")]
    [Arguments("1000,701,-211,91,0,-131,53,911,311,128,-1,4,0,131")]
    [Arguments("1000,701,-211,91,601,0,53,911,311,128,-1,4,601,601")]
    [Arguments("1000,701,-211,91,0,0,53,911,311,128,-1,4,0,0")]
    [Arguments("1000,701,-211,91,-32768,-32768,53,911,311,128,-1,4,0,32768")]
    [Arguments("1000,701,-211,91,32767,32767,53,911,311,128,-1,4,32767,32767")]
    [Arguments("1000,-701,-211,91,601,-131,53,911,311,0,-2,4,64835,65046")]
    [Arguments("1000,701,211,91,601,-131,53,911,311,0,-2,4,701,912")]
    [Arguments("1000,-701,211,91,601,-131,53,911,311,0,-2,4,64835,65046")]
    [Arguments("1000,0,-211,91,601,-131,53,911,311,0,-2,4,0,211")]
    [Arguments("1000,701,0,91,601,-131,53,911,311,0,-2,4,701,701")]
    [Arguments("1000,-32768,-32768,91,601,-131,53,911,311,0,-2,4,32768,65536")]
    [Arguments("1000,32767,32767,91,601,-131,53,911,311,0,-2,4,32767,65534")]
    [Arguments("1000,701,-211,91,0,0,53,911,311,128,-1,4,0,0")]
    public Task NativeLineMetricsGroup3(string observation) => NativeLineMetricsGroup2(observation);

    /// <summary>Both line metrics require a completed initialization transaction.</summary>
    /// <param name="begin">Whether initialization has begun.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LineMetricsRequireCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var baselineError = await Assert.That(() => face.Baseline).ThrowsExactly<InvalidOperationException>();
        var heightError = await Assert.That(() => face.Height).ThrowsExactly<InvalidOperationException>();
        await Assert.That(baselineError!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
        await Assert.That(heightError!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Cached baseline and height retain their original values after source replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineMetricsRetainInitializedSource()
    {
        const double expectedBaseline = 0.911;
        const double expectedHeight = 1.222;
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateLineMetrics());
        var face = new GlyphTypeface(fixture.Uri);
        await Assert.That(face.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(face.Height).IsEqualTo(expectedHeight);

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-line-metrics-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0x5B, 0x259, -0x83, 0x35, 0x38F, 0x137, 0x80, -1, 0x04]));
        await Assert.That(face.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(face.Height).IsEqualTo(expectedHeight);
    }

    /// <summary>Loads a fixture and compares both metrics with the independent recorded result.</summary>
    /// <param name="observation">The recorded input and result words.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyObservation(string observation)
    {
        var words = observation.Split(',');
        var values = new int[words.Length];
        for (var index = 0; index < words.Length; index++)
        {
            values[index] = int.Parse(words[index], System.Globalization.CultureInfo.InvariantCulture);
        }

        var bytes = ControlledTrueTypeFont.CreateLineMetrics(values);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        await Assert.That(face.Baseline).IsEqualTo(values[0x0C] / (double)values[0]);
        await Assert.That(face.Height).IsEqualTo(values[0x0D] / (double)values[0]);
    }
}
