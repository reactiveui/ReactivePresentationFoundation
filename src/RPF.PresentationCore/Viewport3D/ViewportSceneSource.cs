// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Media.Media3D;

namespace RPF.Presentation;

/// <summary>Prepares immutable scene snapshots on the owning UI thread and retains unchanged resources.</summary>
public sealed class ViewportSceneSource
{
    /// <summary>The maximum supported spotlight angle in degrees.</summary>
    private const double MaximumConeAngle = 180;

    /// <summary>The native ambient-light packet kind.</summary>
    private const uint AmbientLightKind = 0;

    /// <summary>The native directional-light packet kind.</summary>
    private const uint DirectionalLightKind = 1;

    /// <summary>The native point-light packet kind.</summary>
    private const uint PointLightKind = 2;

    /// <summary>The native spotlight packet kind.</summary>
    private const uint SpotLightKind = 3;

    /// <summary>The visual actor that owns all source mutation.</summary>
    private readonly Viewport3DVisual _owner;

    /// <summary>The retained stable instance identities and revisions.</summary>
    private readonly Dictionary<InstanceKey, ViewportInstance> _instanceStates = [];

    /// <summary>The instance keys reached during the current scene traversal.</summary>
    private readonly HashSet<InstanceKey> _seenInstances = [];

    /// <summary>The occurrence counters for models shared within a visual.</summary>
    private readonly Dictionary<(Visual3D Visual, GeometryModel3D Model), int> _occurrences = [];

    /// <summary>The reference-identity model path used to detect cycles.</summary>
    private readonly HashSet<Model3D> _modelPath = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>The immutable prepared mesh array.</summary>
    private ViewportMeshResource[] _meshes = [];

    /// <summary>The immutable prepared material array.</summary>
    private ViewportMaterialResource[] _materials = [];

    /// <summary>The immutable prepared instance array.</summary>
    private ViewportInstance[] _instances = [];

    /// <summary>The immutable prepared light array.</summary>
    private ViewportLight[] _lights = [];

    /// <summary>The cached immutable scene snapshot.</summary>
    private ViewportSceneSnapshot? _snapshot;

    /// <summary>The owner scene revision represented by prepared resources.</summary>
    private ulong _preparedSceneRevision;

    /// <summary>The owner camera revision represented by the cached snapshot.</summary>
    private ulong _preparedOwnerCameraRevision;

    /// <summary>The independent native camera packet revision.</summary>
    private ulong _cameraPacketRevision = 1;

    /// <summary>The independent native target revision.</summary>
    private ulong _targetRevision = 1;

    /// <summary>The accumulated scene bounds used by camera preparation.</summary>
    private Rect3D _sceneBounds = Rect3D.Empty;

    /// <summary>Prevents recursive owner notification while nested retirement still invalidates the target.</summary>
    private bool _notifyingRetirement;

    /// <summary>Initializes a new instance of the <see cref="ViewportSceneSource"/> class.</summary>
    /// <param name="owner">The visual actor that owns source mutation.</param>
    internal ViewportSceneSource(Viewport3DVisual owner)
    {
        _owner = owner;
        SourceId = SceneResourceIdentity.Next();
    }

    /// <summary>Notifies native consumers to retire a target after detach or zero-size layout.</summary>
    public event EventHandler<TargetRetiredEventArgs>? TargetRetired;

    /// <summary>Gets the stable managed viewport-source identity.</summary>
    public ulong SourceId { get; }

    /// <summary>Gets the current target revision, including its most recent retirement, on the owning dispatcher.</summary>
    public ulong TargetRevision
    {
        get
        {
            _owner.VerifyAccess();
            return _targetRevision;
        }
    }

