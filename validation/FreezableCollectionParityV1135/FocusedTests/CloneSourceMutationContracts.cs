using System.Windows;

public sealed class CloneSourceMutationContracts
{
    [Test]
    public void ChildCloneCallbacksIgnoreAppendedSourceEntries()
    {
        foreach (var mode in Enum.GetValues<CopyMode>())
        {
            var calls = new List<string>();
            var first = new CallbackChild { Name = "first" };
            var second = new CallbackChild { Name = "second" };
            var appended = new CallbackChild { Name = "appended" };
            var source = new FreezableCollection<CallbackChild>(new[] { first, second });
            first.OnCopy = actual => { calls.Add($"first:{actual}"); source.Add(appended); };
            second.OnCopy = actual => calls.Add($"second:{actual}");
            appended.OnCopy = _ => throw new Exception("Appended entry must not be cloned.");

            var copy = Copy(source, mode);

            Check(source.Count == 3 && ReferenceEquals(source[2], appended));
            Check(copy.Count == 2 && copy[0].Name == "first" && copy[1].Name == "second");
            Check(!ReferenceEquals(copy[0], first) && !ReferenceEquals(copy[1], second));
            Check(string.Join(',', calls) == $"first:{mode},second:{mode}");
            CheckFrozenState(copy, mode);
        }
    }

    [Test]
    public void ChildCloneCallbacksObserveReplacedFollowingSourceEntries()
    {
        foreach (var mode in Enum.GetValues<CopyMode>())
        {
            var calls = new List<string>();
            var first = new CallbackChild { Name = "first" };
            var original = new CallbackChild { Name = "original" };
            var replacement = new CallbackChild { Name = "replacement" };
            var source = new FreezableCollection<CallbackChild>(new[] { first, original });
            first.OnCopy = actual => { calls.Add($"first:{actual}"); source[1] = replacement; };
            original.OnCopy = _ => throw new Exception("Replaced entry must not be cloned.");
            replacement.OnCopy = actual => calls.Add($"replacement:{actual}");

            var copy = Copy(source, mode);

            Check(source.Count == 2 && ReferenceEquals(source[1], replacement));
            Check(copy.Count == 2 && copy[0].Name == "first" && copy[1].Name == "replacement");
            Check(!ReferenceEquals(copy[0], first) && !ReferenceEquals(copy[1], replacement));
            Check(string.Join(',', calls) == $"first:{mode},replacement:{mode}");
            CheckFrozenState(copy, mode);
        }
    }

    [Test]
    public void FrozenChildrenSkipCallbacksOnlyForFrozenCopyModes()
    {
        foreach (var mode in Enum.GetValues<CopyMode>())
        {
            var calls = new List<CopyMode>();
            var child = new CallbackChild { Name = "frozen" };
            var source = new FreezableCollection<CallbackChild>(new[] { child, child });
            child.OnCopy = actual => { calls.Add(actual); source.Add(new CallbackChild()); };
            child.Freeze();

            var copy = Copy(source, mode);

            Check(copy.Count == 2);
            if (IsFrozenMode(mode))
            {
                Check(calls.Count == 0 && source.Count == 2);
                Check(ReferenceEquals(copy[0], child) && ReferenceEquals(copy[1], child));
            }
            else
            {
                Check(calls.Count == 2 && calls.All(actual => actual == mode) && source.Count == 4);
                Check(!ReferenceEquals(copy[0], child) && !ReferenceEquals(copy[1], child));
                Check(!ReferenceEquals(copy[0], copy[1]));
            }
            CheckFrozenState(copy, mode);
        }
    }

    private static FreezableCollection<CallbackChild> Copy(FreezableCollection<CallbackChild> source, CopyMode mode) => mode switch
    {
        CopyMode.Clone => source.Clone(),
        CopyMode.CloneCurrentValue => source.CloneCurrentValue(),
        CopyMode.GetAsFrozen => (FreezableCollection<CallbackChild>)source.GetAsFrozen(),
        CopyMode.GetCurrentValueAsFrozen => (FreezableCollection<CallbackChild>)source.GetCurrentValueAsFrozen(),
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    private static bool IsFrozenMode(CopyMode mode) => mode is CopyMode.GetAsFrozen or CopyMode.GetCurrentValueAsFrozen;
    private static void CheckFrozenState(FreezableCollection<CallbackChild> copy, CopyMode mode)
    {
        Check(copy.IsFrozen == IsFrozenMode(mode));
        Check(copy.All(child => child.IsFrozen == IsFrozenMode(mode)));
    }
    private static void Check(bool value)
    {
        if (!value) throw new Exception("Clone source mutation contract assertion failed.");
    }

    private enum CopyMode { Clone, CloneCurrentValue, GetAsFrozen, GetCurrentValueAsFrozen }

    private sealed class CallbackChild : Freezable
    {
        public string Name { get; set; } = "";
        public Action<CopyMode>? OnCopy { get; set; }
        protected override Freezable CreateInstanceCore() => new CallbackChild();
        protected override void CloneCore(Freezable source)
        {
            base.CloneCore(source);
            CopyCallback(source, CopyMode.Clone);
        }
        protected override void CloneCurrentValueCore(Freezable source)
        {
            base.CloneCurrentValueCore(source);
            CopyCallback(source, CopyMode.CloneCurrentValue);
        }
        protected override void GetAsFrozenCore(Freezable source)
        {
            base.GetAsFrozenCore(source);
            CopyCallback(source, CopyMode.GetAsFrozen);
        }
        protected override void GetCurrentValueAsFrozenCore(Freezable source)
        {
            base.GetCurrentValueAsFrozenCore(source);
            CopyCallback(source, CopyMode.GetCurrentValueAsFrozen);
        }
        private void CopyCallback(Freezable source, CopyMode mode)
        {
            var child = (CallbackChild)source;
            Name = child.Name;
            child.OnCopy?.Invoke(mode);
        }
    }
}
