using System.Runtime.CompilerServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public sealed class Contracts
{
    private static void Check(bool condition, string message = "Factory contract mismatch") { if (!condition) throw new InvalidOperationException(message); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException(typeof(T).Name + " expected"); }
    private static Leaf Prototype() { var value = new Leaf(); value.Freeze(); return value; }
    private static DependencyProperty Property(PropertyChangedCallback? callback = null) => DependencyProperty.RegisterAttached("Factory" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Contracts), PropertyMetadata.CreateFreezableDefault(Prototype(), callback));
    private static Leaf Read(Node owner, DependencyProperty property) => (Leaf)owner.GetValue(property);

    [Test]
    public void OwnerIsolationPromotionReplacementAndClear()
    {
        var property = Property();
        var owner = new Node(); var other = new Node();
        var value = Read(owner, property);
        Check(!value.IsFrozen && !ReferenceEquals(value, Read(other, property)));
        Check(ReferenceEquals(value, Read(owner, property)));
        Check(ReferenceEquals(owner.ReadLocalValue(property), DependencyProperty.UnsetValue));
        Check(ReferenceEquals(value.InheritanceContext, owner));
        value.Touch();
        Check(ReferenceEquals(owner.ReadLocalValue(property), value));
        owner.ClearValue(property);
        var next = Read(owner, property);
        Check(!ReferenceEquals(next, value));
        owner.SetValue(property, null);
        next.Touch();
        Check(owner.GetValue(property) is null && next.InheritanceContext is null);
        owner.ClearValue(property);
        var third = Read(owner, property);
        owner.SetValue(property, new Leaf());
        third.Touch();
        Check(!ReferenceEquals(owner.GetValue(property), third));
        Check(third.InheritanceContext is null);
    }

    [Test]
    public void OrdinaryAndMetadataContracts()
    {
        Throws<ArgumentNullException>(() => PropertyMetadata.CreateFreezableDefault(null!));
        Throws<ArgumentException>(() => PropertyMetadata.CreateFreezableDefault(new Leaf()));
        var prototype = Prototype();
        var metadata = PropertyMetadata.CreateFreezableDefault(prototype);
        var property = DependencyProperty.RegisterAttached("Metadata" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), metadata);
        Check(ReferenceEquals(metadata.DefaultValue, prototype));
        Check(ReferenceEquals(new DependencyObject().GetValue(property), prototype));
        property.OverrideMetadata(typeof(DerivedNode), new PropertyMetadata());
        Check(!ReferenceEquals(new DerivedNode().GetValue(property), prototype));
        property.OverrideMetadata(typeof(NullNode), new PropertyMetadata((object)null!));
        Check(new NullNode().GetValue(property) is null);
        Throws<InvalidOperationException>(() => metadata.DefaultValue = null);
        var replaced = PropertyMetadata.CreateFreezableDefault(prototype);
        replaced.DefaultValue = null;
        var cleared = DependencyProperty.RegisterAttached("Cleared" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), replaced);
        Check(new Node().GetValue(cleared) is null);
        var ordinary = DependencyProperty.RegisterAttached("Ordinary" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), new PropertyMetadata(prototype));
        Check(ReferenceEquals(new Node().GetValue(ordinary), prototype));
    }

    [Test]
    public void ExplicitEqualLocalAssignmentRetiresFactoryOrigin()
    {
        var property = Property(); var owner = new Node(); var value = Read(owner, property);
        owner.SetValue(property, value);
        Check(ReferenceEquals(owner.ReadLocalValue(property), value));
        owner.ClearValue(property);
        Check(!ReferenceEquals(value, Read(owner, property)));
        value.Touch();
        Check(ReferenceEquals(owner.ReadLocalValue(property), DependencyProperty.UnsetValue));
    }

    [Test]
    public void ReentrantMetadataCallbackAndFailureReleaseOldDefault()
    {
        Leaf? initial = null;
        var property = Property((owner, args) => { initial!.Touch(); throw new ApplicationException("callback"); });
        var owner = new Node(); initial = Read(owner, property);
        Throws<ApplicationException>(() => owner.SetValue(property, null));
        Check(owner.GetValue(property) is null && initial.InheritanceContext is null);
        initial.Touch();
        Check(owner.GetValue(property) is null);
    }

    [Test]
    public void ReservedAndFrozenFactoryReadsRemainImmutable()
    {
        var property = Property(); var owner = new ReadingNode(property);
        Check(owner.CanFreeze && owner.LastRead!.IsFrozen);
        Check(ReferenceEquals(owner.LastRead, property.DefaultMetadata.DefaultValue));
        Check(!Read(owner, property).IsFrozen);
        owner.Freeze();
        Check(owner.GetFactoryDefault(property, (Leaf)property.DefaultMetadata.DefaultValue).IsFrozen);
        var untouched = new Node(); untouched.Freeze();
        Check(ReferenceEquals(untouched.GetFactoryDefault(property, (Leaf)property.DefaultMetadata.DefaultValue), property.DefaultMetadata.DefaultValue));
    }

    [Test]
    public void CapturedListenerCannotPromoteAfterEarlierHandlerReplacesCache()
    {
        var owner = new Node(); DependencyProperty property = null!; Leaf? replacement = null;
        var prototype = new Leaf { EarlyChange = () => { owner.SetValue(property, null); owner.ClearValue(property); replacement = Read(owner, property); } };
        prototype.Freeze();
        property = DependencyProperty.RegisterAttached("Reentrant" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), PropertyMetadata.CreateFreezableDefault(prototype));
        var first = Read(owner, property);
        first.Touch();
        Check(replacement is not null && !ReferenceEquals(first, replacement));
        Check(ReferenceEquals(owner.GetValue(property), replacement));
        Check(ReferenceEquals(owner.ReadLocalValue(property), DependencyProperty.UnsetValue));
        owner.SetValue(property, null);
        first.Touch();
        Check(ReferenceEquals(owner.GetValue(property), replacement));
    }

    [Test]
    public void FailedPromotionAndVirtualReadReplacementReleaseCache()
    {
        var metadata = PropertyMetadata.CreateFreezableDefault(Prototype());
        metadata.CoerceValueCallback = (_, _) => throw new ApplicationException("coercion");
        var property = DependencyProperty.RegisterAttached("Coercion" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), metadata);
        var owner = new Node(); var value = Read(owner, property);
        Throws<ApplicationException>(value.Touch);
        Check(value.InheritanceContext is null);
        var shadowProperty = Property(); var shadow = new ShadowNode(shadowProperty);
        var child = Read(shadow, shadowProperty); shadow.Shadow = true;
        child.Touch();
        Check(child.InheritanceContext is null);
        shadow.Shadow = false; child = Read(shadow, shadowProperty); shadow.Shadow = true;
        shadow.Notify(shadowProperty);
        Check(child.InheritanceContext is null);
        shadow.Shadow = false; child = Read(shadow, shadowProperty); child.Freeze();
        shadow.SetValue(shadowProperty, null);
        Check(shadow.GetValue(shadowProperty) is null);
    }

    [Test]
    public void CloneModesPreserveNonlocalDefaultsAndSharedIdentities()
    {
        var property = Property();
        var alias = DependencyProperty.RegisterAttached("Alias" + Guid.NewGuid().ToString("N"), typeof(Leaf), typeof(Node), new PropertyMetadata((object)null!));
        var owner = new Node(); var value = Read(owner, property);
        owner.SetValue(alias, value);
        foreach (var copy in new[] { owner.Clone(), owner.CloneCurrentValue(), owner.GetAsFrozen(), owner.GetCurrentValueAsFrozen() })
        {
            var child = (Leaf)copy.GetValue(property);
            Check(!ReferenceEquals(child, value));
            Check(ReferenceEquals(child, copy.GetValue(alias)));
            Check(ReferenceEquals(copy.ReadLocalValue(property), DependencyProperty.UnsetValue));
            Check(child.IsFrozen == copy.IsFrozen);
        }
        var mutable = (Node)owner.Clone();
        Read(mutable, property).Touch();
        Check(ReferenceEquals(mutable.ReadLocalValue(property), mutable.GetValue(property)));
        Check(ReferenceEquals(owner.ReadLocalValue(property), DependencyProperty.UnsetValue));
        value.Freeze();
        Check(ReferenceEquals(owner.GetAsFrozen().GetValue(property), value));
        Check(ReferenceEquals(owner.GetCurrentValueAsFrozen().GetValue(property), value));
        Check(!ReferenceEquals(owner.Clone().GetValue(property), value));
    }

    [Test]
    public void CyclicDefaultsUseCloneIdentityAndCannotFreeze()
    {
        var property = Property(); var owner = new Node(); var child = Read(owner, property);
        child.SetSilentOwner(owner);
        var clone = (Node)owner.Clone();
        Check(ReferenceEquals(Read(clone, property).SilentOwner, clone));
        Check(!owner.CanFreeze);
        Throws<InvalidOperationException>(owner.Freeze);
        Check(!owner.IsFrozen && !child.IsFrozen);
        Check(ReferenceEquals(owner.ReadLocalValue(property), DependencyProperty.UnsetValue));
    }

    [Test]
    public void FreezeReadsThreadsAndFailure()
    {
        var property = Property(); var untouched = new Node();
        Check(untouched.CanFreeze);
        untouched.Freeze();
        Check(ReferenceEquals(untouched.GetValue(property), property.DefaultMetadata.DefaultValue));
        var owner = new Node(); var child = Read(owner, property);
        child.RejectFreeze = true;
        Check(!owner.CanFreeze);
        Throws<InvalidOperationException>(owner.Freeze);
        Check(ReferenceEquals(child, Read(owner, property)) && !child.IsFrozen);
        child.RejectFreeze = false;
        owner.Freeze();
        Check(child.IsFrozen && ReferenceEquals(child, owner.GetValue(property)));
        Exception? failure = null;
        var thread = new Thread(() => { try { Check(ReferenceEquals(child, owner.GetValue(property))); Check(ReferenceEquals(untouched.GetValue(property), property.DefaultMetadata.DefaultValue)); } catch (Exception error) { failure = error; } });
        thread.Start(); thread.Join();
        Check(failure is null);
        var mutable = new Node();
        var wrongThread = new Thread(() => { try { mutable.GetValue(property); } catch (Exception error) { failure = error; } });
        wrongThread.Start(); wrongThread.Join();
        Check(failure is InvalidOperationException);
    }

    [Test]
    public void ReentrantReplacementDoesNotPromoteDetachedDefaults()
    {
        var property = Property(); var owner = new Node(); var initial = Read(owner, property);
        initial.Changed += (_, _) => owner.SetValue(property, null);
        initial.Touch();
        Check(owner.GetValue(property) is null);
        Check(initial.InheritanceContext is null);
        owner.ClearValue(property);
        var replacement = Read(owner, property);
        initial.Touch();
        Check(owner.GetValue(property) is null);
        replacement.Touch();
        Check(owner.GetValue(property) is null);
    }

    [Test]
    public void WeakListenerDoesNotRetainOwner()
    {
        var property = Property();
        var (owner, child) = CreateWeak(property);
        for (var index = 0; index < 5 && owner.IsAlive; index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(!owner.IsAlive);
        child.Touch();
        Check(child.InheritanceContext is null);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Owner, Leaf Child) CreateWeak(DependencyProperty property)
    {
        var owner = new Node();
        return (new WeakReference(owner), Read(owner, property));
    }

    private class Node : Freezable { protected override Freezable CreateInstanceCore() => new Node(); }
    private sealed class DerivedNode : Node { protected override Freezable CreateInstanceCore() => new DerivedNode(); }
    private sealed class NullNode : Node { protected override Freezable CreateInstanceCore() => new NullNode(); }
    private sealed class ReadingNode(DependencyProperty property) : Node
    {
        public Leaf? LastRead { get; private set; }
        protected override Freezable CreateInstanceCore() => new ReadingNode(property);
        protected override bool FreezeCore(bool checking) { LastRead = (Leaf)GetValue(property); return base.FreezeCore(checking); }
    }
    private sealed class ShadowNode(DependencyProperty property) : Node
    {
        public bool Shadow { get; set; }
        public void Notify(DependencyProperty changed) => OnPropertyChanged(new DependencyPropertyChangedEventArgs(changed, null, null));
        protected override object GetValueCore(DependencyProperty dp) => Shadow && ReferenceEquals(dp, property) ? null! : base.GetValueCore(dp);
        protected override Freezable CreateInstanceCore() => new ShadowNode(property);
    }
    private sealed class Leaf : Freezable
    {
        public bool RejectFreeze { get; set; }
        public Action? EarlyChange { get; set; }
        public Node? SilentOwner { get; private set; }
        public void Touch() { WritePreamble(); WritePostscript(); }
        public void SetSilentOwner(Node owner) { OnFreezablePropertyChanged(SilentOwner!, owner); SilentOwner = owner; }
        protected override Freezable CreateInstanceCore() => new Leaf();
        protected override bool FreezeCore(bool checking) => !RejectFreeze && base.FreezeCore(checking);
        protected override void CloneCore(Freezable source) { base.CloneCore(source); var leaf = (Leaf)source; if (leaf.EarlyChange is { } early) Changed += (_, _) => early(); var node = leaf.SilentOwner; if (node is not null) SetSilentOwner((Node)node.Clone()); }
    }
}
