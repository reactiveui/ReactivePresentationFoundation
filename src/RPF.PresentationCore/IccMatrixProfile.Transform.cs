// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides matrix-profile transforms through the ICC D50 connection space.</summary>
internal sealed partial class IccMatrixProfile
{
    /// <summary>Creates a direct transform to another supported RGB matrix profile.</summary>
    /// <param name="destination">The destination profile.</param>
    /// <returns>The precomputed profile transform.</returns>
    internal ProfileTransform CreateTransformTo(IccMatrixProfile destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        return new(this, destination);
    }

    /// <summary>Transforms RGB channels between matrix/TRC profiles without an intermediate sRGB gamut clip.</summary>
    /// <remarks>This managed relative-colorimetric approximation does not support LUT profiles or WPF's platform CMM behavior.</remarks>
    internal sealed class ProfileTransform
    {
        /// <summary>The source profile.</summary>
        private readonly IccMatrixProfile _source;

        /// <summary>The destination profile.</summary>
        private readonly IccMatrixProfile _destination;

        /// <summary>The first row of the inverse destination colorant matrix.</summary>
        private readonly Xyz _redRow;

        /// <summary>The second row of the inverse destination colorant matrix.</summary>
        private readonly Xyz _greenRow;

        /// <summary>The third row of the inverse destination colorant matrix.</summary>
        private readonly Xyz _blueRow;

        /// <summary>Initializes a new instance of the <see cref="ProfileTransform"/> class.</summary>
        /// <param name="source">The source profile.</param>
        /// <param name="destination">The destination profile.</param>
        internal ProfileTransform(IccMatrixProfile source, IccMatrixProfile destination)
        {
            if (!destination._redCurve.IsMonotone() || !destination._greenCurve.IsMonotone() || !destination._blueCurve.IsMonotone())
            {
                throw new NotSupportedException("The destination profile has a nonmonotonic tone curve.");
            }

            _source = source;
            _destination = destination;
            (_redRow, _greenRow, _blueRow) = InvertColorants(destination);
        }

        /// <summary>Transforms one normalized RGB color to the destination profile.</summary>
        /// <param name="red">The source red channel.</param>
        /// <param name="green">The source green channel.</param>
        /// <param name="blue">The source blue channel.</param>
        /// <returns>The destination channels clipped to their device range.</returns>
        internal (float R, float G, float B) Convert(float red, float green, float blue)
        {
            if (!float.IsFinite(red) || !float.IsFinite(green) || !float.IsFinite(blue))
            {
                throw new ArgumentOutOfRangeException(nameof(red), "Color channels must be finite.");
            }

            double linearRed = _source._redCurve.Evaluate(Math.Clamp(red, 0, 1));
            double linearGreen = _source._greenCurve.Evaluate(Math.Clamp(green, 0, 1));
            double linearBlue = _source._blueCurve.Evaluate(Math.Clamp(blue, 0, 1));
            var xyz = new Xyz(
                (_source._red.X * linearRed) + (_source._green.X * linearGreen) + (_source._blue.X * linearBlue),
                (_source._red.Y * linearRed) + (_source._green.Y * linearGreen) + (_source._blue.Y * linearBlue),
                (_source._red.Z * linearRed) + (_source._green.Z * linearGreen) + (_source._blue.Z * linearBlue));
            return (
                (float)_destination._redCurve.Invert(Dot(_redRow, xyz)),
                (float)_destination._greenCurve.Invert(Dot(_greenRow, xyz)),
                (float)_destination._blueCurve.Invert(Dot(_blueRow, xyz)));
        }

        /// <summary>Inverts the destination's three colorant columns.</summary>
        /// <param name="profile">The destination profile.</param>
        /// <returns>The inverse matrix rows.</returns>
        private static (Xyz Red, Xyz Green, Xyz Blue) InvertColorants(IccMatrixProfile profile)
        {
            Xyz red = profile._red;
            Xyz green = profile._green;
            Xyz blue = profile._blue;
            var first = new Xyz((green.Y * blue.Z) - (green.Z * blue.Y), (green.Z * blue.X) - (green.X * blue.Z), (green.X * blue.Y) - (green.Y * blue.X));
            var second = new Xyz((blue.Y * red.Z) - (blue.Z * red.Y), (blue.Z * red.X) - (blue.X * red.Z), (blue.X * red.Y) - (blue.Y * red.X));
            var third = new Xyz((red.Y * green.Z) - (red.Z * green.Y), (red.Z * green.X) - (red.X * green.Z), (red.X * green.Y) - (red.Y * green.X));
            double determinant = Dot(red, first);
            if (determinant == 0 || !double.IsFinite(determinant))
            {
                throw new NotSupportedException("The destination profile has a singular colorant matrix.");
            }

            return (Scale(first, determinant), Scale(second, determinant), Scale(third, determinant));
        }

        /// <summary>Calculates a three-dimensional dot product.</summary>
        /// <param name="first">The first vector.</param>
        /// <param name="second">The second vector.</param>
        /// <returns>The dot product.</returns>
        private static double Dot(Xyz first, Xyz second) => (first.X * second.X) + (first.Y * second.Y) + (first.Z * second.Z);

        /// <summary>Divides a vector by the matrix determinant.</summary>
        /// <param name="vector">The vector.</param>
        /// <param name="determinant">The matrix determinant.</param>
        /// <returns>The scaled vector.</returns>
        private static Xyz Scale(Xyz vector, double determinant) => new(vector.X / determinant, vector.Y / determinant, vector.Z / determinant);
    }
}
