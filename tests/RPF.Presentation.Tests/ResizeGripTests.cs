// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that resize grips are controls that can be created.</summary>
public sealed class ResizeGripTests
{
    /// <summary>Resize grips derive from the control base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsControl()
    {
        await Assert.That(new ResizeGrip() is Control).IsTrue();
    }
}
