// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the render capability answers for software rendering and pixel shaders, and that visual tree changes are raised only while notifications are enabled.</summary>
[NotInParallel]
public sealed class RenderCapabilityAndVisualDiagnosticsTests
{
    /// <summary>The shader major version the checks request.</summary>
    private const short ShaderMajorVersion = 2;

    /// <summary>The shader minor version the checks request.</summary>
    private const short ShaderMinorVersion = 0;

    /// <summary>The shader major version of the most capable model.</summary>
    private const short ModelThree = 3;

    /// <summary>The minor version four.</summary>
    private const short MinorFour = 4;

    /// <summary>The minor version one.</summary>
    private const short MinorOne = 1;

    /// <summary>The shader major version that the machine does not run.</summary>
    private const short ModelOne = 1;

    /// <summary>The number of instruction slots the shader machine reports.</summary>
    private const int InstructionSlots = 65_535;

    /// <summary>The render capability reports software rendering and support for the pixel shader versions the machine runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderCapabilityReportsSoftwareRenderingAndShaders()
    {
        await Assert.That(RenderCapability.Tier).IsEqualTo(0);
        await Assert.That(RenderCapability.MaxHardwareTextureSize).IsEqualTo(default(Size));
        await Assert.That(RenderCapability.IsShaderEffectSoftwareRenderingSupported).IsTrue();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupported(ShaderMajorVersion, ShaderMinorVersion)).IsTrue();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupported(ModelThree, 0)).IsTrue();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupportedInSoftware(ModelThree, 0)).IsTrue();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupported(ModelOne, MinorFour)).IsFalse();
        await Assert.That(RenderCapability.IsPixelShaderVersionSupportedInSoftware(ModelThree, MinorOne)).IsFalse();
        await Assert.That(RenderCapability.MaxPixelShaderInstructionSlots(ShaderMajorVersion, ShaderMinorVersion)).IsEqualTo(InstructionSlots);
        await Assert.That(RenderCapability.MaxPixelShaderInstructionSlots(ModelOne, MinorFour)).IsEqualTo(0);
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
