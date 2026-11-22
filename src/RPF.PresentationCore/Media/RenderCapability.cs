// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reports the rendering capabilities of the platform. Rendering is done in software, so there is no hardware tier, and pixel shaders run in the shader machine.</summary>
public static class RenderCapability
{
    /// <summary>The most instruction slots the software shader machine runs for one shader.</summary>
    private const int MaximumInstructionSlots = RPF.Presentation.Shaders.ShaderBytecodeReader.MaximumStatements;

    /// <summary>The render tier that reports software rendering only.</summary>
    private const int SoftwareTier = 0;

    /// <summary>Stores the subscribers to the tier change event.</summary>
    private static EventHandler? _tierChanged;

    /// <summary>Occurs when the render tier changes. The tier is fixed on this platform, so the event is never raised.</summary>
    public static event EventHandler TierChanged
    {
        add => _tierChanged += value;
        remove => _tierChanged -= value;
    }

    /// <summary>Gets whether shader effects render in software. They do, on every platform.</summary>
    public static bool IsShaderEffectSoftwareRenderingSupported => true;

    /// <summary>Gets the largest texture the hardware can hold. There is no hardware, so the size is zero.</summary>
    public static Size MaxHardwareTextureSize => new(0, 0);

    /// <summary>Gets the render tier. The software tier reports that only software rendering is available.</summary>
    public static int Tier => SoftwareTier;

    /// <summary>Reports whether the renderer runs a pixel shader version. The renderer is the software shader machine, which runs ps_2_0, ps_2_x and ps_3_0.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>Whether the version is 2.0, 2.1 or 3.0.</returns>
    public static bool IsPixelShaderVersionSupported(short majorVersionRequested, short minorVersionRequested) =>
        RPF.Presentation.Shaders.ShaderBytecodeReader.IsSupportedVersion(majorVersionRequested, minorVersionRequested);

    /// <summary>Reports whether software rendering supports a pixel shader version.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>Whether the version is 2.0, 2.1 or 3.0.</returns>
    public static bool IsPixelShaderVersionSupportedInSoftware(short majorVersionRequested, short minorVersionRequested) =>
        IsShaderEffectSoftwareRenderingSupported && IsPixelShaderVersionSupported(majorVersionRequested, minorVersionRequested);

    /// <summary>Gets the number of instruction slots a pixel shader version provides.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>The most instructions the shader machine runs for a supported version, which is the same for every version, or zero for a version it does not run.</returns>
    public static int MaxPixelShaderInstructionSlots(short majorVersionRequested, short minorVersionRequested) =>
        IsPixelShaderVersionSupported(majorVersionRequested, minorVersionRequested) ? MaximumInstructionSlots : 0;
}