    /// <summary>Prepares native-ready immutable data; workers may read the returned snapshot without accessing the visual tree.</summary>
    /// <param name="dpiScaleX">The finite positive horizontal device scale.</param>
    /// <param name="dpiScaleY">The finite positive vertical device scale.</param>
    /// <returns>The prepared immutable snapshot, or null when the viewport has no drawable area or camera.</returns>
    public ViewportSceneSnapshot? Prepare(double dpiScaleX, double dpiScaleY)
    {
        _owner.VerifyAccess();
        ValidateDeviceScale(dpiScaleX, dpiScaleY);
        var rectangle = _owner.Viewport;
        if (!Viewport3DVisual.HasDrawableArea(rectangle) || _owner.Camera is null)
        {
            return null;
        }

        var width = checked((int)Math.Ceiling(rectangle.Width * dpiScaleX));
        var height = checked((int)Math.Ceiling(rectangle.Height * dpiScaleY));
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        if (IsCurrentSnapshot(width, height))
        {
            return _snapshot;
        }

        if (_preparedSceneRevision != _owner.SceneRevision)
        {
            BuildScene();
        }

        UpdateTargetRevision(width, height);
        GetCamera(rectangle.Width / rectangle.Height, out var view, out var projection);
        UpdateCameraRevision(view, projection);
        _preparedOwnerCameraRevision = _owner.CameraRevision;
        _snapshot = new(
            new(SourceId, _owner.SceneRevision, _cameraPacketRevision, _targetRevision),
            new(width, height),
            new(view, projection),
            new(_meshes, _materials, _instances, _lights));
        return _snapshot;
    }

    /// <summary>Requests desktop painting after a bounded native poll makes a new frame available.</summary>
    public void NotifyFrameAvailable()
    {
        _owner.VerifyAccess();
        _owner.InvalidateVisual();
    }

    /// <summary>Projects each retained mesh box into viewport coordinates for relative brush sizing.</summary>
    /// <returns>The union of projected mesh bounds in viewport coordinates.</returns>
    internal Rect GetProjectedBounds() => ViewportProjectedBounds.Measure(_owner);

    /// <summary>Invalidates the target and completes every owner notification while preserving its first failure.</summary>
    internal void RetireTarget()
    {
        _owner.VerifyAccess();
        _targetRevision = checked(_targetRevision + 1);
        _snapshot = null;
        if (_notifyingRetirement)
        {
            return;
        }

        _notifyingRetirement = true;
        try
        {
            NotifyTargetRetired();
        }
        finally
        {
            _notifyingRetirement = false;
        }
    }

    /// <summary>Forgets instances of models that are no longer reachable within a visual.</summary>
    /// <param name="visual">The visual whose unreachable model instances are removed.</param>
    internal void PruneVisualModels(Visual3D visual)
    {
        HashSet<Model3D> reachable = [with(comparer: ReferenceEqualityComparer.Instance)];
        var pending = new Stack<Model3D>();
        if (visual.Model is { } root)
        {
            pending.Push(root);
        }

        while (pending.Count > 0)
        {
            var model = pending.Pop();
            if (!reachable.Add(model))
            {
                continue;
            }

            if (model is Model3DGroup { Children: { } children })
            {
                foreach (var child in children)
                {
                    pending.Push(child);
                }
            }
        }

        var removed = false;
        foreach (var key in GetInstanceKeys())
        {
            if (ReferenceEquals(key.Visual, visual) && !reachable.Contains(key.Model))
            {
                removed |= _instanceStates.Remove(key);
            }
        }

        if (!removed)
        {
            return;
        }

        ClearPreparedPackets();
    }

    /// <summary>Forgets instances belonging to a removed visual and, optionally, its descendants.</summary>
    /// <param name="removed">The removed visual whose instances are forgotten.</param>
    /// <param name="includeDescendants">Whether instances belonging to descendants are also forgotten.</param>
    internal void ForgetVisual(Visual3D removed, bool includeDescendants)
    {
        foreach (var key in GetInstanceKeys())
        {
            if (ReferenceEquals(key.Visual, removed) || (includeDescendants && removed.IsAncestorOf(key.Visual)))
            {
                _ = _instanceStates.Remove(key);
            }
        }

        ClearPreparedPackets();
    }

