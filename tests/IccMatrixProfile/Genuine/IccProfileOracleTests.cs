// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace IccMatrixProfile.Genuine;

/// <summary>Checks real ICC fixtures with the pinned Windows WPF implementation.</summary>
public sealed class IccProfileOracleTests
{
    /// <summary>The input profile channels.</summary>
    private static readonly float[] Channels = [0.5F, 0.25F, 0.75F];

    /// <summary>Both profiles load and preserve their native channel values on WPF 10.0.13.</summary>
    /// <param name="profile">The ICC file name.</param>
    /// <param name="red">The expected red byte.</param>
    /// <param name="green">The expected green byte.</param>
    /// <param name="blue">The expected blue byte.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("sRGB-v2-nano.icc", 128, 64, 191)]
    [Arguments("AdobeCompat-v2.icc", 146, 61, 196)]
    public async Task WpfLoadsProfileAndConvertsChannels(string profile, byte red, byte green, byte blue)
    {
        await Assert.That(RuntimeInformation.FrameworkDescription).IsEqualTo(".NET 10.0.13");
        var uri = new Uri(Path.Combine(AppContext.BaseDirectory, profile));
        var color = Color.FromAValues(1, Channels, uri);
        await Assert.That(color.ColorContext.ProfileUri).IsEqualTo(uri);
        await Assert.That(color.GetNativeColorValues()).IsEquivalentTo(Channels);
        await Assert.That(color.R).IsEqualTo(red);
        await Assert.That(color.G).IsEqualTo(green);
        await Assert.That(color.B).IsEqualTo(blue);
    }
}
