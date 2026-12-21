// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides coordinate-space conversion between visuals.</summary>
public partial class Visual
{
    /// <summary>The message used when a coordinate transform cannot be inverted.</summary>
    private const string NotInvertibleMessage = "The transform is not invertible.";

    /// <summary>Returns a transform that maps coordinates of this visual to an ancestor visual.</summary>
    /// <param name="ancestor">The ancestor visual.</param>
    /// <returns>The transform to the ancestor.</returns>
    /// <exception cref="ArgumentNullException">The ancestor is null.</exception>
    /// <exception cref="ArgumentException">The visual is not an ancestor of this visual.</exception>
    public GeneralTransform TransformToAncestor(Visual ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        VerifyAccess();
        return Media3D.HostedPointMapper.CrossesSurface(this, ancestor)
            ? new Media3D.GeneralTransform2DTo3DTo2D(this, ancestor)
            : new MatrixTransform(ComputeMatrixToAncestor(ancestor));
    }

    /// <summary>Returns a transform that maps coordinates of this visual to a 3-D ancestor.</summary>
    /// <param name="ancestor">The 3-D ancestor.</param>
    /// <returns>The transform to the ancestor.</returns>
    /// <exception cref="ArgumentException">The visual is not shown on a surface below the ancestor.</exception>
    public Media3D.GeneralTransform2DTo3D TransformToAncestor(Media3D.Visual3D ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        VerifyAccess();
        var top = this;
        while (top.ParentVisual is { } parent)
        {
            top = parent;
        }

        var surface = top.Host3D;
        if (surface is null || !surface.TryCreateTransformToAncestor(ancestor, out var matrix))
        {
            throw new ArgumentException("The visual is not shown on a surface below the ancestor.", nameof(ancestor));
        }

        var toOuter = ComputeMatrixToAncestor(top);
        if (top.LocalTransform is { } transform)
        {
            toOuter *= transform.Value;
        }

        toOuter.Translate(top.Bounds.X, top.Bounds.Y);
        return surface.CreateTransformTo3D(new MatrixTransform(toOuter), matrix);
    }

    /// <summary>Returns a transform that maps coordinates of an ancestor visual to this visual.</summary>
    /// <param name="descendant">The descendant visual.</param>
    /// <returns>The transform to the descendant.</returns>
    /// <exception cref="ArgumentNullException">The descendant is null.</exception>
    /// <exception cref="ArgumentException">This visual is not an ancestor of the descendant.</exception>
    /// <exception cref="InvalidOperationException">The transform is not invertible.</exception>
    public GeneralTransform TransformToDescendant(Visual descendant)
    {
        ArgumentNullException.ThrowIfNull(descendant);
        VerifyAccess();
        if (Media3D.HostedPointMapper.CrossesSurface(descendant, this))
        {
            return new Media3D.GeneralTransform2DTo3DTo2D(descendant, this, true);
        }

        var matrix = descendant.ComputeMatrixToAncestor(this);
        if (!matrix.HasInverse)
        {
            throw new InvalidOperationException(NotInvertibleMessage);
        }

        matrix.Invert();
        return new MatrixTransform(matrix);
    }

    /// <summary>Returns a transform that maps coordinates of this visual to another visual in the same tree.</summary>
    /// <param name="visual">The target visual.</param>
    /// <returns>The transform to the target visual.</returns>
    /// <exception cref="ArgumentNullException">The target is null.</exception>
    /// <exception cref="InvalidOperationException">The visuals do not share a root or the transform is not invertible.</exception>
    public GeneralTransform TransformToVisual(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        VerifyAccess();
        var root = GetRootVisual();
        return ReferenceEquals(root, visual.GetRootVisual())
            ? new MatrixTransform(ComputeMatrixToVisual(root, visual))
            : TransformThroughSurface(visual);
    }

    /// <summary>Converts a point in this visual's coordinates to screen coordinates.</summary>
    /// <param name="point">The point relative to this visual.</param>
    /// <returns>The point in screen coordinates, including the position of the window or popup that shows the visual; relative to the root visual when no host shows it.</returns>
    public Point PointToScreen(Point point)
    {
        VerifyAccess();
        var root = TopInputVisual;
        var local = ReferenceEquals(root, GetRootVisual()) ? ComputeMatrixToAncestor(root).Transform(point) : point;
        if (!ReferenceEquals(root, GetRootVisual()))
        {
            _ = Media3D.HostedPointMapper.TryToAncestor(this, null, point, out local);
        }

        var origin = PresentationSource.FromVisual(root)?.GetScreenOrigin() ?? default;
        return new(origin.X + local.X, origin.Y + local.Y);
    }

