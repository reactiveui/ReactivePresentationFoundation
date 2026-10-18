using System.Collections;
using System.Globalization;
using System.Windows.Input;

#nullable disable annotations

public static class InputLanguageContractReferenceCallerV1978
{
    public static void VerifyAll()
    {
        var consumer = new Consumer();
        CultureInfo[] cultures = [null, new CultureInfo("en-US"), new CultureInfo("fr-FR"), CultureInfo.InvariantCulture];
        IEnumerable[] lists = [null, new ArrayList(), new object[] { "owned", 42 }, new NonEnumeratedList()];
        for (var i = 0; i < cultures.Length; i++) Verify(consumer, cultures[i], lists[i]);
        if (consumer.Gets != cultures.Length || consumer.Sets != cultures.Length || consumer.ListGets != lists.Length
            || consumer.Initializes != cultures.Length || consumer.Uninitializes != cultures.Length)
            throw new InvalidOperationException("Interface dispatch counts differ.");
        Console.WriteLine("PASS genuine SDK culture/list identity/null, lifecycle dispatch and exact counters without enumeration or OS state changes.");
    }

    private static void Verify<T>(T consumer, CultureInfo culture, IEnumerable list) where T : ConsumerBase, IInputLanguageSource
    {
        consumer.OwnedList = list;
        consumer.Initialize();
        consumer.CurrentInputLanguage = culture;
        if (!ReferenceEquals(consumer.CurrentInputLanguage, culture) || !ReferenceEquals(consumer.InputLanguageList, list))
            throw new InvalidOperationException("SDK-compiled interface dispatch changed consumer-owned identity.");
        consumer.Uninitialize();
    }

    private abstract class ConsumerBase
    {
        internal IEnumerable OwnedList;
    }

    private sealed class Consumer : ConsumerBase, IInputLanguageSource
    {
        private CultureInfo culture;
        internal int Gets, Sets, ListGets, Initializes, Uninitializes;
#if !OMIT_METHOD
        public void Initialize() => Initializes++;
#endif
        public void Uninitialize() => Uninitializes++;
        public CultureInfo CurrentInputLanguage
        {
            get { Gets++; return culture; }
#if !READONLY_CONTRACT
            set { Sets++; culture = value; }
#endif
        }
        public IEnumerable InputLanguageList { get { ListGets++; return OwnedList; } }
    }

    private sealed class NonEnumeratedList : IEnumerable
    {
        public IEnumerator GetEnumerator() => throw new InvalidOperationException("Input language list must not be enumerated.");
    }
}
