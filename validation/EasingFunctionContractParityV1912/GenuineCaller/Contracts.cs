using System.Windows.Media.Animation;

public static class EasingFunctionContractReferenceCallerV1912
{
    public static void VerifyAll()
    {
        var implementation = new Consumer();
        IEasingFunction contract = implementation;
        double[] inputs = [0d, -0d, 0.5d, 1d, -2d, 3d, double.MinValue, double.MaxValue,
            double.NaN, double.PositiveInfinity, double.NegativeInfinity];
        foreach (var input in inputs)
        {
            var output = contract.Ease(input);
            if (implementation.Calls == 0 || BitConverter.DoubleToInt64Bits(implementation.Input) != BitConverter.DoubleToInt64Bits(input)
                || BitConverter.DoubleToInt64Bits(output) != BitConverter.DoubleToInt64Bits(input))
                throw new InvalidOperationException("SDK-compiled interface dispatch must preserve input and consumer-owned return bits.");
        }
        if (implementation.Calls != inputs.Length) throw new InvalidOperationException("Dispatch count differs.");
        Console.WriteLine("PASS genuine SDK IEasingFunction dispatch: finite, signed zero, NaN and infinities; consumer-owned identity behavior only.");
    }
    private sealed class Consumer : IEasingFunction
    {
        internal int Calls;
        internal double Input;
#if !OMIT_EASE
        double IEasingFunction.Ease(double normalizedTime) { Calls++; Input = normalizedTime; return normalizedTime; }
#endif
    }
}
