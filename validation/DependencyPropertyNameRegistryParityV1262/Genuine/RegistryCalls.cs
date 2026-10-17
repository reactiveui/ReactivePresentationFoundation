using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

/// <summary>Public registrations compiled against Microsoft WPF; reflection invokes only the real internal lookup.</summary>
public static class RegistryCalls
{
    private static readonly MethodInfo Lookup = typeof(DependencyProperty).GetMethod("FromName", BindingFlags.NonPublic | BindingFlags.Static, null, [typeof(string), typeof(Type)], null)!;
    private static readonly List<string> Initializations = [];

    public static int Common() => RunAll();

    public static int RunAll()
    {
        FieldlessAndShadowing();
        OwnersAndOverrides();
        RegistrationFailures();
        LazyInitialization();
        Lifetime();
        ConcurrentPublication();
        ConcurrentOwnerPublication();
        SnapshotApplicability();
        return 31;
    }

    public static int FieldlessAndShadowing()
    {
        var original = DependencyProperty.Register("Fieldless", typeof(int), typeof(Original));
        Check(ReferenceEquals(Find("Fieldless", typeof(Derived)), original), "inherited fieldless");
        var shadow = DependencyProperty.Register("Fieldless", typeof(int), typeof(Derived));
        Check(ReferenceEquals(Find("Fieldless", typeof(Derived)), shadow), "derived shadow");
        Check(ReferenceEquals(Find("Fieldless", typeof(Original)), original), "base identity");
        Check(Find("fieldless", typeof(Derived)) is null, "ordinal case");
        Check(Find("", typeof(Derived)) is null, "empty name miss");
        Check(Find(" ", typeof(Derived)) is null, "whitespace name miss");
        Check(Find("Absent", typeof(IDisposable)) is null, "interface miss");
        Check(Find("Absent", typeof(int)) is null, "value type miss");
        var objectProperty = DependencyProperty.RegisterAttached("ObjectRegistry1262", typeof(int), typeof(object));
        Check(ReferenceEquals(Find("ObjectRegistry1262", typeof(Derived)), objectProperty), "object included");
        var attached = DependencyProperty.RegisterAttached("Attached", typeof(string), typeof(Original));
        Check(ReferenceEquals(Find("Attached", typeof(Original)), attached), "attached registration");
        Throws<ArgumentNullException>(() => Find(null!, typeof(Original)));
        Throws<ArgumentNullException>(() => Find("Fieldless", null!));
        return 31;
    }

