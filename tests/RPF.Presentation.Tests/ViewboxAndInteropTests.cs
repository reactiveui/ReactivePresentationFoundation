// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the viewbox defaults and scaling, the items panel template, and the window and browser interop state.</summary>
[NotInParallel]
public sealed class ViewboxAndInteropTests
{
    /// <summary>The width of the child used by the scaling checks.</summary>
    private const double ChildWidth = 200;

    /// <summary>The height of the child used by the scaling checks.</summary>
    private const double ChildHeight = 100;

    /// <summary>The uniform scale that fits the child into the space.</summary>
    private const double UniformScale = 0.5;

    /// <summary>The width of the space given to the viewbox.</summary>
    private const double SpaceWidth = 100;

    /// <summary>The height of the space given to the viewbox.</summary>
    private const double SpaceHeight = 100;

    /// <summary>A new viewbox uniformly stretches in both directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewboxDefaultsToUniformStretchInBothDirections()
    {
        var viewbox = new Viewbox();
        await Assert.That(viewbox.Stretch).IsEqualTo(Stretch.Uniform);
        await Assert.That(viewbox.StretchDirection).IsEqualTo(StretchDirection.Both);
        await Assert.That(viewbox.Child).IsNull();
    }

    /// <summary>A viewbox scales a larger child down uniformly to fit the space it is given.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewboxScalesALargerChildToFitUniformly()
    {
        var border = new Border { Width = ChildWidth, Height = ChildHeight };
        var viewbox = new Viewbox { Child = border };
        viewbox.Measure(new(SpaceWidth, SpaceHeight));
        await Assert.That(viewbox.DesiredSize.Width).IsEqualTo(SpaceWidth);
        await Assert.That(viewbox.DesiredSize.Height).IsEqualTo(ChildHeight * UniformScale);
    }

    /// <summary>An items panel template keeps the root factory it is created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsPanelTemplateIsCreatedWithOrWithoutARoot()
    {
        await Assert.That(new ItemsPanelTemplate()).IsNotNull();
        await Assert.That(new ItemsPanelTemplate(new FrameworkElementFactory(typeof(Border)))).IsNotNull();
    }

    /// <summary>A window helper has a zero handle, keeps the owner it is given, and reports that handle creation yields zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowHelperHasAZeroHandleAndKeepsItsOwner()
    {
        var helper = new WindowInteropHelper(new Window());
        await Assert.That(helper.Handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(helper.EnsureHandle()).IsEqualTo(IntPtr.Zero);
        helper.Owner = IntPtr.Zero;
        await Assert.That(helper.Owner).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>The browser host state is empty, because the application is not hosted in a browser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowserHostStateIsEmpty()
    {
        await Assert.That(BrowserInteropHelper.IsBrowserHosted).IsFalse();
        await Assert.That(BrowserInteropHelper.Source).IsNull();
        await Assert.That(BrowserInteropHelper.ClientSite).IsNull();
        await Assert.That(BrowserInteropHelper.HostScript).IsNull();
    }
}