    /// <summary>Retains an array only when its ordered contents have changed.</summary>
    /// <typeparam name="T">The prepared array element type.</typeparam>
    /// <param name="current">The retained array to replace when its contents differ.</param>
    /// <param name="candidate">The newly prepared ordered array.</param>
    private static void ReplaceIfDifferent<T>(ref T[] current, T[] candidate)
    {
        if (current.Length == candidate.Length)
        {
            var comparer = EqualityComparer<T>.Default;
            var equal = true;
            for (var index = 0; index < current.Length; index++)
            {
                if (!comparer.Equals(current[index], candidate[index]))
                {
                    equal = false;
                    break;
                }
            }

            if (equal)
            {
                return;
            }
        }

        current = candidate;
    }

    /// <summary>Sorts unique mesh resources by their stable identities.</summary>
    /// <param name="meshes">The unique mesh resources keyed by stable identity.</param>
    /// <returns>The mesh resources ordered by stable identity.</returns>
    private static ViewportMeshResource[] OrderedMeshes(Dictionary<ulong, ViewportMeshResource> meshes)
    {
        var ordered = new ViewportMeshResource[meshes.Count];
        meshes.Values.CopyTo(ordered, 0);
        Array.Sort(ordered, static (left, right) => left.Id.CompareTo(right.Id));
        return ordered;
    }

    /// <summary>Sorts unique material resources by their stable identities.</summary>
    /// <param name="materials">The unique material resources keyed by stable identity.</param>
    /// <returns>The material resources ordered by stable identity.</returns>
    private static ViewportMaterialResource[] OrderedMaterials(Dictionary<ulong, ViewportMaterialResource> materials)
    {
        var ordered = new ViewportMaterialResource[materials.Count];
        materials.Values.CopyTo(ordered, 0);
        Array.Sort(ordered, static (left, right) => left.Id.CompareTo(right.Id));
        return ordered;
    }

    /// <summary>Adds a nonempty prepared material and returns its stable identity.</summary>
    /// <param name="material">The optional actor-owned material to prepare.</param>
    /// <param name="materials">The unique prepared materials accumulated by this traversal.</param>
    /// <returns>The nonempty material identity, or zero when there is no response.</returns>
    private static ulong AddMaterial(Material? material, Dictionary<ulong, ViewportMaterialResource> materials)
    {
        if (material is null)
        {
            return 0;
        }

        var resource = SceneMaterialPreparation.Get(material);
        if (resource.Layers.IsEmpty)
        {
            return 0;
        }

        materials[resource.Id] = resource;
        return resource.Id;
    }

    /// <summary>Prepares and validates one supported world-space light packet.</summary>
    /// <param name="light">The actor-owned supported light.</param>
    /// <param name="world">The accumulated world transform.</param>
    /// <returns>The validated immutable world-space light packet.</returns>
    private static ViewportLight CreateLight(Light light, Matrix3D world)
    {
        var position = GetLightPosition(light, world);
        var direction = GetLightDirection(light, world);
        var range = GetLightRange(light);
        var attenuation = GetLightAttenuation(light);
        var cone = GetLightCone(light);
        var kind = light switch
        {
            AmbientLight => AmbientLightKind,
            DirectionalLight => DirectionalLightKind,
            PointLight => PointLightKind,
            SpotLight => SpotLightKind,
            _ => throw new NotSupportedException("Unknown light type.")
        };
        return new(
            kind,
            SceneMaterialPreparation.Linear(light.Color),
            position,
            direction,
            range,
            attenuation.Constant,
            attenuation.Linear,
            attenuation.Quadratic,
            cone.Inner,
            cone.Outer);
    }

