// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;
using RPF.Presentation;

namespace RPF.Platform.Tests;

/// <summary>Checks which material of the Cocoa visual effect view each window backdrop draws.</summary>
public sealed class MacBackdropPlanTests
{
    /// <summary>Each backdrop maps to a material, and no backdrop needs no view.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <param name="visible">Whether a view is needed.</param>
    /// <param name="material">The expected material.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowBackdropKind.None, false, 0L)]
    [Arguments(WindowBackdropKind.Auto, true, MacBackdropPlan.WindowBackground)]
    [Arguments(WindowBackdropKind.MainWindow, true, MacBackdropPlan.WindowBackground)]
    [Arguments(WindowBackdropKind.TabbedWindow, true, MacBackdropPlan.Titlebar)]
    [Arguments(WindowBackdropKind.TransientWindow, true, MacBackdropPlan.Popover)]
    public async Task BackdropMapsToAMaterial(WindowBackdropKind kind, bool visible, long material)
    {
        var plan = MacBackdropPlan.Of(kind);

        using (Assert.Multiple())
        {
            await Assert.That(plan.Visible).IsEqualTo(visible);
            await Assert.That(plan.Material).IsEqualTo(material);
        }
    }
}