    public static int OwnersAndOverrides()
    {
        var property = DependencyProperty.Register("Owned", typeof(int), typeof(Original), new PropertyMetadata(3));
        property.OverrideMetadata(typeof(MetadataOnly), new PropertyMetadata(7));
        Check(Find("Owned", typeof(MetadataOnly)) is null, "override is not owner");
        Check(ReferenceEquals(property.AddOwner(typeof(Additional)), property), "AddOwner identity");
        Check(ReferenceEquals(Find("Owned", typeof(AdditionalChild)), property), "added owner inheritance");
        Check(Equals(property.GetMetadata(typeof(Additional)).DefaultValue, 3), "default metadata");
        Check(ReferenceEquals(property.AddOwner(typeof(MetadataOnly), null!), property), "existing metadata can become owner");
        Check(Equals(property.GetMetadata(typeof(MetadataOnly)).DefaultValue, 7), "existing metadata retained");
        property.AddOwner(typeof(WithMetadata), new PropertyMetadata(11));
        Check(ReferenceEquals(Find("Owned", typeof(WithMetadata)), property), "metadata owner published");
        Check(Equals(property.GetMetadata(typeof(WithMetadata)).DefaultValue, 11), "owner metadata");
        Throws<ArgumentException>(() => property.AddOwner(typeof(Original)));
        Throws<ArgumentException>(() => property.AddOwner(typeof(Additional)));
        var unused = new PropertyMetadata(13);
        Throws<ArgumentException>(() => property.AddOwner(typeof(Additional), unused));
        unused.DefaultValue = 17;
        Throws<ArgumentNullException>(() => property.AddOwner(null!));
        Throws<ArgumentNullException>(() => property.AddOwner(null!, new PropertyMetadata(0)));
        Throws<ArgumentException>(() => property.AddOwner(typeof(FailedOwner), new PropertyMetadata("bad")));
        Check(Find("Owned", typeof(FailedOwner)) is null, "failed metadata unpublished");
        property.AddOwner(typeof(FailedOwner), new PropertyMetadata(19));
        Check(ReferenceEquals(Find("Owned", typeof(FailedOwner)), property), "failed metadata retry");
        var readOnly = DependencyProperty.RegisterReadOnly("ReadOnly", typeof(int), typeof(Original), new PropertyMetadata(0)).DependencyProperty;
        readOnly.AddOwner(typeof(Additional));
        Check(ReferenceEquals(Find("ReadOnly", typeof(Additional)), readOnly), "read-only null metadata owner");
        Throws<InvalidOperationException>(() => readOnly.AddOwner(typeof(WithMetadata), new PropertyMetadata(0)));
        Check(Find("ReadOnly", typeof(WithMetadata)) is null, "read-only failed owner unpublished");
        var attached = DependencyProperty.RegisterAttachedReadOnly("ReadOnlyAttached", typeof(int), typeof(Original), new PropertyMetadata(0)).DependencyProperty;
        Check(ReferenceEquals(Find("ReadOnlyAttached", typeof(Original)), attached), "attached read-only");
        return 31;
    }

    public static int RegistrationFailures()
    {
        var original = DependencyProperty.Register("Duplicate", typeof(int), typeof(Original));
        var unused = new PropertyMetadata(5);
        Throws<ArgumentException>(() => DependencyProperty.Register("Duplicate", typeof(int), typeof(Original), unused));
        unused.DefaultValue = 17;
        Check(ReferenceEquals(Find("Duplicate", typeof(Original)), original), "duplicate preserves original");
        Throws<ArgumentException>(() => DependencyProperty.RegisterAttached("Duplicate", typeof(int), typeof(Original)));
        var other = DependencyProperty.Register("Duplicate", typeof(int), typeof(Additional));
        Throws<ArgumentException>(() => other.AddOwner(typeof(Original), new PropertyMetadata(9)));
        Check(ReferenceEquals(other.GetMetadata(typeof(Original)), other.DefaultMetadata), "duplicate alias does not change metadata");
        Throws<ArgumentException>(() => DependencyProperty.RegisterAttached("BadDefault", typeof(int), typeof(Original), new PropertyMetadata("bad")));
        Check(Find("BadDefault", typeof(Original)) is null, "bad default unpublished");
        _ = DependencyProperty.RegisterAttached("BadDefault", typeof(int), typeof(Original), new PropertyMetadata(0));
        Throws<ApplicationException>(() => DependencyProperty.RegisterAttached("ThrowApply", typeof(int), typeof(Original), new ThrowingMetadata()));
        Check(Find("ThrowApply", typeof(Original)) is null, "throwing apply unpublished");
        _ = DependencyProperty.RegisterAttached("ThrowApply", typeof(int), typeof(Original));
        Throws<ArgumentException>(() => DependencyProperty.RegisterAttached("BadValidation", typeof(int), typeof(Original), new PropertyMetadata(0), _ => false));
        Check(Find("BadValidation", typeof(Original)) is null, "validator unpublished");
        var reentry = new ReentrantMetadata();
        var reentrant = DependencyProperty.RegisterAttached("Reentry", typeof(int), typeof(Original), reentry);
        Check(reentry.SawUnpublished && ReferenceEquals(Find("Reentry", typeof(Original)), reentrant), "application before publication");
        return 31;
    }

