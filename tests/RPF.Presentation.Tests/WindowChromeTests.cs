// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the window chrome property values and validation.</summary>
public sealed class WindowChromeTests
{
    /// <summary>The caption height used by tests.</summary>
    private const double Caption = 30;

    /// <summary>A negative glass side used by tests.</summary>
    private const double NegativeSide = -2;

    /// <summary>Verifies the documented defaults.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        WindowChrome chrome = new();

        await Assert.That(chrome.CaptionHeight).IsEqualTo(0D);
        await Assert.That(chrome.UseAeroCaptionButtons).IsTrue();
        await Assert.That(chrome.NonClientFrameEdges).IsEqualTo(NonClientFrameEdges.None);
        await Assert.That(WindowChrome.GlassFrameCompleteThickness.Left).IsEqualTo(-1D);
    }

    /// <summary>Verifies validation rejects negative values and negative glass thickness coerces to complete glass.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ValidationAndCoercion()
    {
        WindowChrome chrome = new() { CaptionHeight = Caption };
        await Assert.That(chrome.CaptionHeight).IsEqualTo(Caption);
        await Assert.That(() => chrome.CaptionHeight = -1).Throws<ArgumentException>();
        await Assert.That(() => chrome.ResizeBorderThickness = new(-1)).Throws<ArgumentException>();

        chrome.GlassFrameThickness = new(1, NegativeSide, 1, 1);
        await Assert.That(chrome.GlassFrameThickness).IsEqualTo(WindowChrome.GlassFrameCompleteThickness);
    }

    /// <summary>Verifies attached properties and cloning.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AttachedPropertiesAndClone()
    {
        Button button = new();
        WindowChrome.SetIsHitTestVisibleInChrome(button, true);
        WindowChrome.SetResizeGripDirection(button, ResizeGripDirection.Left);
        WindowChrome chrome = new() { CaptionHeight = Caption };
        var clone = (WindowChrome)chrome.Clone();

        await Assert.That(WindowChrome.GetIsHitTestVisibleInChrome(button)).IsTrue();
        await Assert.That(WindowChrome.GetResizeGripDirection(button)).IsEqualTo(ResizeGripDirection.Left);
        await Assert.That(clone.CaptionHeight).IsEqualTo(Caption);
    }
}
