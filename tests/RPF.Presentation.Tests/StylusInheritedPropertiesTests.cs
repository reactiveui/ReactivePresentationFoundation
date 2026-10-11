// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the stylus feature properties are inherited by framework elements and framework content elements.</summary>
public sealed class StylusInheritedPropertiesTests
{
    /// <summary>A value set on a parent reaches its children for every one of the four properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValuesAreInheritedByChildren()
    {
        var child = new Border();
        var parent = new Border { Child = child };
        Stylus.SetIsPressAndHoldEnabled(parent, false);
        Stylus.SetIsFlicksEnabled(parent, false);
        Stylus.SetIsTapFeedbackEnabled(parent, false);
        Stylus.SetIsTouchFeedbackEnabled(parent, false);
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(child)).IsFalse();
        await Assert.That(Stylus.GetIsFlicksEnabled(child)).IsFalse();
        await Assert.That(Stylus.GetIsTapFeedbackEnabled(child)).IsFalse();
        await Assert.That(Stylus.GetIsTouchFeedbackEnabled(child)).IsFalse();
    }

    /// <summary>The properties are on by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValuesAreOnByDefault()
    {
        var element = new Border();
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(element)).IsTrue();
        await Assert.That(Stylus.GetIsFlicksEnabled(element)).IsTrue();
    }

    /// <summary>A framework content element inherits the value of its parent element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementsInheritTheValue()
    {
        var run = new Run("x");
        var paragraph = new Paragraph(run);
        Stylus.SetIsFlicksEnabled(paragraph, false);
        await Assert.That(Stylus.GetIsFlicksEnabled(run)).IsFalse();
    }
}
