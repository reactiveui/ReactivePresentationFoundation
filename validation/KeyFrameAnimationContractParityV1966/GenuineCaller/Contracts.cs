using System.Collections;
using System.Windows.Media.Animation;

#nullable disable annotations

public static class KeyFrameAnimationContractReferenceCallerV1966
{
    public static void VerifyAll()
    {
        var consumer = new Consumer();
        IList[] values = [null, new ArrayList(), new List<object> { new object(), "frame", 42 }, new NonEnumeratedList()];
        foreach (var value in values) Verify(consumer, value);
        if (consumer.Gets != values.Length || consumer.Sets != values.Length)
            throw new InvalidOperationException("Two-accessor dispatch counts differ.");
        Console.WriteLine("PASS genuine SDK generic IList identity/null property dispatch without enumeration; storage belongs to the consumer.");
    }

    private static void Verify<T>(T consumer, IList value) where T : IKeyFrameAnimation
    {
        consumer.KeyFrames = value;
        if (!ReferenceEquals(consumer.KeyFrames, value))
            throw new InvalidOperationException("SDK-compiled generic interface property dispatch changed IList identity.");
    }

    private sealed class Consumer : IKeyFrameAnimation
    {
        private IList items;
        internal int Gets;
        internal int Sets;
        public IList KeyFrames
        {
#if !OMIT_GETTER
            get { Gets++; return items; }
#endif
#if !READONLY_CONTRACT
            set { Sets++; items = value; }
#endif
        }
    }

    private sealed class NonEnumeratedList : ArrayList
    {
        public override IEnumerator GetEnumerator() => throw new InvalidOperationException("IList must not be enumerated.");
    }
}