    /// <summary>Transforms and validates a positional light coordinate.</summary>
    /// <param name="light">The light whose optional position is prepared.</param>
    /// <param name="world">The accumulated world transform.</param>
    /// <returns>The finite world-space position, or the origin for a nonpositional light.</returns>
    private static Point3D GetLightPosition(Light light, Matrix3D world)
    {
        var position = light is PointLightBase positional ? world.Transform(positional.Position) : default;
        if (!SceneMath.IsFinite(position))
        {
            throw new ArgumentException("Light coordinates must be finite.");
        }

        return position;
    }

    /// <summary>Transforms, validates and normalizes a directional light coordinate.</summary>
    /// <param name="light">The light whose optional direction is prepared.</param>
    /// <param name="world">The accumulated world transform.</param>
    /// <returns>The normalized world-space direction, or zero for a nondirectional light.</returns>
    private static Vector3D GetLightDirection(Light light, Matrix3D world)
    {
        var direction = light switch
        {
            DirectionalLight directional => world.Transform(directional.Direction),
            SpotLight spot => world.Transform(spot.Direction),
            _ => default
        };
        if (!SceneMath.IsFinite(direction))
        {
            throw new ArgumentException("Light coordinates must be finite.");
        }

        if (light is DirectionalLight or SpotLight)
        {
            if (direction.LengthSquared == 0)
            {
                throw new ArgumentException("A directional light requires a nonzero direction.");
            }

            direction.Normalize();
        }

        return direction;
    }

    /// <summary>Maps infinite light range to the native unbounded sentinel and validates finite ranges.</summary>
    /// <param name="light">The light whose optional range is prepared.</param>
    /// <returns>The finite nonnegative range, or zero for an unbounded or nonpositional light.</returns>
    private static double GetLightRange(Light light)
    {
        var range = light is PointLightBase point ? point.Range : 0;
        if (double.IsPositiveInfinity(range))
        {
            range = 0;
        }

        if (!double.IsFinite(range) || range < 0)
        {
            throw new ArgumentException("The light range is invalid.");
        }

        return range;
    }

    /// <summary>Validates finite, nonnegative light attenuation coefficients.</summary>
    /// <param name="light">The light whose optional attenuation is prepared.</param>
    /// <returns>The validated constant, linear and quadratic coefficients.</returns>
    private static (double Constant, double Linear, double Quadratic) GetLightAttenuation(Light light)
    {
        var constant = light is PointLightBase point ? point.ConstantAttenuation : 1;
        var linear = light is PointLightBase linearPoint ? linearPoint.LinearAttenuation : 0;
        var quadratic = light is PointLightBase quadraticPoint ? quadraticPoint.QuadraticAttenuation : 0;
        ValidateAttenuation(constant);
        ValidateAttenuation(linear);
        ValidateAttenuation(quadratic);
        return (constant, linear, quadratic);
    }

    /// <summary>Rejects an invalid light attenuation coefficient.</summary>
    /// <param name="coefficient">The attenuation coefficient to validate.</param>
    private static void ValidateAttenuation(double coefficient)
    {
        if (double.IsFinite(coefficient) && coefficient >= 0)
        {
            return;
        }

        throw new ArgumentException("Light attenuation must be finite and nonnegative.");
    }

    /// <summary>Validates spotlight cone angles in degrees.</summary>
    /// <param name="light">The light whose optional spotlight angles are prepared.</param>
    /// <returns>The validated inner and outer angles in degrees, or zero for a nonspotlight.</returns>
    private static (double Inner, double Outer) GetLightCone(Light light)
    {
        var inner = light is SpotLight innerSpot ? innerSpot.InnerConeAngle : 0;
        var outer = light is SpotLight outerSpot ? outerSpot.OuterConeAngle : 0;
        ValidateConeAngle(inner);
        ValidateConeAngle(outer);
        return (inner, outer);
    }

