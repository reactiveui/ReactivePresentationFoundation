// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reports the rendering capabilities of the platform. Rendering is done in software, so no hardware tier, texture size or pixel shader version is available.</summary>
public static class RenderCapability
{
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

    /// <summary>Gets whether shader effects render in software. They do not on this platform.</summary>
    public static bool IsShaderEffectSoftwareRenderingSupported => false;

    /// <summary>Gets the largest texture the hardware can hold. There is no hardware, so the size is zero.</summary>
    public static Size MaxHardwareTextureSize => new(0, 0);

    /// <summary>Gets the render tier. The software tier reports that only software rendering is available.</summary>
    public static int Tier => SoftwareTier;

    /// <summary>Reports whether the hardware supports a pixel shader version. There is no hardware, so none does.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>Always false.</returns>
    public static bool IsPixelShaderVersionSupported(short majorVersionRequested, short minorVersionRequested)
    {
        _ = majorVersionRequested;
        _ = minorVersionRequested;
        return false;
    }

    /// <summary>Reports whether software rendering supports a pixel shader version. Pixel shaders do not run in software on this platform.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>Always false.</returns>
    public static bool IsPixelShaderVersionSupportedInSoftware(short majorVersionRequested, short minorVersionRequested) =>
        IsShaderEffectSoftwareRenderingSupported && IsPixelShaderVersionSupported(majorVersionRequested, minorVersionRequested);

    /// <summary>Gets the number of instruction slots a pixel shader version provides. None are provided on this platform.</summary>
    /// <param name="majorVersionRequested">The major shader version.</param>
    /// <param name="minorVersionRequested">The minor shader version.</param>
    /// <returns>Always zero.</returns>
    public static int MaxPixelShaderInstructionSlots(short majorVersionRequested, short minorVersionRequested)
    {
        _ = majorVersionRequested;
        _ = minorVersionRequested;
        return 0;
    }
}
