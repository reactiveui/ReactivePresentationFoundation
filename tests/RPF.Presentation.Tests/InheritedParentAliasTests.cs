// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks native inherited source aliases after an interrupted owner notification.</summary>
public sealed class InheritedParentAliasTests
{
    /// <summary>Names the test owner value and interruption exception message.</summary>
    private const string OwnerValue = "owner";

    /// <summary>Names the value used to verify resumed inheritance changes.</summary>
    private const string ThirdValue = "third";

    /// <summary>Names the value used to promote inherited storage.</summary>
    private const string PromoteValue = "promote";

    /// <summary>Names the child metadata default used by inherited identity tests.</summary>
    private const string ChildDefaultValue = "child-default";

    /// <summary>Names the result supplied by a deferred inherited value.</summary>
    private const string DeferredValue = "deferred";

    /// <summary>Names the local value that wins a reentrant deferred read.</summary>
    private const string WinnerValue = "winner";

    /// <summary>Ordinary inherited reads follow the previously established source without delayed notifications.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryInheritedReadDoesNotDeliverAnInterruptedChange(bool cache)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => events.Add(args);
        var previous = child.DataContext;
        var failure = new InvalidOperationException(OwnerValue);
        owner.DataContextChanged += (_, args) =>
        {
            if (!Equals(args.NewValue, "new"))
            {
                return;
            }

            throw failure;
        };
        await Assert.That(() => owner.DataContext = "new").Throws<InvalidOperationException>();
        var inherited = child.DataContext;
        var interruptedCount = events.Count;
        owner.DataContext = ThirdValue;
        await Assert.That(previous).IsEqualTo("old");
        await Assert.That(inherited).IsEqualTo("new");
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].OldValue).IsEqualTo("new");
        await Assert.That(events[0].NewValue).IsEqualTo(ThirdValue);
        GC.KeepAlive(owner);
    }

    /// <summary>Metadata coercion that produces a different value establishes owned inherited storage.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <param name="constrain">Whether the child produces a distinct constrained value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CoercionOnlyCachesAnActuallyModifiedInheritedValue(bool cache, bool constrain)
    {
        var child = new CoercedChild { Constrain = constrain };
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => events.Add(args);
        _ = child.DataContext;
        child.Coercions = 0;
        owner.DataContextChanged += static (_, args) =>
        {
            if (!Equals(args.NewValue, "new"))
            {
                return;
            }

            throw new InvalidOperationException(OwnerValue);
        };
        await Assert.That(() => owner.DataContext = "new").Throws<InvalidOperationException>();
        var inherited = child.DataContext;
        var interruptedCoercions = child.Coercions;
        var interruptedCount = events.Count;
        owner.DataContext = ThirdValue;
        await Assert.That(inherited).IsEqualTo(constrain ? "coerced:old" : "new");
        await Assert.That(interruptedCoercions).IsEqualTo(0);
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].OldValue).IsEqualTo(constrain ? "coerced:old" : "new");
        await Assert.That(events[0].NewValue).IsEqualTo(constrain ? $"coerced:{ThirdValue}" : ThirdValue);
        GC.KeepAlive(owner);
    }

    /// <summary>Local ownership of an unrelated inherited identity permanently promotes inherited storage.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <param name="clear">Whether to clear the promoting local value before the owner changes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ClearedLocalPromotionRetainsTheInterruptedInheritedSnapshot(bool cache, bool clear)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        child.SetValue(ProbeOwner.ProbeProperty, "local");
        if (clear)
        {
            child.ClearValue(ProbeOwner.ProbeProperty);
        }

        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => events.Add(args);
        owner.DataContextChanged += static (_, args) =>
        {
            if (!Equals(args.NewValue, "new"))
            {
                return;
            }

            throw new InvalidOperationException(OwnerValue);
        };
        await Assert.That(() => owner.DataContext = "new").Throws<InvalidOperationException>();
        var inherited = child.DataContext;
        var interruptedCount = events.Count;
        owner.DataContext = ThirdValue;
        await Assert.That(inherited).IsEqualTo("old");
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].OldValue).IsEqualTo("old");
        await Assert.That(events[0].NewValue).IsEqualTo(ThirdValue);
        GC.KeepAlive(owner);
    }

    /// <summary>The first owner promotion does not install a descendant's inheritance alias when notification fails.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <param name="promoteOwner">Whether the owner already owns another inherited property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InterruptedFirstPromotionPreservesThePreviouslySynchronizedAlias(bool cache, bool promoteOwner)
    {
        var owner = new FrameworkElement();
        if (promoteOwner)
        {
            owner.SetValue(ProbeOwner.ProbeProperty, OwnerValue);
        }

        var child = new FrameworkElement();
        owner.Tag = CreateBrush(child, cache);
        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => events.Add(args);
        owner.DataContextChanged += static (_, args) =>
        {
            if (!Equals(args.NewValue, "new"))
            {
                return;
            }

            throw new InvalidOperationException(OwnerValue);
        };
        await Assert.That(() => owner.DataContext = "new").Throws<InvalidOperationException>();
        var inherited = child.DataContext;
        var interruptedCount = events.Count;
        owner.DataContext = ThirdValue;
        await Assert.That(inherited).IsEqualTo(promoteOwner ? "new" : null);
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].OldValue).IsEqualTo("new");
        await Assert.That(events[0].NewValue).IsEqualTo(ThirdValue);
        GC.KeepAlive(owner);
    }

    /// <summary>Actual source identity distinguishes an absent default from an explicit local assignment equal to that default.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <param name="explicitDefault">Whether the owner explicitly contributes its metadata default.</param>
    /// <param name="promotedChild">Whether the child already owns inherited storage.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task InterruptedInheritedDefaultsRetainActualSourceIdentity(bool cache, bool explicitDefault, bool promotedChild)
    {
        var owner = new DefaultProbeOwner();
        if (explicitDefault)
        {
            owner.SetValue(DefaultProbeOwner.ValueProperty, "owner-default");
        }

        var child = new DefaultProbeChild();
        owner.Tag = CreateBrush(child, cache);
        if (promotedChild)
        {
            child.DataContext = PromoteValue;
        }

        var previous = child.GetValue(DefaultProbeOwner.ValueProperty);
        child.Changes.Clear();
        owner.Fail = true;
        await Assert.That(() => owner.SetValue(DefaultProbeOwner.ValueProperty, "new")).Throws<InvalidOperationException>();
        var interrupted = child.GetValue(DefaultProbeOwner.ValueProperty);
        var interruptedCount = child.Changes.Count;
        owner.SetValue(DefaultProbeOwner.ValueProperty, ThirdValue);
        await Assert.That(previous).IsEqualTo(explicitDefault ? "owner-default" : ChildDefaultValue);
        var expectedAlias = explicitDefault ? "new" : ChildDefaultValue;
        await Assert.That(interrupted).IsEqualTo(promotedChild ? previous : expectedAlias);
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(child.Changes.Count).IsEqualTo(1);
        await Assert.That(child.Changes[0].OldValue).IsEqualTo(promotedChild ? previous : "new");
        await Assert.That(child.Changes[0].NewValue).IsEqualTo(ThirdValue);
        GC.KeepAlive(owner);
    }

    /// <summary>Promotion retains an accepted deferred ancestor reference without evaluating or replacing it with stale Core storage.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PromotionRetainsOpaqueDeferredAncestorUntilDemanded(bool cache)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        var reads = 0;
        Func<object?> projection = () =>
        {
            reads++;
            return DeferredValue;
        };
        InstallDeferred(owner, projection);
        child.SetValue(ProbeOwner.ProbeProperty, PromoteValue);
        var promotionReads = reads;
        owner.DataContextChanged += static (_, _) => throw new InvalidOperationException(OwnerValue);
        await Assert.That(() => owner.SetValue(FrameworkElement.DataContextProperty, "hidden")).Throws<InvalidOperationException>();
        var beforeDemand = reads;
        var first = child.DataContext;
        var second = child.DataContext;
        await Assert.That(promotionReads).IsEqualTo(0);
        await Assert.That(beforeDemand).IsEqualTo(0);
        await Assert.That(first).IsEqualTo(DeferredValue);
        await Assert.That(second).IsEqualTo(DeferredValue);
        await Assert.That(reads).IsEqualTo(1);
        GC.KeepAlive(owner);
    }

    /// <summary>Imported deferred recursion fails predictably and leaves the exact producer available for retry.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RecursiveImportedDeferredReadCanRetry(bool cache)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        var recurse = true;
        InstallDeferred(owner, () => recurse ? child.DataContext : "retry");
        child.SetValue(ProbeOwner.ProbeProperty, PromoteValue);
        await Assert.That(() => child.DataContext).Throws<InvalidOperationException>();
        recurse = false;
        await Assert.That(child.DataContext).IsEqualTo("retry");
        GC.KeepAlive(owner);
    }

    /// <summary>A replacing local admission during imported projection wins without reentering the old provider.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImportedDeferredReadPreservesReentrantLocalReplacement(bool cache)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = "old", Tag = CreateBrush(child, cache) };
        var reads = 0;
        InstallDeferred(owner, () =>
        {
            reads++;
            child.SetValue(FrameworkElement.DataContextProperty, WinnerValue);
            return "stale";
        });
        child.SetValue(ProbeOwner.ProbeProperty, PromoteValue);
        var first = child.DataContext;
        var second = child.DataContext;
        await Assert.That(first).IsEqualTo(WinnerValue);
        await Assert.That(second).IsEqualTo(WinnerValue);
        await Assert.That(child.ReadLocalValue(FrameworkElement.DataContextProperty)).IsEqualTo(WinnerValue);
        await Assert.That(reads).IsEqualTo(1);
        GC.KeepAlive(owner);
    }

    /// <summary>A successful clear invalidates an indirect old contribution even when its interrupted introduction never created a raw child layer.</summary>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAfterInterruptedFirstContributionPublishesTheNativeOldAlias(bool cache)
    {
        var child = new FrameworkElement();
        var owner = new FrameworkElement { Tag = CreateBrush(child, cache) };
        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => events.Add(args);
        owner.DataContextChanged += static (_, args) =>
        {
            if (!Equals(args.NewValue, "new"))
            {
                return;
            }

            throw new InvalidOperationException(OwnerValue);
        };
        await Assert.That(() => owner.DataContext = "new").Throws<InvalidOperationException>();
        var interrupted = child.DataContext;
        var interruptedCount = events.Count;
        owner.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(interrupted).IsNull();
        await Assert.That(interruptedCount).IsEqualTo(0);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].OldValue).IsEqualTo("new");
        await Assert.That(events[0].NewValue).IsNull();
        GC.KeepAlive(owner);
    }

    /// <summary>Constructs a retained inheritance context without scheduling visual layout.</summary>
    /// <param name="child">The detached visual.</param>
    /// <param name="cache">Whether to use a bitmap cache brush.</param>
    /// <returns>The retained brush.</returns>
    private static Brush CreateBrush(FrameworkElement child, bool cache) => cache
        ? new BitmapCacheBrush(child) { AutoLayoutContent = false }
        : new VisualBrush(child) { AutoLayoutContent = false };

    /// <summary>Installs the existing internal deferred producer without materializing its value.</summary>
    /// <param name="owner">The actual ancestor owning the accepted source.</param>
    /// <param name="projection">The retained producer.</param>
    private static void InstallDeferred(FrameworkElement owner, Func<object?> projection) =>
        _ = typeof(DependencyObject).GetMethod("InstallDeferredCurrentValueRequest", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(owner, [FrameworkElement.DataContextProperty, projection]);

    /// <summary>Supplies an unrelated inherited identity used to promote native storage.</summary>
    private static class ProbeOwner
    {
        /// <summary>The unrelated inheritable identity.</summary>
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "Probe",
            typeof(object),
            typeof(ProbeOwner),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
    }

    /// <summary>Contributes a custom inherited property and can interrupt its metadata callback.</summary>
    private sealed class DefaultProbeOwner : FrameworkElement
    {
        /// <summary>The custom inherited identity with a distinct owner default.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
            "Value",
            typeof(object),
            typeof(DefaultProbeOwner),
            new FrameworkPropertyMetadata("owner-default", FrameworkPropertyMetadataOptions.Inherits, Changed));

        /// <summary>Gets or sets whether the new value interrupts the owner callback.</summary>
        internal bool Fail { get; set; }

        /// <summary>Retains child transitions and interrupts only the requested owner value.</summary>
        /// <param name="owner">The actual changed owner.</param>
        /// <param name="args">The exact effective transition.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            if (owner is DefaultProbeChild child)
            {
                child.Changes.Add(args);
            }

            if (owner is not DefaultProbeOwner { Fail: true } || !Equals(args.NewValue, "new"))
            {
                return;
            }

            throw new InvalidOperationException(OwnerValue);
        }
    }

    /// <summary>Uses a distinct metadata default whenever its native parent does not contribute.</summary>
    private sealed class DefaultProbeChild : FrameworkElement
    {
        /// <summary>Initializes static members of the <see cref="DefaultProbeChild"/> class.</summary>
        static DefaultProbeChild() => DefaultProbeOwner.ValueProperty.OverrideMetadata(
            typeof(DefaultProbeChild),
            new FrameworkPropertyMetadata(ChildDefaultValue, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Gets the actual custom-property callbacks.</summary>
        internal List<DependencyPropertyChangedEventArgs> Changes { get; } = [];
    }

    /// <summary>Counts coercion and optionally produces a distinct inherited effective value.</summary>
    private sealed class CoercedChild : FrameworkElement
    {
        /// <summary>Initializes static members of the <see cref="CoercedChild"/> class.</summary>
        static CoercedChild() => DataContextProperty.OverrideMetadata(
            typeof(CoercedChild),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, null, Coerce));

        /// <summary>Gets or sets whether the inherited proposal is constrained.</summary>
        internal bool Constrain { get; set; }

        /// <summary>Gets or sets the number of coercion calls.</summary>
        internal int Coercions { get; set; }

        /// <summary>Preserves identity or returns a distinct constrained value.</summary>
        /// <param name="owner">The inherited value owner.</param>
        /// <param name="value">The proposed inherited value.</param>
        /// <returns>The effective value.</returns>
        private static object? Coerce(DependencyObject owner, object? value)
        {
            var child = (CoercedChild)owner;
            child.Coercions++;
            return child.Constrain && value is string text ? $"coerced:{text}" : value;
        }
    }
}
