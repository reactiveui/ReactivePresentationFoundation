// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Windows.Media.Media3D;

namespace RPF.Media3DMathBenchmarks;

/// <summary>Runs bounded, retained workloads over public Media3D mathematical values.</summary>
internal static class Program
{
    /// <summary>The initial batch size used during preparation.</summary>
    private const int InitialIterationCount = 4096;

    /// <summary>The maximum operation count of any batch.</summary>
    private const int MaximumIterationCount = 1 << 20;

    /// <summary>The bounded number of measurements per workload.</summary>
    private const int RepeatCount = 5;

    /// <summary>The minimum elapsed warmup duration required for each workload.</summary>
    private const double MinimumWarmupMilliseconds = 200;

    /// <summary>The minimum number of complete warmup batches.</summary>
    private const int MinimumWarmupBatches = 8;

    /// <summary>The maximum number of complete warmup batches.</summary>
    private const int MaximumWarmupBatches = 256;

    /// <summary>The number of warmup batches between bounded batch-size increases.</summary>
    private const int WarmupGrowthInterval = 8;

    /// <summary>The target duration of one measured batch.</summary>
    private const double TargetBatchMilliseconds = 20;

    /// <summary>The relative calibration tolerance around the target duration.</summary>
    private const double CalibrationTolerance = 0.25;

    /// <summary>The bounded number of batch calibration rounds.</summary>
    private const int MaximumCalibrationRounds = 8;

    /// <summary>The minimum factor for one adaptive batch-size adjustment.</summary>
    private const double MinimumAdjustmentFactor = 0.5;

    /// <summary>The maximum factor for one adaptive batch-size adjustment.</summary>
    private const double MaximumAdjustmentFactor = 4;

    /// <summary>The number of milliseconds per second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>Creates retained inputs, verifies analytical fixtures, and reports measurements.</summary>
    private static void Main()
    {
        var workload = new MathWorkload();
        MathWorkload.VerifyBaseline();

        Console.WriteLine(FormattableString.Invariant($"Runtime: {Environment.Version}; process bits: {IntPtr.Size * 8}"));
        Console.WriteLine("workload,repeat,iterations,milliseconds,managed-bytes,checksum");
        Measure("scalar-points-and-vectors", workload.TransformScalars);
        Measure("array-copy-and-transform", workload.TransformArray);
        Measure("centered-composition", workload.ComposeCentered);
        Measure("quaternion-slerp", workload.InterpolateQuaternions);
        Measure("general-projective-inverse", workload.InvertGeneral);
    }

    /// <summary>Prepares one bounded workload and measures fixed-size batches without formatting inside the interval.</summary>
    /// <param name="name">The stable workload label.</param>
    /// <param name="operation">The previously constructed workload delegate.</param>
    private static void Measure(string name, Func<int, double> operation)
    {
        _ = Stopwatch.GetTimestamp();
        _ = GC.GetAllocatedBytesForCurrentThread();
        var warmupMilliseconds = Warmup(operation);
        var iterations = Calibrate(operation);
        Console.WriteLine(FormattableString.Invariant($"# preparation {name}: warmup-ms={warmupMilliseconds:F3}; iterations={iterations}; target-ms={TargetBatchMilliseconds:F1}"));
        for (var repeat = 0; repeat < RepeatCount; repeat++)
        {
            // This invocation validates the same batch outside both measured counters.
            var baselineChecksum = operation(iterations);
            var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
            var started = Stopwatch.GetTimestamp();
            var checksum = operation(iterations);
            var elapsedTicks = Stopwatch.GetTimestamp() - started;
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;

            MathWorkload.VerifyClose(baselineChecksum, checksum);
            var milliseconds = ToMilliseconds(elapsedTicks);
            Console.WriteLine(FormattableString.Invariant($"{name},{repeat},{iterations},{milliseconds:F3},{allocatedBytes},{checksum:R}"));
        }
    }

