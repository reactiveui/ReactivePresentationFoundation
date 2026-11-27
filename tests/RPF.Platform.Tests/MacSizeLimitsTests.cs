// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the conversion of the size limits of a WPF window to the limits of a Cocoa window, which needs no Cocoa APIs.</summary>
public sealed class MacSizeLimitsTests
{
    /// <summary>The width that the tests use as a limit.</summary>
    private const double SampleWidth = 320;

    /// <summary>The height that the tests use as a limit.</summary>
    private const double SampleHeight = 200;

    /// <summary>The width that the tests use as a maximum.</summary>
    private const double LargeWidth = 1280;

    /// <summary>The height that the tests use as a maximum.</summary>
    private const double LargeHeight = 800;

    /// <summary>Finite limits pass unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FiniteLimitsPassUnchanged()
    {
        var limits = MacSizeLimits.From(SampleWidth, SampleHeight, LargeWidth, LargeHeight);

        using (Assert.Multiple())
        {
            await Assert.That(limits.MinWidth).IsEqualTo(SampleWidth);
            await Assert.That(limits.MinHeight).IsEqualTo(SampleHeight);
            await Assert.That(limits.MaxWidth).IsEqualTo(LargeWidth);
            await Assert.That(limits.MaxHeight).IsEqualTo(LargeHeight);
        }
    }

    /// <summary>Infinite and undefined maximums mean no limit, and undefined minimums mean none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InfiniteAndUndefinedValuesMeanNoLimit()
    {
        var limits = MacSizeLimits.From(double.NaN, -1, double.PositiveInfinity, double.NaN);

        await Assert.That(limits).IsEqualTo(MacSizeLimits.None);
    }

    /// <summary>A maximum below the minimum is raised to the minimum, because the minimum wins in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximumBelowMinimumIsRaisedToTheMinimum()
    {
        var limits = MacSizeLimits.From(LargeWidth, LargeHeight, SampleWidth, SampleHeight);

        using (Assert.Multiple())
        {
            await Assert.That(limits.MaxWidth).IsEqualTo(LargeWidth);
            await Assert.That(limits.MaxHeight).IsEqualTo(LargeHeight);
        }
    }

    /// <summary>A size is limited on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizesAreConstrainedToTheLimits()
    {
        var limits = MacSizeLimits.From(SampleWidth, SampleHeight, LargeWidth, LargeHeight);

        using (Assert.Multiple())
        {
            await Assert.That(limits.ConstrainWidth(1)).IsEqualTo(SampleWidth);
            await Assert.That(limits.ConstrainWidth(double.MaxValue)).IsEqualTo(LargeWidth);
            await Assert.That(limits.ConstrainHeight(1)).IsEqualTo(SampleHeight);
            await Assert.That(limits.ConstrainHeight(double.MaxValue)).IsEqualTo(LargeHeight);
        }
    }

    /// <summary>A window without limits keeps any size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoLimitsKeepAnySize() =>
        await Assert.That(MacSizeLimits.None.ConstrainWidth(LargeWidth)).IsEqualTo(LargeWidth);
}
