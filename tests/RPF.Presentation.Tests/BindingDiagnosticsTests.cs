// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="BindingDiagnostics"/> is inert without an attached diagnostics tool.</summary>
public sealed class BindingDiagnosticsTests
{
    /// <summary>Subscribing without a debugger neither throws nor delivers events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SubscribingWithoutDebuggerIsHarmless()
    {
        var raised = 0;
        EventHandler<BindingFailedEventArgs> handler = (_, _) => raised++;

        BindingDiagnostics.BindingFailed += handler;
        BindingDiagnostics.BindingFailed -= handler;

        await Assert.That(raised).IsEqualTo(0);
    }
}