    /// <summary>Runs complete bounded batches until the minimum duration and batch count are met.</summary>
    /// <param name="operation">The retained workload delegate.</param>
    /// <returns>The observed warmup duration in milliseconds.</returns>
    private static double Warmup(Func<int, double> operation)
    {
        var iterations = InitialIterationCount;
        var started = Stopwatch.GetTimestamp();
        for (var round = 0; round < MaximumWarmupBatches; round++)
        {
            var checksum = operation(iterations);
            MathWorkload.VerifyClose(checksum, checksum);
            var elapsedMilliseconds = ToMilliseconds(Stopwatch.GetTimestamp() - started);
            if ((round + 1) >= MinimumWarmupBatches && elapsedMilliseconds >= MinimumWarmupMilliseconds)
            {
                return elapsedMilliseconds;
            }

            if ((round + 1) % WarmupGrowthInterval == 0)
            {
                iterations = Math.Min(iterations * 2, MaximumIterationCount);
            }
        }

        throw new InvalidOperationException("The bounded warmup did not reach its minimum duration; no measurements are published.");
    }

    /// <summary>Selects one bounded batch size targeting twenty milliseconds after warmup.</summary>
    /// <param name="operation">The retained workload delegate.</param>
    /// <returns>The fixed operation count used by all five measured repeats.</returns>
    private static int Calibrate(Func<int, double> operation)
    {
        var iterations = InitialIterationCount;
        for (var round = 0; round < MaximumCalibrationRounds; round++)
        {
            var baselineChecksum = operation(iterations);
            var started = Stopwatch.GetTimestamp();
            var checksum = operation(iterations);
            var elapsedMilliseconds = ToMilliseconds(Stopwatch.GetTimestamp() - started);
            MathWorkload.VerifyClose(baselineChecksum, checksum);
            if (elapsedMilliseconds >= TargetBatchMilliseconds * (1 - CalibrationTolerance) &&
                elapsedMilliseconds <= TargetBatchMilliseconds * (1 + CalibrationTolerance))
            {
                return iterations;
            }

            if (round + 1 == MaximumCalibrationRounds)
            {
                return iterations;
            }

            var factor = elapsedMilliseconds > 0
                ? Math.Clamp(TargetBatchMilliseconds / elapsedMilliseconds, MinimumAdjustmentFactor, MaximumAdjustmentFactor)
                : MaximumAdjustmentFactor;
            var proposed = (int)Math.Clamp(Math.Ceiling(iterations * factor), 1, MaximumIterationCount);
            if (proposed == iterations)
            {
                return iterations;
            }

            iterations = proposed;
        }

        return iterations;
    }

    /// <summary>Converts elapsed monotonic timer ticks without allocating a stopwatch object.</summary>
    /// <param name="ticks">The elapsed timer ticks.</param>
    /// <returns>The elapsed duration in milliseconds.</returns>
    private static double ToMilliseconds(long ticks) => ticks * MillisecondsPerSecond / Stopwatch.Frequency;

}

/// <summary>Retains bounded deterministic inputs and scratch arrays for allocation-sensitive workloads.</summary>
internal sealed class MathWorkload
{
    /// <summary>The number of retained transform and quaternion inputs.</summary>
    private const int InputCount = 32;

    /// <summary>The number of retained positions transformed as an array.</summary>
    private const int PointCount = 64;

    /// <summary>The number of interpolation coefficients, including both endpoints.</summary>
    private const int InterpolationStepCount = 17;

    /// <summary>The deterministic coefficient used to vary inputs.</summary>
    private const double VariationStep = 0.03125;

    /// <summary>The positive minimum scale applied to retained inputs.</summary>
    private const double MinimumScale = 0.75;

    /// <summary>The second scale variation coefficient.</summary>
    private const double SecondScaleStep = 0.015625;

    /// <summary>The deterministic increment of an axis-angle rotation in degrees.</summary>
    private const double AngleStep = 11.25;

