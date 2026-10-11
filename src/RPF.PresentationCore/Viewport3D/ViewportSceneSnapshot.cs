// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation;

/// <summary>Contains immutable prepared scene data without managed visual/Freezable or native-pointer ownership.</summary>
public sealed class ViewportSceneSnapshot
{
    /// <summary>The immutable prepared mesh resources.</summary>
    private readonly ViewportMeshResource[] _meshes;

    /// <summary>The immutable prepared material resources.</summary>
    private readonly ViewportMaterialResource[] _materials;

    /// <summary>The immutable stable instance records.</summary>
    private readonly ViewportInstance[] _instances;

    /// <summary>The immutable world-space light records.</summary>
    private readonly ViewportLight[] _lights;

    /// <summary>Initializes a new instance of the <see cref="ViewportSceneSnapshot"/> class.</summary>
    /// <param name="identity">The stable source identity and independent revisions.</param>
    /// <param name="target">The arranged device-pixel dimensions.</param>
    /// <param name="camera">The immutable prepared camera matrices.</param>
    /// <param name="resources">The immutable resource arrays retained by this snapshot.</param>
    internal ViewportSceneSnapshot(in Identity identity, Target target, in CameraMatrices camera, in Resources resources)
    {
        SourceId = identity.SourceId;
        SceneRevision = identity.SceneRevision;
        CameraRevision = identity.CameraRevision;
        TargetRevision = identity.TargetRevision;
        PixelWidth = target.PixelWidth;
        PixelHeight = target.PixelHeight;
        View = camera.View;
        Projection = camera.Projection;
        _meshes = resources.Meshes;
        _materials = resources.Materials;
        _instances = resources.Instances;
        _lights = resources.Lights;
    }

    /// <summary>Gets the stable viewport-source identity.</summary>
    public ulong SourceId { get; }

    /// <summary>Gets the scene revision used for instance changes and removals.</summary>
    public ulong SceneRevision { get; }

    /// <summary>Gets the independent camera revision.</summary>
    public ulong CameraRevision { get; }

    /// <summary>Gets the native target revision for size and DPI changes.</summary>
    public ulong TargetRevision { get; }

    /// <summary>Gets the arranged pixel width.</summary>
    public int PixelWidth { get; }

    /// <summary>Gets the arranged pixel height.</summary>
    public int PixelHeight { get; }

    /// <summary>Gets the f64 WPF row-vector view matrix.</summary>
    public Matrix3D View { get; }

    /// <summary>Gets the f64 depth-zero-to-one projection matrix.</summary>
    public Matrix3D Projection { get; }

    /// <summary>Gets immutable mesh resources; unchanged resources retain their buffers.</summary>
    public ReadOnlyMemory<ViewportMeshResource> Meshes => _meshes;

    /// <summary>Gets immutable ordered material resources.</summary>
    public ReadOnlyMemory<ViewportMaterialResource> Materials => _materials;

    /// <summary>Gets stable instances whose revisions change only when their transform or resource identities change.</summary>
    public ReadOnlyMemory<ViewportInstance> Instances => _instances;

    /// <summary>Gets the immutable world-space light records.</summary>
    public ReadOnlyMemory<ViewportLight> Lights => _lights;

    /// <summary>Groups independent scene, camera and target identities.</summary>
    /// <param name="SourceId">The stable source identity.</param>
    /// <param name="SceneRevision">The scene revision.</param>
    /// <param name="CameraRevision">The camera revision.</param>
    /// <param name="TargetRevision">The native target revision.</param>
    internal readonly record struct Identity(ulong SourceId, ulong SceneRevision, ulong CameraRevision, ulong TargetRevision);

    /// <summary>Groups the arranged device-pixel dimensions.</summary>
    /// <param name="PixelWidth">The arranged pixel width.</param>
    /// <param name="PixelHeight">The arranged pixel height.</param>
    internal readonly record struct Target(int PixelWidth, int PixelHeight);

    /// <summary>Groups the prepared row-vector camera matrices.</summary>
    /// <param name="View">The finite invertible affine view matrix.</param>
    /// <param name="Projection">The finite projection matrix.</param>
    internal readonly record struct CameraMatrices(Matrix3D View, Matrix3D Projection);

    /// <summary>Groups immutable resources retained by a scene snapshot.</summary>
    /// <param name="Meshes">The mesh resource array.</param>
    /// <param name="Materials">The material resource array.</param>
    /// <param name="Instances">The instance record array.</param>
    /// <param name="Lights">The light record array.</param>
    internal readonly record struct Resources(
        ViewportMeshResource[] Meshes,
        ViewportMaterialResource[] Materials,
        ViewportInstance[] Instances,
        ViewportLight[] Lights);
}
