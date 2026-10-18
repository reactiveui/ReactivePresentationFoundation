using System.Windows.Media.Animation;

#nullable disable annotations

public static class KeyFrameContractReferenceCallerV1944
{
    public static void VerifyAll()
    {
        var consumer = new Consumer();
        IKeyFrame contract = consumer;
        object[] values = [null, new object(), "keyframe", 42, KeyTime.Uniform];
        KeyTime[] times = [KeyTime.Uniform, KeyTime.Paced, KeyTime.FromPercent(0), KeyTime.FromPercent(0.5), KeyTime.FromPercent(1), KeyTime.FromTimeSpan(TimeSpan.Zero), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3))];
        foreach (var time in times)
        foreach (var value in values)
        {
            contract.KeyTime = time;
            contract.Value = value;
            if (contract.KeyTime != time || consumer.Time != time || !ReferenceEquals(contract.Value, value) || !ReferenceEquals(consumer.Item, value))
                throw new InvalidOperationException("SDK-compiled interface property dispatch differs.");
        }
        if (consumer.Gets != times.Length * values.Length * 2 || consumer.Sets != consumer.Gets)
            throw new InvalidOperationException("Four-accessor dispatch counts differ.");
        Console.WriteLine("PASS genuine SDK four-accessor dispatch; values and storage belong to the consumer.");
    }

    private sealed class Consumer : IKeyFrame
    {
        internal KeyTime Time;
        internal object Item;
        internal int Gets;
        internal int Sets;
        KeyTime IKeyFrame.KeyTime
        {
#if !OMIT_GETTER
            get { Gets++; return Time; }
#endif
#if !READONLY_CONTRACT
            set { Sets++; Time = value; }
#endif
        }
        object IKeyFrame.Value
        {
            get { Gets++; return Item; }
            set { Sets++; Item = value; }
        }
    }
}