    /// <summary>The comparison tolerance for independent fixtures and repeat checksums.</summary>
    private const double RelativeTolerance = 1e-11;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureTwo = 2;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureThree = 3;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureFour = 4;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureFive = 5;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureSix = 6;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureSeven = 7;

    /// <summary>The independently specified projective fixture coefficients.</summary>
    private const double FixtureTen = 10;

    /// <summary>The independently specified transformed homogeneous Y coordinate.</summary>
    private const double FixtureThirteen = 13;

    /// <summary>The independently specified transformed homogeneous Z coordinate.</summary>
    private const double FixtureNineteen = 19;

    /// <summary>The independently specified quarter-turn angle in degrees.</summary>
    private const double QuarterTurnDegrees = 90;

    /// <summary>The independently specified half interpolation coefficient.</summary>
    private const double HalfInterpolation = 0.5;

    /// <summary>The independently specified half of a quarter-turn angle.</summary>
    private const double HalfQuarterTurnDegrees = 45;

    /// <summary>The retained baseline positions.</summary>
    private readonly Point3D[] _points = new Point3D[PointCount];

    /// <summary>The exclusively owned scratch positions for array workloads.</summary>
    private readonly Point3D[] _scratch = new Point3D[PointCount];

    /// <summary>The retained displacement inputs.</summary>
    private readonly Vector3D[] _vectors = new Vector3D[InputCount];

    /// <summary>The retained homogeneous point inputs.</summary>
    private readonly Point4D[] _homogeneousPoints = new Point4D[InputCount];

    /// <summary>The retained centers for composition.</summary>
    private readonly Point3D[] _centers = new Point3D[InputCount];

    /// <summary>The retained positive scales for composition.</summary>
    private readonly Vector3D[] _scales = new Vector3D[InputCount];

    /// <summary>The retained translations for composition.</summary>
    private readonly Vector3D[] _offsets = new Vector3D[InputCount];

    /// <summary>The retained unit quaternion endpoints.</summary>
    private readonly Quaternion[] _rotations = new Quaternion[InputCount];

    /// <summary>The retained affine transform inputs.</summary>
    private readonly Matrix3D[] _affine = new Matrix3D[InputCount];

    /// <summary>The retained invertible projective transform inputs.</summary>
    private readonly Matrix3D[] _general = new Matrix3D[InputCount];

    /// <summary>Prepares deterministic bounded inputs and rejects invalid inverse fixtures outside measurement.</summary>
    internal MathWorkload()
    {
        for (var index = 0; index < PointCount; index++)
        {
            var value = (index + 1) * VariationStep;
            _points[index] = new(value, -value, value * value);
        }

        for (var index = 0; index < InputCount; index++)
        {
            var value = (index + 1) * VariationStep;
            _vectors[index] = new(value, 1 - value, -value);
            _homogeneousPoints[index] = new(value, 1 - value, value * value, 1);
            _centers[index] = new(value, -value, 1 - value);
            _scales[index] = new(MinimumScale + value, MinimumScale + (index * SecondScaleStep), 1 + value);
            _offsets[index] = new(-value, value, value * value);
            _rotations[index] = new(new Vector3D(1, 1 + value, 1 - value), index * AngleStep);
            _affine[index] = Compose(index);
            _general[index] = GeneralFixture();
            _general[index].Prepend(_affine[index]);
            if (!_general[index].HasInverse)
            {
                throw new InvalidOperationException("The independently prepared projective input is not invertible.");
            }
        }
    }

