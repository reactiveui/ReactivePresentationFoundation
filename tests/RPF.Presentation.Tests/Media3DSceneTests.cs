// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies independently authored scene mathematics and resource ownership.</summary>
public sealed class Media3DSceneTests
{
    /// <summary>The independently specified 2 analytical fixture value.</summary>
    private const int Fixture2 = 2;

    /// <summary>The independently specified 3 analytical fixture value.</summary>
    private const int Fixture3 = 3;

    /// <summary>The independently specified 4 analytical fixture value.</summary>
    private const int Fixture4 = 4;

    /// <summary>The independently specified 10 analytical fixture value.</summary>
    private const int Fixture10 = 10;

    /// <summary>The independently specified 20 analytical fixture value.</summary>
    private const int Fixture20 = 20;

    /// <summary>The independently specified 30 analytical fixture value.</summary>
    private const int Fixture30 = 30;

    /// <summary>The independently specified 12 analytical fixture value.</summary>
    private const int Fixture12 = 12;

    /// <summary>The independently specified 26 analytical fixture value.</summary>
    private const int Fixture26 = 26;

    /// <summary>The independently specified 42 analytical fixture value.</summary>
    private const int Fixture42 = 42;

    /// <summary>The independently specified 0.5 analytical fixture value.</summary>
    private const double Fixture0Point5 = 0.5;

    /// <summary>The independently specified 6 analytical fixture value.</summary>
    private const int Fixture6 = 6;

    /// <summary>The independently specified 90 analytical fixture value.</summary>
    private const int Fixture90 = 90;

    /// <summary>The independently specified 11 analytical fixture value.</summary>
    private const int Fixture11 = 11;

    /// <summary>The independently specified 1e-12 analytical fixture value.</summary>
    private const double PrecisionTolerance = 1e-12;

    /// <summary>The independently specified 21 analytical fixture value.</summary>
    private const int Fixture21 = 21;

    /// <summary>The independently specified 30.0 analytical fixture value.</summary>
    private const double Fixture30Point0 = 30.0;

    /// <summary>The independently specified 13 analytical fixture value.</summary>
    private const int Fixture13 = 13;

    /// <summary>The independently specified 9 analytical fixture value.</summary>
    private const int Fixture9 = 9;

    /// <summary>The independently specified 5 analytical fixture value.</summary>
    private const int Fixture5 = 5;

    /// <summary>The independently specified 99 analytical fixture value.</summary>
    private const int Fixture99 = 99;

    /// <summary>The independently specified 101 analytical fixture value.</summary>
    private const int Fixture101 = 101;

    /// <summary>The independently specified 8 analytical fixture value.</summary>
    private const int Fixture8 = 8;

    /// <summary>The independently specified 180 analytical fixture value.</summary>
    private const int Fixture180 = 180;

    /// <summary>The independently specified 45 analytical fixture value.</summary>
    private const int Fixture45 = 45;