    public static int LazyInitialization()
    {
        Check(Find("Lazy", typeof(LazyDerived))?.OwnerType == typeof(LazyDerived), "lazy derived registration");
        Check(Initializations.SequenceEqual(["derived"]), "first hit does not initialize ancestor");
        Check(Find("BaseOnly", typeof(LazyDerived))?.OwnerType == typeof(LazyBase), "lazy base fallback");
        Check(Initializations.SequenceEqual(["derived", "base"]), "derived then base");
        var preexisting = DependencyProperty.Register("Existing", typeof(int), typeof(Preexisting));
        Check(ReferenceEquals(Find("Existing", typeof(Preexisting)), preexisting), "preexisting lookup");
        Check(Initializations.Last() == "preexisting", "cctor before preexisting lookup");
        Throws<TypeInitializationException>(() => Find("anything", typeof(BrokenInitializer)));
        return 31;
    }

    public static int Lifetime()
    {
        var weak = CreateWeak();
        var retainedGraph = CreateRetainedGraph();
        var collectibleOwners = CreateCollectibleOwners();
        for (var index = 0; index < 3; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Check(weak.IsAlive && ReferenceEquals(weak.Target, Find("Strong", typeof(Original))), "registered identity retained");
        Check(retainedGraph.All(reference => reference.IsAlive), "registered metadata and default retained");
        Check(collectibleOwners.All(reference => reference.IsAlive), "declared and additional collectible owners retained");
        return 31;
    }

    public static int ConcurrentPublication()
    {
        using var firstEntered = new ManualResetEventSlim();
        using var releaseFirst = new ManualResetEventSlim();
        var first = Task.Run(() => DependencyProperty.RegisterAttached("Race", typeof(int), typeof(Original), new BlockingMetadata(firstEntered, releaseFirst)));
        Check(firstEntered.Wait(TimeSpan.FromSeconds(10)), "first callback entered");
        DependencyProperty second;
        try
        {
            second = DependencyProperty.RegisterAttached("Race", typeof(int), typeof(Original));
            Check(ReferenceEquals(Find("Race", typeof(Original)), second), "second publishes during first callback");
        }
        finally
        {
            releaseFirst.Set();
        }

        var winner = first.GetAwaiter().GetResult();
        Check(!ReferenceEquals(winner, second) && ReferenceEquals(Find("Race", typeof(Original)), winner), "canonical last publication wins");
        return 31;
    }

    public static int ConcurrentOwnerPublication()
    {
        using var firstEntered = new ManualResetEventSlim();
        using var releaseFirst = new ManualResetEventSlim();
        var original = DependencyProperty.RegisterAttached("OwnerRace", typeof(int), typeof(Original));
        var other = DependencyProperty.RegisterAttached("OwnerRace", typeof(int), typeof(Additional));
        var first = Task.Run(() => original.AddOwner(typeof(WithMetadata), new BlockingMetadata(firstEntered, releaseFirst)));
        Check(firstEntered.Wait(TimeSpan.FromSeconds(10)), "owner callback entered");
        try
        {
            other.AddOwner(typeof(WithMetadata));
            Check(ReferenceEquals(Find("OwnerRace", typeof(WithMetadata)), other), "second owner publishes during first callback");
        }
        finally
        {
            releaseFirst.Set();
        }

        Check(ReferenceEquals(first.GetAwaiter().GetResult(), original), "first owner returns original");
        Check(ReferenceEquals(Find("OwnerRace", typeof(WithMetadata)), original), "canonical last owner publication wins");
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateRetainedGraph()
    {
        var payload = new object();
        var metadata = new PropertyMetadata(payload);
        var property = DependencyProperty.RegisterAttached("StrongGraph", typeof(object), typeof(Original), metadata);
        return [new(property), new(metadata), new(payload)];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateCollectibleOwners()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("RegistryCollectible1262"), AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Owners");
        var owner = module.DefineType("DeclaredOwner").CreateType()!;
        var additional = module.DefineType("AddedOwner").CreateType()!;
        var property = DependencyProperty.RegisterAttached("CollectibleOwner", typeof(int), owner);
        property.AddOwner(additional);
        return [new(owner), new(additional), new(property)];
    }

    public static int SnapshotApplicability()
    {
        var property = DependencyProperty.RegisterAttached("Snapshot", typeof(int), typeof(SnapshotOriginal), new PropertyMetadata(3));
        property.AddOwner(typeof(SnapshotAdditional));
        property.OverrideMetadata(typeof(SnapshotMetadata), new PropertyMetadata(7));
        _ = DependencyProperty.RegisterAttached("Snapshot", typeof(int), typeof(SnapshotOther), new PropertyMetadata(11));
        Check(Equals(new SnapshotOriginal().CloneCurrentValue().GetValue(property), 3), "declared snapshot default");
        Check(Equals(new SnapshotAdditional().CloneCurrentValue().GetValue(property), 3), "added owner snapshot default");
        Check(Equals(new SnapshotMetadata().CloneCurrentValue().GetValue(property), 7), "metadata snapshot default");
        _ = new SnapshotOther().CloneCurrentValue();
        _ = new SnapshotUnrelated().CloneCurrentValue();
        return 31;
    }

    private static DependencyProperty? Find(string name, Type owner)
    {
        try { return (DependencyProperty?)Lookup.Invoke(null, [name, owner]); }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateWeak() => new(DependencyProperty.Register("Strong", typeof(int), typeof(Original)));

    private class Original : DependencyObject;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class Derived : Original;
    private class Additional : DependencyObject;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class AdditionalChild : Additional;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class MetadataOnly : DependencyObject;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class WithMetadata : DependencyObject;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class FailedOwner : DependencyObject;
    private class LazyBase : DependencyObject
    {
        static LazyBase()
        {
            Initializations.Add("base");
            _ = DependencyProperty.Register("BaseOnly", typeof(int), typeof(LazyBase));
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class LazyDerived : LazyBase
    {
        static LazyDerived()
        {
            Initializations.Add("derived");
            _ = DependencyProperty.Register("Lazy", typeof(int), typeof(LazyDerived));
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class Preexisting : DependencyObject
    {
        static Preexisting() => Initializations.Add("preexisting");
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token; instantiation would alter the registry initialization scenario.")]
    private sealed class BrokenInitializer : DependencyObject
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "ApplicationException is the deliberate initialization-failure sentinel for exception propagation parity.")]
        static BrokenInitializer() => throw new ApplicationException("initializer");
    }

    private sealed class SnapshotOriginal : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotOriginal();
    }

    private sealed class SnapshotAdditional : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotAdditional();
    }

    private sealed class SnapshotMetadata : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotMetadata();
    }

    private sealed class SnapshotOther : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotOther();
    }

    private sealed class SnapshotUnrelated : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotUnrelated();
    }

    private sealed class ThrowingMetadata : PropertyMetadata
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "ApplicationException is the deliberate callback-failure sentinel asserted by the exception propagation parity fixture.")]
        protected override void OnApply(DependencyProperty dp, Type? targetType) => throw new ApplicationException("apply");
    }

    private sealed class ReentrantMetadata : PropertyMetadata
    {
        public bool SawUnpublished { get; private set; }
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            SawUnpublished = Find(dp.Name, dp.OwnerType) is null;
            _ = DependencyProperty.RegisterAttached("Nested1262", typeof(int), typeof(Original));
            base.OnApply(dp, targetType);
        }
    }

    private sealed class BlockingMetadata(ManualResetEventSlim entered, ManualResetEventSlim release) : PropertyMetadata
    {
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            entered.Set();
            if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("publication release");
            base.OnApply(dp, targetType);
        }
    }
}