    /// <summary>Checks independent analytical inputs before warming or timing any workload.</summary>
    internal static void VerifyBaseline()
    {
        var center = new Point3D(FixtureTwo, FixtureThree, FixtureFour);
        var centered = Matrix3D.Identity;
        centered.ScaleAt(new Vector3D(FixtureTwo, FixtureThree, FixtureFour), center);
        centered.RotateAt(new Quaternion(new Vector3D(0, 0, 1), QuarterTurnDegrees), center);
        VerifyPoint(center, centered.Transform(center));
        VerifyPoint(new Point3D(FixtureTwo, FixtureFive, FixtureFour), centered.Transform(new Point3D(FixtureThree, FixtureThree, FixtureFour)));

        var projective = GeneralFixture();
        var input = new Point4D(1, FixtureTwo, FixtureThree, 1);
        VerifyHomogeneous(new Point4D(FixtureSeven, FixtureThirteen, FixtureNineteen, FixtureFive), projective.Transform(input));
        projective.Invert();
        // Explicit inverse rows derived independently by inversion of two triangular 2x2 blocks.
        VerifyHomogeneous(new Point4D(1 / FixtureTwo, -1 / FixtureSix, 0, 0), projective.Transform(new Point4D(1, 0, 0, 0)));
        VerifyHomogeneous(new Point4D(0, 1 / FixtureThree, 0, 0), projective.Transform(new Point4D(0, 1, 0, 0)));
        VerifyHomogeneous(new Point4D(FixtureFive / FixtureTwo, FixtureSeven / FixtureSix, FixtureTwo, -1), projective.Transform(new Point4D(0, 0, 1, 0)));
        VerifyHomogeneous(new Point4D(-FixtureTen, -(FixtureSeven * FixtureTwo) / FixtureThree, -FixtureSeven, FixtureFour), projective.Transform(new Point4D(0, 0, 0, 1)));

        var halfway = Quaternion.Slerp(Quaternion.Identity, new Quaternion(new Vector3D(0, 0, 1), QuarterTurnDegrees), HalfInterpolation);
        VerifyClose(HalfQuarterTurnDegrees, halfway.Angle);
        VerifyClose(1, halfway.X * halfway.X + halfway.Y * halfway.Y + halfway.Z * halfway.Z + halfway.W * halfway.W);

        var batch = new[] { new Point3D(1, FixtureTwo, FixtureThree), new Point3D(-1, -FixtureTwo, -FixtureThree) };
        centered = Matrix3D.Identity;
        centered.Scale(new Vector3D(FixtureTwo, FixtureThree, FixtureFour));
        centered.Transform(batch);
        VerifyPoint(new Point3D(FixtureTwo, FixtureSix, FixtureThree * FixtureFour), batch[0]);
        VerifyPoint(new Point3D(-FixtureTwo, -FixtureSix, -(FixtureThree * FixtureFour)), batch[1]);
    }

    /// <summary>Runs scalar point and displacement transforms over retained affine inputs.</summary>
    /// <param name="iterations">The bounded operation count.</param>
    /// <returns>A checksum over observable transformed components.</returns>
    internal double TransformScalars(int iterations)
    {
        var checksum = 0D;
        for (var index = 0; index < iterations; index++)
        {
            var slot = index % InputCount;
            var point = _affine[slot].Transform(_points[index % PointCount]);
            var vector = _affine[slot].Transform(_vectors[slot]);
            checksum += point.X + point.Y + point.Z + vector.X + vector.Y + vector.Z;
        }

        return checksum;
    }

    /// <summary>Copies retained source positions into owned scratch storage and transforms them in place.</summary>
    /// <param name="iterations">The bounded frame count.</param>
    /// <returns>A checksum over all transformed positions.</returns>
    internal double TransformArray(int iterations)
    {
        var checksum = 0D;
        for (var index = 0; index < iterations; index++)
        {
            Array.Copy(_points, _scratch, PointCount);
            _affine[index % InputCount].Transform(_scratch);
            for (var point = 0; point < PointCount; point++)
            {
                checksum += _scratch[point].X + _scratch[point].Y + _scratch[point].Z;
            }
        }

        return checksum;
    }

    /// <summary>Constructs centered scale, rotation and translation matrices using retained inputs.</summary>
    /// <param name="iterations">The bounded composition count.</param>
    /// <returns>A checksum over transformed retained positions.</returns>
    internal double ComposeCentered(int iterations)
    {
        var checksum = 0D;
        for (var index = 0; index < iterations; index++)
        {
            var matrix = Compose(index % InputCount);
            var point = matrix.Transform(_points[index % PointCount]);
            checksum += point.X + point.Y + point.Z;
        }

        return checksum;
    }

