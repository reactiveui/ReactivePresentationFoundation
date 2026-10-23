// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>One viewport: its clear colour, camera, lights, scene and render targets.</summary>
internal sealed class ViewportState : IDisposable
{
    /// <summary>The fixed bytes charged per viewport.</summary>
    private const ulong BaseBytes = 96;

    /// <summary>The bytes charged per light the context allows.</summary>
    private const ulong LightBytes = 64;

    /// <summary>The budget charge for the viewport record.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>Initializes a new instance of the <see cref="ViewportState"/> class.</summary>
    /// <param name="revision">The revision of the first description.</param>
    /// <param name="clear">The clear colour.</param>
    /// <param name="targets">The render targets, owned by the new viewport; null for an empty viewport.</param>
    /// <param name="charge">The budget charge.</param>
    internal ViewportState(ulong revision, NativeColor clear, RenderTargets? targets, BudgetCharge charge)
    {
        Revision = revision;
        Clear = clear;
        Targets = targets;
        _charge = charge;
    }

    /// <summary>Gets or sets the revision of the latest description.</summary>
    internal ulong Revision { get; set; }

    /// <summary>Gets or sets the clear colour in linear light.</summary>
    internal NativeColor Clear { get; set; }

    /// <summary>Gets or sets the render targets, or null when the viewport has no pixels.</summary>
    internal RenderTargets? Targets { get; set; }

    /// <summary>Gets the revision of the latest camera.</summary>
    internal ulong CameraRevision { get; private set; }

    /// <summary>Gets the revision of the latest lights.</summary>
    internal ulong LightRevision { get; private set; }

    /// <summary>Gets or sets the revision of the latest scene change.</summary>
    internal ulong SceneRevision { get; set; }

    /// <summary>Gets the view-projection matrix, row-major.</summary>
    internal double[] ViewProjection { get; private set; } = ViewportMath.Identity();

    /// <summary>Gets the camera position in world space.</summary>
    internal Vector3 Eye { get; private set; }

    /// <summary>Gets a value indicating whether the view matrix mirrors geometry.</summary>
    internal bool CameraMirrored { get; private set; }

    /// <summary>Gets the lights.</summary>
    internal LightValues[] Lights { get; private set; } = [];

    /// <summary>Gets the instances by object identity.</summary>
    internal Dictionary<ulong, SceneInstance> Instances { get; } = [];

    /// <summary>Gets the revision of each removed object, which stops older upserts from resurrecting it.</summary>
    internal Dictionary<ulong, ulong> Tombstones { get; } = [];

    /// <inheritdoc />
    public void Dispose()
    {
        ClearScene();
        Targets?.Release();
        Targets = null;
        _charge.Dispose();
    }

    /// <summary>Computes the charge for a viewport record.</summary>
    /// <param name="maxLights">The context's light limit.</param>
    /// <returns>The bytes.</returns>
    internal static ulong RecordBytes(uint maxLights) => BaseBytes + (maxLights * LightBytes);

    /// <summary>Records a camera.</summary>
    /// <param name="viewProjection">The view-projection matrix, row-major.</param>
    /// <param name="eye">The camera position in world space.</param>
    /// <param name="mirrored">Whether the view matrix mirrors geometry.</param>
    /// <param name="revision">The camera revision.</param>
    internal void SetCamera(double[] viewProjection, Vector3 eye, bool mirrored, ulong revision)
    {
        ViewProjection = viewProjection;
        Eye = eye;
        CameraMirrored = mirrored;
        CameraRevision = revision;
    }

    /// <summary>Records the lights.</summary>
    /// <param name="lights">The validated lights.</param>
    /// <param name="revision">The light revision.</param>
    internal void SetLights(LightValues[] lights, ulong revision)
    {
        Lights = lights;
        LightRevision = revision;
    }

    /// <summary>Gets the latest revision known for an object, live or removed.</summary>
    /// <param name="id">The object identity.</param>
    /// <returns>The revision, or zero when the object was never seen.</returns>
    internal ulong RevisionOf(ulong id)
    {
        if (Instances.TryGetValue(id, out var instance))
        {
            return instance.Record.Revision;
        }

        return Tombstones.TryGetValue(id, out var removed) ? removed : 0;
    }

    /// <summary>Disposes every instance and clears the scene.</summary>
    internal void ClearScene()
    {
        foreach (var instance in Instances.Values)
        {
            instance.Dispose();
        }

        Instances.Clear();
        Tombstones.Clear();
    }
}