    /// <summary>Converts a point in screen coordinates to this visual's coordinates.</summary>
    /// <param name="point">The point in screen coordinates.</param>
    /// <returns>The point relative to this visual.</returns>
    /// <exception cref="InvalidOperationException">The transform is not invertible.</exception>
    public Point PointFromScreen(Point point)
    {
        VerifyAccess();
        var root = TopInputVisual;
        var origin = PresentationSource.FromVisual(root)?.GetScreenOrigin() ?? default;
        var window = new Point(point.X - origin.X, point.Y - origin.Y);
        if (!ReferenceEquals(root, GetRootVisual()))
        {
            return Media3D.HostedPointMapper.TryFromAncestor(this, null, window, out var mapped) ? mapped : default;
        }

        var matrix = ComputeMatrixToAncestor(root);
        if (!matrix.HasInverse)
        {
            throw new InvalidOperationException(NotInvertibleMessage);
        }

        matrix.Invert();
        return matrix.Transform(window);
    }

    /// <summary>Maps a point of this visual to another visual of the same tree without creating a transform.</summary>
    /// <param name="visual">The target visual.</param>
    /// <param name="point">The point relative to this visual.</param>
    /// <param name="result">The point relative to the target visual, when both share a root.</param>
    /// <returns>Whether both visuals share a root, so that the point was mapped.</returns>
    /// <exception cref="InvalidOperationException">The transform is not invertible.</exception>
    internal bool TryTranslateWithinRoot(Visual visual, Point point, out Point result)
    {
        VerifyAccess();
        var root = GetRootVisual();
        if (!ReferenceEquals(root, visual.GetRootVisual()))
        {
            result = default;
            return false;
        }

        result = ComputeMatrixToVisual(root, visual).Transform(point);
        return true;
    }

    /// <summary>Maps coordinates of this visual to another visual whose tree is connected to this one through the surface of a hosted visual.</summary>
    /// <param name="visual">The target visual.</param>
    /// <returns>The transform to the target visual.</returns>
    /// <exception cref="InvalidOperationException">The visuals do not share a root.</exception>
    private GeneralTransformGroup TransformThroughSurface(Visual visual)
    {
        var root = TopInputVisual;
        if (!ReferenceEquals(root, visual.TopInputVisual))
        {
            throw new InvalidOperationException("The visuals are not connected.");
        }

        var group = new GeneralTransformGroup();
        group.Children.Add(new Media3D.GeneralTransform2DTo3DTo2D(this, root));
        group.Children.Add(new Media3D.GeneralTransform2DTo3DTo2D(visual, root, true));
        return group;
    }

    /// <summary>Finds the topmost visual ancestor.</summary>
    /// <returns>The root visual.</returns>
    private Visual GetRootVisual()
    {
        var root = this;
        while (root.ParentVisual is { } parent)
        {
            root = parent;
        }

        return root;
    }

    /// <summary>Composes parent transforms and offsets from this visual up to an ancestor.</summary>
    /// <param name="ancestor">The ancestor visual.</param>
    /// <returns>The composed matrix.</returns>
    private Matrix ComputeMatrixToAncestor(Visual ancestor)
    {
        var result = Matrix.Identity;
        var current = this;
        while (!ReferenceEquals(current, ancestor))
        {
            if (current.ParentVisual is not { } parent)
            {
                throw new ArgumentException("The visual is not an ancestor.", nameof(ancestor));
            }

            if (current.LocalTransform is { } transform)
            {
                result *= transform.Value;
            }

            result.Translate(current.VisualOffset.X, current.VisualOffset.Y);
            current = parent;
        }

        return result;
    }

    /// <summary>Computes the matrix that maps coordinates of this visual to another visual below the same root.</summary>
    /// <param name="root">The root both visuals share.</param>
    /// <param name="visual">The target visual.</param>
    /// <returns>The matrix to the target visual.</returns>
    /// <exception cref="InvalidOperationException">The transform is not invertible.</exception>
    private Matrix ComputeMatrixToVisual(Visual root, Visual visual)
    {
        var toRoot = ComputeMatrixToAncestor(root);
        var targetToRoot = visual.ComputeMatrixToAncestor(root);
        if (!targetToRoot.HasInverse)
        {
            throw new InvalidOperationException(NotInvertibleMessage);
        }

        targetToRoot.Invert();
        return toRoot * targetToRoot;
    }
}