    /// <summary>Interpolates varied unit quaternion endpoints and includes both endpoint coefficients.</summary>
    /// <param name="iterations">The bounded interpolation count.</param>
    /// <returns>A checksum over all interpolated quaternion components.</returns>
    internal double InterpolateQuaternions(int iterations)
    {
        var checksum = 0D;
        for (var index = 0; index < iterations; index++)
        {
            var from = index % InputCount;
            var to = (from + 1) % InputCount;
            var coefficient = (index % InterpolationStepCount) / (double)(InterpolationStepCount - 1);
            var result = Quaternion.Slerp(_rotations[from], _rotations[to], coefficient);
            checksum += result.X + result.Y + result.Z + result.W;
        }

        return checksum;
    }

    /// <summary>Inverts retained general projective matrices and transforms homogeneous inputs.</summary>
    /// <param name="iterations">The bounded inversion count.</param>
    /// <returns>A checksum over all homogeneous result components.</returns>
    internal double InvertGeneral(int iterations)
    {
        var checksum = 0D;
        for (var index = 0; index < iterations; index++)
        {
            var slot = index % InputCount;
            var inverse = _general[slot];
            inverse.Invert();
            var point = inverse.Transform(_homogeneousPoints[slot]);
            checksum += point.X + point.Y + point.Z + point.W;
        }

        return checksum;
    }

    /// <summary>Rejects nonfinite or materially different independent fixture results.</summary>
    /// <param name="expected">The independently calculated expected value.</param>
    /// <param name="actual">The observed public-API value.</param>
    internal static void VerifyClose(double expected, double actual)
    {
        var tolerance = RelativeTolerance * Math.Max(1, Math.Abs(expected));
        if (double.IsFinite(actual) && Math.Abs(expected - actual) <= tolerance)
        {
            return;
        }

        throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"Invalid checksum or analytical fixture: expected {expected:R}, actual {actual:R}."));
    }

    /// <summary>Constructs the independently specified general projective fixture.</summary>
    /// <returns>An invertible, nonaffine matrix with shear and homogeneous coupling.</returns>
    private static Matrix3D GeneralFixture() => new(
        FixtureTwo, 1, 0, 0,
        0, FixtureThree, 0, 0,
        0, 0, FixtureFour, 1,
        FixtureFive, FixtureSix, FixtureSeven, FixtureTwo);

    /// <summary>Checks a three-dimensional independent coordinate fixture.</summary>
    /// <param name="expected">The independently calculated expected point.</param>
    /// <param name="actual">The observed transformed point.</param>
    private static void VerifyPoint(Point3D expected, Point3D actual)
    {
        VerifyClose(expected.X, actual.X);
        VerifyClose(expected.Y, actual.Y);
        VerifyClose(expected.Z, actual.Z);
    }

    /// <summary>Checks all four independently calculated homogeneous components.</summary>
    /// <param name="expected">The independently calculated expected point.</param>
    /// <param name="actual">The observed homogeneous point.</param>
    private static void VerifyHomogeneous(Point4D expected, Point4D actual)
    {
        VerifyClose(expected.X, actual.X);
        VerifyClose(expected.Y, actual.Y);
        VerifyClose(expected.Z, actual.Z);
        VerifyClose(expected.W, actual.W);
    }

    /// <summary>Composes retained centered affine transform inputs without allocating managed objects.</summary>
    /// <param name="slot">The retained input index.</param>
    /// <returns>The composed affine transformation.</returns>
    private Matrix3D Compose(int slot)
    {
        var matrix = Matrix3D.Identity;
        matrix.ScaleAt(_scales[slot], _centers[slot]);
        matrix.RotateAt(_rotations[slot], _centers[slot]);
        matrix.Translate(_offsets[slot]);
        return matrix;
    }
}