    /// <summary>Rejects a nonfinite or unsupported spotlight cone angle.</summary>
    /// <param name="angle">The spotlight angle in degrees to validate.</param>
    private static void ValidateConeAngle(double angle)
    {
        if (double.IsFinite(angle) && angle >= 0 && angle <= MaximumConeAngle)
        {
            return;
        }

        throw new ArgumentException("Spotlight cone angles must be finite degrees in [0,180].");
    }

    /// <summary>Checks that both device scales are finite and positive.</summary>
    /// <param name="dpiScaleX">The horizontal device scale to validate.</param>
    /// <param name="dpiScaleY">The vertical device scale to validate.</param>
    private static void ValidateDeviceScale(double dpiScaleX, double dpiScaleY)
    {
        if (double.IsFinite(dpiScaleX) && double.IsFinite(dpiScaleY) && dpiScaleX > 0 && dpiScaleY > 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(dpiScaleX));
    }

    /// <summary>Notifies a fixed subscriber snapshot before rethrowing its first callback failure.</summary>
    private void NotifyTargetRetired()
    {
        if (TargetRetired?.GetInvocationList() is not { } callbacks)
        {
            return;
        }

        var args = new TargetRetiredEventArgs(SourceId, _targetRevision);
        ExceptionDispatchInfo? failure = null;
        foreach (var callback in callbacks)
        {
            try
            {
                ((EventHandler<TargetRetiredEventArgs>)callback)(this, args);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        failure?.Throw();
    }

    /// <summary>Checks all revisions and dimensions represented by the current snapshot.</summary>
    /// <param name="width">The required device-pixel width.</param>
    /// <param name="height">The required device-pixel height.</param>
    /// <returns>Whether the cached snapshot represents all current revisions and dimensions.</returns>
    private bool IsCurrentSnapshot(int width, int height) =>
        _snapshot is { } current && current.SceneRevision == _owner.SceneRevision &&
        _preparedOwnerCameraRevision == _owner.CameraRevision && current.PixelWidth == width && current.PixelHeight == height;

    /// <summary>Advances the target revision when the arranged dimensions change.</summary>
    /// <param name="width">The newly arranged device-pixel width.</param>
    /// <param name="height">The newly arranged device-pixel height.</param>
    private void UpdateTargetRevision(int width, int height)
    {
        if (_snapshot is not null && _snapshot.PixelWidth == width && _snapshot.PixelHeight == height)
        {
            return;
        }

        _targetRevision = checked(_targetRevision + 1);
    }

    /// <summary>Advances the camera packet revision when either owner state or prepared matrices change.</summary>
    /// <param name="view">The newly prepared view matrix.</param>
    /// <param name="projection">The newly prepared projection matrix.</param>
    private void UpdateCameraRevision(Matrix3D view, Matrix3D projection)
    {
        if (_snapshot is not null && _preparedOwnerCameraRevision == _owner.CameraRevision && _snapshot.View == view && _snapshot.Projection == projection)
        {
            return;
        }

        _cameraPacketRevision = checked(_cameraPacketRevision + 1);
    }

    /// <summary>Copies instance keys before a traversal removes dictionary entries.</summary>
    /// <returns>A copy of the retained instance keys that permits dictionary removal.</returns>
    private InstanceKey[] GetInstanceKeys()
    {
        var keys = new InstanceKey[_instanceStates.Count];
        _instanceStates.Keys.CopyTo(keys, 0);
        return keys;
    }

    /// <summary>Discards cached packets after a visual or model detaches.</summary>
    private void ClearPreparedPackets()
    {
        _snapshot = null;
        _meshes = [];
        _materials = [];
        _instances = [];
        _lights = [];
        _preparedSceneRevision = 0;
    }

    /// <summary>Traverses the actor-owned graph and retains unchanged immutable packet arrays.</summary>
    private void BuildScene()
    {
        var packets = new ScenePackets();
        _seenInstances.Clear();
        _occurrences.Clear();
        _modelPath.Clear();
        _sceneBounds = Rect3D.Empty;
        foreach (var child in _owner.Children)
        {
            VisitVisual(child, Matrix3D.Identity, packets);
        }

        foreach (var key in GetInstanceKeys())
        {
            if (!_seenInstances.Contains(key))
            {
                _ = _instanceStates.Remove(key);
            }
        }

        ReplaceIfDifferent(ref _meshes, OrderedMeshes(packets.Meshes));
        ReplaceIfDifferent(ref _materials, OrderedMaterials(packets.Materials));
        ReplaceIfDifferent(ref _instances, packets.Instances.ToArray());
        ReplaceIfDifferent(ref _lights, packets.Lights.ToArray());
        _preparedSceneRevision = _owner.SceneRevision;
    }

    /// <summary>Traverses a visual and composes its local transform with the parent world transform.</summary>
    /// <param name="visual">The visual to traverse.</param>
    /// <param name="parent">The accumulated parent world transform.</param>
    /// <param name="packets">The packet collections accumulated by this traversal.</param>
    private void VisitVisual(Visual3D visual, Matrix3D parent, ScenePackets packets)
    {
        var world = visual.Transform?.Value ?? Matrix3D.Identity;
        world.Append(parent);
        if (visual.Model is { } model)
        {
            VisitModel(model, visual, world, packets);
        }

        for (var index = 0; index < visual.ChildCount; index++)
        {
            VisitVisual(visual.ChildAt(index), world, packets);
        }
    }

    /// <summary>Traverses one model while rejecting cycles and unsupported world transforms.</summary>
    /// <param name="model">The model to traverse.</param>
    /// <param name="visual">The visual containing this model occurrence.</param>
    /// <param name="parent">The accumulated parent world transform.</param>
    /// <param name="packets">The packet collections accumulated by this traversal.</param>
    private void VisitModel(Model3D model, Visual3D visual, Matrix3D parent, ScenePackets packets)
    {
        if (!_modelPath.Add(model))
        {
            throw new InvalidOperationException("A cyclic model graph cannot become a scene snapshot.");
        }

        try
        {
            var world = model.Transform?.Value ?? Matrix3D.Identity;
            world.Append(parent);
            if (!SceneMath.IsFinite(world) || !world.IsAffine || !world.HasInverse)
            {
                throw new NotSupportedException("The native v1 renderer requires finite invertible affine world transforms.");
            }

            AddModelPackets(model, visual, world, packets);
        }
        finally
        {
            _ = _modelPath.Remove(model);
        }
    }

    /// <summary>Dispatches supported model kinds without altering graph traversal order.</summary>
    /// <param name="model">The supported model to dispatch.</param>
    /// <param name="visual">The visual containing this model occurrence.</param>
    /// <param name="world">The accumulated model world transform.</param>
    /// <param name="packets">The packet collections accumulated by this traversal.</param>
    private void AddModelPackets(Model3D model, Visual3D visual, Matrix3D world, ScenePackets packets)
    {
        if (model is GeometryModel3D { Geometry: MeshGeometry3D mesh } geometry)
        {
            AddGeometry(geometry, mesh, visual, world, packets);
        }
        else if (model is Model3DGroup { Children: { } children })
        {
            foreach (var child in children)
            {
                VisitModel(child, visual, world, packets);
            }
        }
        else if (model is Light light)
        {
            packets.Lights.Add(CreateLight(light, world));
        }
    }

    /// <summary>Adds a drawable geometry occurrence with stable identity and independently revised resources.</summary>
    /// <param name="model">The geometry model whose material responses are prepared.</param>
    /// <param name="mesh">The triangle mesh to prepare.</param>
    /// <param name="visual">The visual containing this geometry occurrence.</param>
    /// <param name="world">The accumulated geometry world transform.</param>
    /// <param name="packets">The packet collections accumulated by this traversal.</param>
    private void AddGeometry(GeometryModel3D model, MeshGeometry3D mesh, Visual3D visual, Matrix3D world, ScenePackets packets)
    {
        var front = AddMaterial(model.Material, packets.Materials);
        var back = AddMaterial(model.BackMaterial, packets.Materials);
        if (front == 0 && back == 0)
        {
            return;
        }

        var resource = SceneMeshPreparation.Get(mesh);
        if (resource.Indices.IsEmpty)
        {
            return;
        }

        packets.Meshes[resource.Id] = resource;
        var occurrenceKey = (visual, model);
        var occurrence = _occurrences.GetValueOrDefault(occurrenceKey);
        _occurrences[occurrenceKey] = checked(occurrence + 1);
        var key = new InstanceKey(visual, model, occurrence);
        _ = _seenInstances.Add(key);
        ViewportInstance instance;
        if (_instanceStates.TryGetValue(key, out var previous))
        {
            instance = new(previous.Id, previous.Revision, resource.Id, front, back, world);
            if (instance != previous)
            {
                instance = instance with { Revision = checked(previous.Revision + 1) };
            }
        }
        else
        {
            instance = new(SceneResourceIdentity.Next(), 1, resource.Id, front, back, world);
        }

        _instanceStates[key] = instance;
        packets.Instances.Add(instance);
        _sceneBounds.Union(SceneMath.TransformBounds(mesh.Bounds, world));
    }

    /// <summary>Prepares camera matrices and rejects unsupported native view or projection data.</summary>
    /// <param name="aspect">The positive arranged width-to-height ratio.</param>
    /// <param name="view">The prepared finite invertible affine view matrix.</param>
    /// <param name="projection">The prepared finite projection matrix.</param>
    private void GetCamera(double aspect, out Matrix3D view, out Matrix3D projection)
    {
        if (!SceneCameraPreparation.TryGetMatrices(_owner.Camera!, aspect, _sceneBounds, out view, out projection))
        {
            throw new InvalidOperationException("The camera cannot produce a finite projection.");
        }

        if (view.IsAffine && view.HasInverse && SceneMath.IsFinite(view) && SceneMath.IsFinite(projection))
        {
            return;
        }

        throw new NotSupportedException("The native v1 renderer requires a finite invertible affine view matrix and finite projection matrix.");
    }

    /// <summary>Identifies one model occurrence within a visual.</summary>
    /// <param name="Visual">The containing visual.</param>
    /// <param name="Model">The geometry model.</param>
    /// <param name="Occurrence">The occurrence index within that visual.</param>
    private readonly record struct InstanceKey(Visual3D Visual, GeometryModel3D Model, int Occurrence);

    /// <summary>Describes a source whose actor has retired its native target.</summary>
    public sealed class TargetRetiredEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="TargetRetiredEventArgs"/> class.</summary>
        /// <param name="sourceId">The stable source identity.</param>
        /// <param name="targetRevision">The retirement revision captured before any callback.</param>
        internal TargetRetiredEventArgs(ulong sourceId, ulong targetRevision)
        {
            SourceId = sourceId;
            TargetRevision = targetRevision;
        }

        /// <summary>Gets the stable identity whose native target was retired.</summary>
        public ulong SourceId { get; }

        /// <summary>Gets the retirement revision captured before callbacks; targets prepared at a greater revision are newer.</summary>
        public ulong TargetRevision { get; }
    }

    /// <summary>Accumulates one actor-owned traversal before immutable arrays are prepared.</summary>
    private sealed class ScenePackets
    {
        /// <summary>Gets unique mesh resources reached by the traversal.</summary>
        public Dictionary<ulong, ViewportMeshResource> Meshes { get; } = [];

        /// <summary>Gets unique material resources reached by the traversal.</summary>
        public Dictionary<ulong, ViewportMaterialResource> Materials { get; } = [];

        /// <summary>Gets instances in visual and model traversal order.</summary>
        public List<ViewportInstance> Instances { get; } = [];

        /// <summary>Gets lights in visual and model traversal order.</summary>
        public List<ViewportLight> Lights { get; } = [];
    }
}
