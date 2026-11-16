// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>One placed mesh in a viewport scene.</summary>
internal sealed class SceneInstance : IDisposable
{
    /// <summary>The fixed bytes charged per instance in addition to the record itself.</summary>
    private const ulong BaseBytes = 144;

    /// <summary>The flag bit that makes an instance visible.</summary>
    private const uint VisibleFlag = 1;

    /// <summary>The budget charge for the instance.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>Initializes a new instance of the <see cref="SceneInstance"/> class.</summary>
    /// <param name="record">The caller's record.</param>
    /// <param name="world">The world matrix, row-major.</param>
    /// <param name="inverse">The inverse of the world matrix.</param>
    /// <param name="charge">The budget charge.</param>
    private SceneInstance(NativeInstance record, double[] world, double[] inverse, BudgetCharge charge)
    {
        Record = record;
        World = world;
        Inverse = inverse;
        Mirrored = ViewportMath.Determinant3(world) < 0;
        _charge = charge;
    }

    /// <summary>Gets the caller's record.</summary>
    internal NativeInstance Record { get; }

    /// <summary>Gets the world matrix, row-major.</summary>
    internal double[] World { get; }

    /// <summary>Gets the inverse of the world matrix, which carries normals into world space.</summary>
    internal double[] Inverse { get; }

    /// <summary>Gets a value indicating whether the world matrix mirrors geometry.</summary>
    internal bool Mirrored { get; }

    /// <summary>Gets a value indicating whether the instance is drawn.</summary>
    internal bool Visible => (Record.Flags & VisibleFlag) != 0;

    /// <summary>Gets whether the record specifies an explicit scene position.</summary>
    internal bool HasExplicitOrder => (Record.Flags & NativeInstance.ExplicitOrderFlag) != 0;

    /// <summary>Gets the explicit scene position.</summary>
    internal uint Order => (Record.Flags & ~NativeInstance.ExplicitOrderFlag) >> 1;

    /// <inheritdoc />
    public void Dispose() => _charge.Dispose();

    /// <summary>Checks the scalar fields of a record before anything is allocated.</summary>
    /// <param name="record">The record.</param>
    /// <exception cref="ViewportStatusException">The record is invalid.</exception>
    internal static void ValidateScalars(NativeInstance record) =>
        ViewportStatusException.Require(
            record.Id != 0 && ((record.Flags & NativeInstance.ExplicitOrderFlag) != 0 || (record.Flags & ~VisibleFlag) == 0) && record.FrontFacePolicy <= 1,
            ViewportStatus.InvalidArgument);

    /// <summary>Reads and validates the world matrix of a record.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The matrix and its inverse.</returns>
    /// <exception cref="ViewportStatusException">The matrix is invalid or cannot be inverted.</exception>
    internal static (double[] World, double[] Inverse) ReadWorld(NativeInstance record)
    {
        var world = MatrixConversion.ToRowMajor(record.World);
        ViewportValidation.RequireMatrix(world);
        var inverse = ViewportMath.AffineInverse(world);
        ViewportValidation.RequireMatrix(inverse);
        return (world, inverse);
    }

    /// <summary>Builds an instance from a validated record.</summary>
    /// <param name="record">The record.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The instance.</returns>
    /// <exception cref="ViewportStatusException">The record is invalid.</exception>
    internal static SceneInstance Create(NativeInstance record, ViewportBudget budget)
    {
        ValidateScalars(record);
        ViewportStatusException.Require(record.Revision != 0, ViewportStatus.InvalidArgument);
        var (world, inverse) = ReadWorld(record);
        return new(record, world, inverse, budget.Reserve(BaseBytes + NativeAbi.InstanceBytes));
    }
}
