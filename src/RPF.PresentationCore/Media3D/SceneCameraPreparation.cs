// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Derives finite orthographic clipping from double scene bounds without changing public camera values.</summary>
internal static class SceneCameraPreparation
{
    /// <summary>Defines normalized horizontal clip-space width.</summary>
    private const double ClipWidth = 2;

    /// <summary>Defines the relative margin for a scene-derived far plane.</summary>
    private const double RelativeDepthMargin = 0.001;

    /// <summary>Prepares row-vector view/projection matrices, including an infinite orthographic far distance.</summary>
    /// <param name="camera">The live or frozen camera.</param>
    /// <param name="aspect">The positive viewport width-to-height ratio.</param>
    /// <param name="bounds">The scene bounds used for finite clipping.</param>
    /// <param name="view">The world-to-view matrix.</param>
    /// <param name="projection">The view-to-clip matrix.</param>
    /// <returns>Whether valid finite matrices were prepared.</returns>
    internal static bool TryGetMatrices(Camera camera, double aspect, Rect3D bounds, out Matrix3D view, out Matrix3D projection)
    {
        return camera is OrthographicCamera orthographic
            ? TryGetOrthographic(orthographic, aspect, bounds, out view, out projection)
            : camera.TryGetMatrices(aspect, out view, out projection);
    }

    /// <summary>Validates orthographic input independently of the scene-dependent far policy.</summary>
    /// <param name="camera">The orthographic camera.</param>
    /// <param name="aspect">The viewport aspect ratio.</param>
    /// <returns>Whether width, near distance and aspect can produce a projection.</returns>
    private static bool IsValidOrthographic(OrthographicCamera camera, double aspect) =>
        double.IsFinite(aspect) && aspect > 0 && double.IsFinite(camera.Width) && camera.Width > 0 && double.IsFinite(camera.NearPlaneDistance);

    /// <summary>Chooses finite scene clipping for the public infinite orthographic far distance.</summary>
    /// <param name="far">The public far distance.</param>
    /// <param name="near">The public near distance.</param>
    /// <param name="bounds">The authoritative scene bounds.</param>
    /// <param name="view">The world-to-view matrix.</param>
    /// <returns>The effective internal far distance.</returns>
    private static double ResolveFar(double far, double near, Rect3D bounds, Matrix3D view)
    {
        if (!double.IsPositiveInfinity(far))
        {
            return far;
        }

        far = near + 1;
        if (!bounds.IsEmpty)
        {
            var depthBounds = SceneMath.TransformBounds(bounds, view);
            far = Math.Max(far, -depthBounds.Z + Math.Max(1, Math.Abs(depthBounds.Z) * RelativeDepthMargin));
        }

        return far;
    }

    /// <summary>Prepares finite clipping and projection for an orthographic camera.</summary>
    /// <param name="orthographic">The orthographic camera.</param>
    /// <param name="aspect">The positive viewport aspect.</param>
    /// <param name="bounds">The authoritative scene bounds.</param>
    /// <param name="view">The resulting view matrix.</param>
    /// <param name="projection">The resulting projection matrix.</param>
    /// <returns>Whether finite matrices were prepared.</returns>
    private static bool TryGetOrthographic(OrthographicCamera orthographic, double aspect, Rect3D bounds, out Matrix3D view, out Matrix3D projection)
    {
        projection = Matrix3D.Identity;
        if (!orthographic.TryGetView(out view) || !IsValidOrthographic(orthographic, aspect))
        {
            return false;
        }

        var near = orthographic.NearPlaneDistance;
        var far = ResolveFar(orthographic.FarPlaneDistance, near, bounds, view);
        if (!double.IsFinite(far) || far <= near)
        {
            return false;
        }

        var depth = 1 / (near - far);
        projection = new(
            ClipWidth / orthographic.Width,
            0,
            0,
            0,
            0,
            ClipWidth * aspect / orthographic.Width,
            0,
            0,
            0,
            0,
            depth,
            0,
            0,
            0,
            near * depth,
            1);
        return SceneMath.IsFinite(view) && SceneMath.IsFinite(projection);
    }
}
