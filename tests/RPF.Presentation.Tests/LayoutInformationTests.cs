// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout information reported for elements and dispatchers.</summary>
public sealed class LayoutInformationTests
{
    /// <summary>The slot an element reports after it is arranged.</summary>
    private static readonly Rect ArrangedSlot = new(1, 2, 30, 40);

    /// <summary>The layout slot reports the rectangle the element was arranged into.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LayoutSlotReportsTheArrangedRectangle()
    {
        var border = new Border();
        border.Arrange(ArrangedSlot);

        await Assert.That(LayoutInformation.GetLayoutSlot(border)).IsEqualTo(ArrangedSlot);
    }

    /// <summary>An element that layout does not clip reports no clip geometry.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UnclippedElementReportsNoLayoutClip()
    {
        await Assert.That(LayoutInformation.GetLayoutClip(new Border())).IsNull();
    }

    /// <summary>A dispatcher with no failed layout reports no exception element.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherWithoutFailedLayoutReportsNoExceptionElement()
    {
        await Assert.That(LayoutInformation.GetLayoutExceptionElement(new Border().Dispatcher)).IsNull();
    }

    /// <summary>The layout information members reject null arguments.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LayoutInformationRejectsNullArguments()
    {
        await Assert.That(static () => LayoutInformation.GetLayoutSlot(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LayoutInformation.GetLayoutClip(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LayoutInformation.GetLayoutExceptionElement(null!)).Throws<ArgumentNullException>();
    }
}
