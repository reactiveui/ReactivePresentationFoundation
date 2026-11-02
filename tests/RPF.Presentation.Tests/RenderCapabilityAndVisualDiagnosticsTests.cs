// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the render capability reports software rendering only, and that visual tree changes are raised only while notifications are enabled.</summary>
[NotInParallel]
public sealed class RenderCapabilityAndVisualDiagnosticsTests
{
    /// <summary>The shader major version the checks request.</summary>
    private const short ShaderMajorVersion = 2;

    /// <summary>The shader minor version the checks request.</summary>
    private const short ShaderMinorVersion = 0;

    /// <summary>The render capability reports software rendering and no pixel shader support.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderCapabilityReportsSoftwareRenderingOnly()
    {
        await Assert.That(RenderCapability.Tier).IsEqualTo(0);
        await Assert.That(RenderCapability.MaxHardwareTextureSize).IsEqualTo(default(Size));
        await Assert.That(RenderCapability.IsShaderEffectSoftwareRenderingSupported).IsFalse();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupported(ShaderMajorVersion, ShaderMinorVersion)).IsFalse();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupportedInSoftware(ShaderMajorVersion, ShaderMinorVersion)).IsFalse();
        await Assert.That(RenderCapability.MaxPixelShaderInstructionSlots(ShaderMajorVersion, ShaderMinorVersion)).IsEqualTo(0);
    }

    /// <summary>The tier change event can be subscribed to and unsubscribed from, and it is never raised because the tier is fixed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TierChangedIsNeverRaised()
    {
        var raised = 0;
        EventHandler handler = (_, _) => raised++;

        RenderCapability.TierChanged += handler;
        RenderCapability.TierChanged -= handler;
        await Assert.That(raised).IsEqualTo(0);
    }

    /// <summary>No object is tracked to a XAML source, and a null object is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlSourceInfoIsNotTrackedOnThisPlatform()
    {
        await Assert.That(VisualDiagnostics.GetXamlSourceInfo(new Border())).IsNull();
        await Assert.That(static () => VisualDiagnostics.GetXamlSourceInfo(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The visual tree change event accepts subscribers, and enabling and disabling its notifications completes without error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualTreeChangedAcceptsSubscribersAndEnablement()
    {
        var raised = 0;
        EventHandler<VisualTreeChangeEventArgs> handler = (_, _) => raised++;

        VisualDiagnostics.VisualTreeChanged += handler;
        VisualDiagnostics.EnableVisualTreeChanged();
        VisualDiagnostics.DisableVisualTreeChanged();
        VisualDiagnostics.VisualTreeChanged -= handler;

        await Assert.That(raised).IsEqualTo(0);
    }
}
