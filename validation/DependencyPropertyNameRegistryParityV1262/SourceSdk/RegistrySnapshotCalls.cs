using System.Reflection;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

/// <summary>Public-callback regression for the portable Freezable default snapshot.</summary>
public static class RegistrySnapshotCalls
{
    public static int SnapshotMetadataCallbackTermination()
    {
        RunScenario(registeredOwner: false);
        RunScenario(registeredOwner: true);
        SnapshotNameCollision();
        return 31;
    }

    // Portable snapshot boundary regression: public registrations and CanFreeze exercise
    // the real graph path; reflection reads the internal snapshot without mutating state.
    public static int SnapshotNameCollision()
    {
        const string name = "SnapshotNameCollision1281";
        var unrelated = DependencyProperty.RegisterAttached(name, typeof(int), typeof(CollisionOriginal), new PropertyMetadata(3));
        var matching = DependencyProperty.RegisterAttached(name, typeof(int), typeof(CollisionOwner), new PropertyMetadata(11));
        if (ReferenceEquals(unrelated, matching) || unrelated.Name != matching.Name)
            throw new InvalidOperationException("The collision must use distinct properties with the same name.");
        var owner = new CollisionOwner();
        if (!owner.CanFreeze || !Equals(owner.GetValue(matching), 11))
            throw new InvalidOperationException("The matching owner's default must remain freezable and applicable.");

        var capture = typeof(DependencyProperty).GetMethod("CaptureApplicableDefaults", BindingFlags.NonPublic | BindingFlags.Static,
            null, [typeof(Type)], null) ?? throw new MissingMethodException("CaptureApplicableDefaults");
        var defaults = (Dictionary<DependencyProperty, object?>)capture.Invoke(null, [typeof(CollisionOwner)])!;
        if (!defaults.TryGetValue(matching, out var value) || !Equals(value, 11) || defaults.ContainsKey(unrelated))
            throw new InvalidOperationException("A same-name owner registration must include only its matching property identity.");
        return 31;
    }

    private static void RunScenario(bool registeredOwner)
    {
        using var applying = new ManualResetEventSlim();
        using var cloning = new ManualResetEventSlim();
        Exception? overrideFailure = null;
        Exception? cloneFailure = null;
        var cloneValue = -1;
        var addedOwner = false;
        var property = DependencyProperty.Register(
            "SnapshotCallback1275_" + registeredOwner,
            typeof(int),
            registeredOwner ? typeof(Freezable) : typeof(OriginalOwner),
            new PropertyMetadata(3));

        // Construct and inspect the Freezable on its own thread to respect dispatcher affinity.
        var cloneThread = new Thread(() =>
        {
            try
            {
                if (!applying.Wait(TimeSpan.FromSeconds(5)))
                    throw new TimeoutException("Metadata callback did not start.");
                var source = new SnapshotFreezable();
                cloning.Set();
                if (!source.CanFreeze)
                    throw new InvalidOperationException("The metadata-default snapshot was not freezable.");
                var clone = source.CloneCurrentValue();
                cloneValue = (int)clone.GetValue(property);
            }
            catch (Exception failure)
            {
                cloneFailure = failure;
            }
        }) { IsBackground = true };

        var metadata = new CallbackMetadata(() =>
        {
            applying.Set();
            if (!cloning.Wait(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("Clone did not start.");
            // The clone thread has no waits after signaling cloning except the runtime's
            // metadata lookup. Observe that contention before reentering the public registry.
            if (!SpinWait.SpinUntil(
                () => (cloneThread.ThreadState & ThreadState.WaitSleepJoin) != 0,
                TimeSpan.FromSeconds(5)))
                throw new TimeoutException("Clone did not reach the metadata lock.");
            addedOwner = ReferenceEquals(property.AddOwner(typeof(AdditionalOwner)), property);
        });
        var overrideThread = new Thread(() =>
        {
            try
            {
                property.OverrideMetadata(typeof(SnapshotFreezable), metadata);
            }
            catch (Exception failure)
            {
                overrideFailure = failure;
            }
        }) { IsBackground = true };

        cloneThread.Start();
        overrideThread.Start();
        if (!overrideThread.Join(TimeSpan.FromSeconds(10)) || !cloneThread.Join(TimeSpan.FromSeconds(10)))
            throw new TimeoutException("CloneCurrentValue and OnApply AddOwner deadlocked.");
        if (overrideFailure is not null)
            throw new InvalidOperationException("Metadata override failed.", overrideFailure);
        if (cloneFailure is not null)
            throw new InvalidOperationException("Current-value clone failed.", cloneFailure);
        if (!addedOwner || cloneValue != 17 || !ReferenceEquals(property.GetMetadata(typeof(SnapshotFreezable)), metadata))
            throw new InvalidOperationException("Concurrent clone lost the applied metadata or owner identity.");
        if (!Equals(property.GetMetadata(typeof(AdditionalOwner)).DefaultValue, 3))
            throw new InvalidOperationException("No-metadata AddOwner changed the default.");
        try
        {
            property.AddOwner(typeof(AdditionalOwner));
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new InvalidOperationException("The callback's added owner was not published.");
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This unrelated owner is intentionally used only as a registration type token.")]
    private sealed class CollisionOriginal : DependencyObject;

    private sealed class CollisionOwner : Freezable
    {
        protected override Freezable CreateInstanceCore() => new CollisionOwner();
    }

    private sealed class CallbackMetadata(Action callback) : PropertyMetadata(17)
    {
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            callback();
            base.OnApply(dp, targetType);
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token to test registry publication without creating instances.")]
    private sealed class OriginalOwner : DependencyObject;

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "This fixture intentionally uses the owner only as a type token to test registry publication without creating instances.")]
    private sealed class AdditionalOwner : DependencyObject;

    private sealed class SnapshotFreezable : Freezable
    {
        protected override Freezable CreateInstanceCore() => new SnapshotFreezable();
    }
}