    /// <summary>Checks row-vector composition, centered scaling, rotation and inverse evaluation.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task TransformsComposeInCollectionOrderAndPreserveCenters()
    {
        var transform = new Transform3DGroup();
        transform.Children.Add(new ScaleTransform3D(Fixture2, Fixture3, Fixture4));
        transform.Children.Add(new TranslateTransform3D(Fixture10, Fixture20, Fixture30));
        var point = transform.Transform(new Point3D(1, Fixture2, Fixture3));
        await Assert.That(point).IsEqualTo(new(Fixture12, Fixture26, Fixture42));
        await Assert.That(transform.Inverse!.Transform(point)).IsEqualTo(new(1, Fixture2, Fixture3));
        var scale = new ScaleTransform3D(-Fixture2, Fixture3, Fixture0Point5, 1, Fixture2, Fixture3);
        await Assert.That(scale.Transform(new Point3D(1, Fixture2, Fixture3))).IsEqualTo(new(1, Fixture2, Fixture3));
        var scaledBounds = scale.TransformBounds(new(1, Fixture2, Fixture3, Fixture2, Fixture4, Fixture6));
        var expectedBounds = new Rect3D(-Fixture3, Fixture2, Fixture3, Fixture4, Fixture12, Fixture3);
        await Assert.That(scaledBounds).IsEqualTo(expectedBounds);
        var rotate = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), Fixture90), new Point3D(Fixture10, Fixture20, Fixture30));
        var rotated = rotate.Transform(new Point3D(Fixture11, Fixture20, Fixture30));
        await Assert.That(Math.Abs(rotated.X - Fixture10) < PrecisionTolerance).IsTrue();
        await Assert.That(Math.Abs(rotated.Y - Fixture21) < PrecisionTolerance).IsTrue();
        await Assert.That(rotated.Z).IsEqualTo(Fixture30Point0);
        await Assert.That(new ScaleTransform3D(0, 1, 1).Inverse is null).IsTrue();
    }

    /// <summary>Checks shared resource propagation, transformed bounds and detached resources.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task SharedMeshChangesInvalidateEachOwnerOnceAndDetachStopsNotifications()
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new(0, 0, 0));
        mesh.Positions.Add(new(Fixture2, Fixture4, Fixture6));
        var left = new GeometryModel3D { Geometry = mesh };
        var right = new GeometryModel3D { Geometry = mesh, Transform = new TranslateTransform3D(Fixture10, 0, 0) };
        var scene = new Model3DGroup();
        scene.Children.Add(left);
        scene.Children.Add(right);
        var meshChanges = 0;
        var leftChanges = 0;
        var rightChanges = 0;
        var sceneChanges = 0;
        mesh.Changed += (_, _) => meshChanges++;
        left.Changed += (_, _) => leftChanges++;
        right.Changed += (_, _) => rightChanges++;
        scene.Changed += (_, _) => sceneChanges++;
        await Assert.That(scene.Bounds).IsEqualTo(new(0, 0, 0, Fixture12, Fixture4, Fixture6));
        mesh.Positions.Add(new(-1, -Fixture2, -Fixture3));
        await Assert.That(scene.Bounds).IsEqualTo(new(-1, -Fixture2, -Fixture3, Fixture13, Fixture6, Fixture9));
        await Assert.That(meshChanges).IsEqualTo(1);
        await Assert.That(leftChanges).IsEqualTo(1);
        await Assert.That(rightChanges).IsEqualTo(1);
        await Assert.That(sceneChanges).IsEqualTo(1);
        left.Geometry = null!;
        leftChanges = 0;
        sceneChanges = 0;
        _ = scene.Children.Remove(right);
        sceneChanges = 0;
        mesh.Positions[0] = new(Fixture3, Fixture3, Fixture3);
        await Assert.That(leftChanges).IsEqualTo(0);
        await Assert.That(sceneChanges).IsEqualTo(0);
        await Assert.That(scene.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks direct DP access, independent defaults, promotion and clearing.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task DefaultCollectionsAreOwnedAndPromoteOnFirstEdit()
    {
        var first = new MeshGeometry3D();
        var second = new MeshGeometry3D();
        var original = first.Positions;
        await Assert.That(ReferenceEquals(first.GetValue(MeshGeometry3D.PositionsProperty), original)).IsTrue();
        await Assert.That(first.HasLocalValue(MeshGeometry3D.PositionsProperty)).IsFalse();
        await Assert.That(ReferenceEquals(original, second.Positions)).IsFalse();
        original.Add(new(1, Fixture2, Fixture3));
        await Assert.That(first.HasLocalValue(MeshGeometry3D.PositionsProperty)).IsTrue();
        await Assert.That(ReferenceEquals(first.GetValue(MeshGeometry3D.PositionsProperty), original)).IsTrue();
        await Assert.That(second.Positions.Count).IsEqualTo(0);
        first.ClearValue(MeshGeometry3D.PositionsProperty);
        await Assert.That(first.HasLocalValue(MeshGeometry3D.PositionsProperty)).IsFalse();
        await Assert.That(first.Positions.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(first.Positions, original)).IsFalse();
        var changes = 0;
        first.Changed += (_, _) => changes++;
        original.Add(new(Fixture9, Fixture9, Fixture9));
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Checks WPF copies each mutable mesh occurrence and its collection independently.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task CloneCopiesEachMutableMeshOccurrenceAndCollectionChildren()
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new(1, Fixture2, Fixture3));
        var scene = new Model3DGroup();
        scene.Children.Add(new GeometryModel3D { Geometry = mesh });
        scene.Children.Add(new GeometryModel3D { Geometry = mesh });
        var clone = scene.Clone();
        var first = (MeshGeometry3D)((GeometryModel3D)clone.Children[0]).Geometry;
        var second = (MeshGeometry3D)((GeometryModel3D)clone.Children[1]).Geometry;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, mesh)).IsFalse();
        await Assert.That(ReferenceEquals(second, mesh)).IsFalse();
        await Assert.That(ReferenceEquals(first.Positions, second.Positions)).IsFalse();
        await Assert.That(ReferenceEquals(first.Positions, mesh.Positions)).IsFalse();
        first.Positions[0] = new(Fixture4, Fixture5, Fixture6);
        await Assert.That(mesh.Positions[0]).IsEqualTo(new(1, Fixture2, Fixture3));
        await Assert.That(second.Positions[0]).IsEqualTo(new(1, Fixture2, Fixture3));
        await Assert.That(clone.IsFrozen).IsFalse();
        var empty = new MeshGeometry3D();
        var emptyClone = empty.Clone();
        await Assert.That(emptyClone.HasLocalValue(MeshGeometry3D.PositionsProperty)).IsFalse();
        await Assert.That(ReferenceEquals(emptyClone.Positions, empty.Positions)).IsFalse();
        mesh.Freeze();
        var frozenCopy = (Model3DGroup)scene.GetAsFrozen();
        await Assert.That(frozenCopy.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(((GeometryModel3D)frozenCopy.Children[0]).Geometry, mesh)).IsTrue();
    }

    /// <summary>Checks graph immutability and cross-thread frozen reads.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task FreezeMakesAllOwnedResourcesImmutableAndReadableFromWorkers()
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new(1, Fixture2, Fixture3));
        var foreignReadRejected = OnWorker(() => Throws<InvalidOperationException>(() => _ = mesh.Positions.Count));
        await Assert.That(foreignReadRejected).IsTrue();
        mesh.Freeze();
        var frozenRead = OnWorker(() => ((Point3DCollection)mesh.GetValue(MeshGeometry3D.PositionsProperty)!).Count);
        await Assert.That(frozenRead).IsEqualTo(1);
        await Assert.That(mesh.Positions.IsFrozen).IsTrue();
        await Assert.That(mesh.Normals.IsFrozen).IsTrue();
        await Assert.That(mesh.TextureCoordinates.IsFrozen).IsTrue();
        await Assert.That(mesh.TriangleIndices.IsFrozen).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => mesh.Positions.Add(default))).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => mesh.SetValue(MeshGeometry3D.PositionsProperty, new Point3DCollection()))).IsTrue();
        var mutable = mesh.Clone();
        mutable.Positions.Add(new(Fixture4, Fixture5, Fixture6));
        await Assert.That(mutable.Positions.Count).IsEqualTo(Fixture2);
        await Assert.That(mesh.Positions.Count).IsEqualTo(1);
    }

    /// <summary>Checks the collection enumerator rejects modifications and frozen mutations.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task CollectionsEnforceEnumeratorVersionAndFrozenMutationRules()
    {
        var collection = new Point3DCollection { new Point3D(1, Fixture2, Fixture3) };
        var enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        collection.Add(new(Fixture4, Fixture5, Fixture6));
        await Assert.That(Throws<InvalidOperationException>(() => _ = enumerator.MoveNext())).IsTrue();
        collection.Freeze();
        await Assert.That(Throws<InvalidOperationException>(() => _ = collection.Remove(new(Fixture99, Fixture99, Fixture99)))).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => collection.Clear())).IsTrue();
        await Assert.That(((System.Collections.IList)collection).IsReadOnly).IsTrue();
        await Assert.That(collection.Count).IsEqualTo(Fixture2);
    }

    /// <summary>Checks a singleton Freezable context retains its owner until the relationship is explicitly detached.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Deterministic collection is required to prove the singleton default-collection ownership contract.")]
    public async Task RetainedDefaultCollectionKeepsOwnerAliveUntilDetached()
    {
        var detached = CreateDetachedDefault();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        await Assert.That(IsOwnerAlive(detached.Owner)).IsTrue();
        await Assert.That(DetachDefaultOwner(detached.Owner)).IsTrue();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        await Assert.That(IsOwnerAlive(detached.Owner)).IsFalse();
        detached.Collection.Add(new(1, Fixture2, Fixture3));
        await Assert.That(detached.Collection.Count).IsEqualTo(1);
    }

    /// <summary>Checks explicit cycles have deterministic evaluation failures and graph clones.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task CyclicGroupsCloneButBoundsAndTransformEvaluationRejectCycles()
    {
        var model = new Model3DGroup();
        model.Children.Add(model);
        var clone = model.Clone();
        await Assert.That(ReferenceEquals(clone.Children[0], clone)).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => _ = model.Bounds)).IsTrue();
        var transform = new Transform3DGroup();
        transform.Children.Add(transform);
        await Assert.That(Throws<InvalidOperationException>(() => _ = transform.Value)).IsTrue();
        var transformClone = transform.Clone();
        await Assert.That(ReferenceEquals(transformClone.Children[0], transformClone)).IsTrue();
    }

    /// <summary>Checks horizontal FOV, finite and infinite far depth, and camera transforms analytically.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task PerspectiveCameraUsesHorizontalFovAndRightHandedDepth()
    {
        var camera = new PerspectiveCamera(new Point3D(0, 0, Fixture10), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), Fixture90)
        {
            NearPlaneDistance = 1,
            FarPlaneDistance = Fixture101,
        };
        var prepared = Prepare(camera, Fixture2);
        await Assert.That(prepared.Success).IsTrue();
        await Assert.That(prepared.View.Transform(new Point3D(0, 0, Fixture10))).IsEqualTo(new(0, 0, 0));
        var near = prepared.Projection.Transform(new Point4D(0, 0, -1, 1));
        var far = prepared.Projection.Transform(new Point4D(0, 0, -Fixture101, 1));
        var horizontalEdge = prepared.Projection.Transform(new Point4D(1, 0, -1, 1));
        var verticalEdge = prepared.Projection.Transform(new Point4D(0, Fixture0Point5, -1, 1));
        await Assert.That(Math.Abs(near.Z / near.W) < PrecisionTolerance).IsTrue();
        await Assert.That(Math.Abs((far.Z / far.W) - 1) < PrecisionTolerance).IsTrue();
        await Assert.That(Math.Abs((horizontalEdge.X / horizontalEdge.W) - 1) < PrecisionTolerance).IsTrue();
        await Assert.That(Math.Abs((verticalEdge.Y / verticalEdge.W) - 1) < PrecisionTolerance).IsTrue();
        camera.Transform = new TranslateTransform3D(Fixture5, 0, 0);
        await Assert.That(Prepare(camera, Fixture2).View.Transform(new Point3D(Fixture5, 0, Fixture10))).IsEqualTo(new(0, 0, 0));
        camera.FarPlaneDistance = double.PositiveInfinity;
        await Assert.That(Prepare(camera, Fixture2).Projection.M33).IsEqualTo(-1.0);
        await Assert.That(Prepare(camera, Fixture2).Projection.OffsetZ).IsEqualTo(-1.0);
    }

    /// <summary>Checks orthographic width, orientation, and invalid snapshot rejection.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task OrthographicAndMatrixCamerasRespectExplicitMatricesAndRejectDegeneratePreparation()
    {
        var camera = new OrthographicCamera(new Point3D(0, 0, 0), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), Fixture8)
        {
            NearPlaneDistance = 1,
            FarPlaneDistance = Fixture11,
        };
        var prepared = Prepare(camera, Fixture2);
        await Assert.That(prepared.Success).IsTrue();
        await Assert.That(prepared.Projection.Transform(new Point3D(Fixture4, Fixture2, -1))).IsEqualTo(new(1, 1, 0));
        await Assert.That(prepared.Projection.Transform(new Point3D(0, 0, -Fixture11))).IsEqualTo(new(0, 0, 1));
        camera.LookDirection = new(0, 0, 0);
        await Assert.That(Prepare(camera, Fixture2).Success).IsFalse();
        var perspective = new PerspectiveCamera { FieldOfView = Fixture180 };
        await Assert.That(Prepare(perspective, Fixture2).Success).IsFalse();
        perspective.FieldOfView = Fixture45;
        perspective.Transform = new ScaleTransform3D(0, 1, 1);
        await Assert.That(Prepare(perspective, Fixture2).Success).IsFalse();
        var matrix = Matrix3D.Identity;
        matrix.Translate(new(1, Fixture2, Fixture3));
        var explicitCamera = new MatrixCamera(matrix, Matrix3D.Identity);
        await Assert.That(Prepare(explicitCamera, Fixture2).View).IsEqualTo(matrix);
    }

    /// <summary>Checks frozen group metadata and direct per-owner collection DP behavior.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task GroupDefaultsAreFrozenIndependentAndPromoteThroughDependencyProperties()
    {
        var modelMetadata = (Model3DCollection)Model3DGroup.ChildrenProperty.GetMetadata(typeof(Model3DGroup)).DefaultValue!;
        var materialMetadata = (MaterialCollection)MaterialGroup.ChildrenProperty.GetMetadata(typeof(MaterialGroup)).DefaultValue!;
        var transformMetadata = (Transform3DCollection)Transform3DGroup.ChildrenProperty.GetMetadata(typeof(Transform3DGroup)).DefaultValue!;
        await Assert.That(modelMetadata.IsFrozen && materialMetadata.IsFrozen && transformMetadata.IsFrozen).IsTrue();
        await Assert.That(modelMetadata.Count + materialMetadata.Count + transformMetadata.Count).IsEqualTo(0);
        var group = new Model3DGroup();
        var children = group.Children;
        await Assert.That(ReferenceEquals(group.GetValue(Model3DGroup.ChildrenProperty), children)).IsTrue();
        await Assert.That(group.HasLocalValue(Model3DGroup.ChildrenProperty)).IsFalse();
        await Assert.That(ReferenceEquals(children, new Model3DGroup().Children)).IsFalse();
        children.Add(new GeometryModel3D());
        await Assert.That(group.HasLocalValue(Model3DGroup.ChildrenProperty)).IsTrue();
        group.ClearValue(Model3DGroup.ChildrenProperty);
        await Assert.That(group.Children.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(children, group.Children)).IsFalse();
    }

    /// <summary>Invokes the internal camera preparation seam with independently specified fixture inputs.</summary>
    /// <param name="camera">The tested public camera instance.</param>
    /// <param name="aspect">The viewport width-to-height ratio.</param>
    /// <returns>The success flag and double row-vector matrices.</returns>
    private static (bool Success, Matrix3D View, Matrix3D Projection) Prepare(Camera camera, double aspect)
    {
        var method = typeof(Camera).GetMethod("TryGetMatrices", BindingFlags.NonPublic | BindingFlags.Instance)!;
        object?[] args = [aspect, null, null];
        var success = (bool)method.Invoke(camera, args)!;
        return (success, (Matrix3D)args[1]!, (Matrix3D)args[Fixture2]!);
    }

    /// <summary>Performs a real foreign-thread resource access and propagates its first failure.</summary>
    /// <typeparam name="TValue">The result type.</typeparam>
    /// <param name="action">The foreign-thread operation.</param>
    /// <returns>The operation result.</returns>
    private static TValue OnWorker<TValue>(Func<TValue> action)
    {
        TValue result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }

    /// <summary>Checks that the supplied operation throws the required contract exception.</summary>
    /// <typeparam name="TException">The required exception type.</typeparam>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>Whether the required exception was observed.</returns>
    private static bool Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    /// <summary>Returns a retained default child after separating its owner from the test stack.</summary>
    /// <returns>The collection and a weak reference to its former owner.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (Point3DCollection Collection, WeakReference<MeshGeometry3D> Owner) CreateDetachedDefault()
    {
        var owner = new MeshGeometry3D();
        return (owner.Positions, new WeakReference<MeshGeometry3D>(owner));
    }

    /// <summary>Replaces the retained default in a separate stack frame so the former owner can be collected.</summary>
    /// <param name="weakOwner">The owner retained by its singleton child context.</param>
    /// <returns>Whether the owner was still available for explicit detachment.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool DetachDefaultOwner(WeakReference<MeshGeometry3D> weakOwner)
    {
        if (!weakOwner.TryGetTarget(out var owner))
        {
            return false;
        }

        owner.Positions = new();
        return true;
    }

    /// <summary>Observes the weak target in a separate frame so an async assertion cannot extend its lifetime.</summary>
    /// <param name="weakOwner">The weak owner reference.</param>
    /// <returns>Whether the target is alive during this observation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool IsOwnerAlive(WeakReference<MeshGeometry3D> weakOwner) => weakOwner.TryGetTarget(out _);
}
