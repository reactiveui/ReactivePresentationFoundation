// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the input state of an element, which WPF registers without framework metadata, does not queue layout work.</summary>
public sealed class InputStateLayoutTests
{
    /// <summary>The extent of the element.</summary>
    private const double Extent = 20;

    /// <summary>Verifies that the pointer entering and leaving an element leaves its measurement and arrangement valid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseOverDoesNotInvalidateLayout()
    {
        var element = new Border { Width = Extent, Height = Extent };
        element.Measure(new(Extent, Extent));
        element.Arrange(new(0, 0, Extent, Extent));

        SetState(element, "SetMouseOver", true);
        SetState(element, "SetMouseDirectlyOver", true);
        var validWhileOver = (element.IsMeasureValid, element.IsArrangeValid);
        SetState(element, "SetMouseOver", false);
        SetState(element, "SetMouseDirectlyOver", false);

        await Assert.That(element.IsMouseOver).IsFalse();
        await Assert.That(validWhileOver).IsEqualTo((true, true));
        await Assert.That((element.IsMeasureValid, element.IsArrangeValid)).IsEqualTo((true, true));
    }

    /// <summary>Publishes an input state of an element, as the input system does.</summary>
    /// <param name="element">The element.</param>
    /// <param name="method">The name of the internal publishing method.</param>
    /// <param name="value">The state.</param>
    private static void SetState(UIElement element, string method, bool value) =>
        _ = typeof(UIElement).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(element, [value]);
}
#endif
