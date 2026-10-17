using System.Reflection;
using System.Windows.Input.Manipulations;
using TUnit.Core;

/// <summary>RPF-owned angular continuity units, not genuine implementation parity rows.</summary>
[NotInParallel]
public sealed class OrientationUnwrapContracts
{
    [Test]
    public void AdjacentTurnsRemainContinuousAcrossEitherSeam()
    {
        Type sequence = typeof(Manipulator2D).Assembly.GetType(
            "System.Windows.Input.Manipulations.ManipulationSequence", throwOnError: true)!;
        MethodInfo adjust = sequence.GetMethod("AdjustOrientation",
            BindingFlags.NonPublic | BindingFlags.Static, null, [typeof(float), typeof(float)], null)!;

        // Physically adjacent headings straddle the signed representation seam.
        // Clockwise and counterclockwise crossings must both remain a small turn.
        Check(-3f, 3f, +1);
        Check(3f, -3f, -1);
        Require(Invoke(0.25f, 0f) == 0.25f, "nearby headings retain their representation");

        void Check(float value, float reference, int direction)
        {
            float result = Invoke(value, reference);
            float displacement = result - reference;
            Require(float.IsFinite(result), "unwrapped heading is finite");
            Require(MathF.Abs(displacement) < 0.3f && Math.Sign(displacement) == direction,
                "seam crossing preserves the small signed physical displacement");
            Require(MathF.Abs(MathF.Sin(result) - MathF.Sin(value)) < 0.000001f
                && MathF.Abs(MathF.Cos(result) - MathF.Cos(value)) < 0.000001f,
                "unwrapping preserves the represented geometric direction");
            Require(Invoke(result, reference) == result, "continuous representation is stable");
        }

        float Invoke(float value, float reference) => (float)adjust.Invoke(null, [value, reference])!;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
