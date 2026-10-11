// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Tests the system parameter surface.</summary>
public class SystemParametersSurfaceTests
{
    /// <summary>Verifies resource keys are stable and metrics are positive.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task KeysAreStableAndMetricsArePopulated()
    {
        await Assert.That(SystemParameters.ScrollWidthKey).IsSameReferenceAs(SystemParameters.ScrollWidthKey);
        await Assert.That(SystemParameters.ScrollWidth).IsGreaterThan(0);
        await Assert.That(SystemParameters.WheelScrollLines).IsGreaterThan(0);
        await Assert.That(SystemParameters.WorkArea.IsEmpty).IsFalse();
    }
}
