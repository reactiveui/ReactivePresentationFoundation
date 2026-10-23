// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Distinguishes joint ownership callback scopes from ordinary nested visual transitions.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>The two ordinary base calls deliberately preserved by the control.</summary>
    private const int OrdinaryRepeatedBaseCoercions = 2;

    /// <summary>The three logical inherited phases in the nested joint reparent scenario.</summary>
    private const int ExpectedReparentCoercions = 3;

    /// <summary>The independently current detach and new-attach physical lower phases.</summary>
    private const int ExpectedOwnedPhysicalPhases = 2;

    /// <summary>Context-only reentry must not discard still-owned physical and initialization phases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualContextReentryKeepsPhysicalAttachmentAndInitialization()
    {
        var context = new object();
        var owner = new TestDecorator { DataContext = context };
        var child = new CallbackChild();
        var armed = true;
        var initialized = new EventCount();
        child.Initialized += (_, _) => initialized.Value++;
        child.DataContextChanged += (_, _) =>
        {
            if (!armed)
            {
                return;
            }

            armed = false;
            child.DataContext = context;
        };
        owner.Child = child;
        var retained = Owns(owner, child) && ReferenceEquals(child.DataContext, context);
        await Assert.That(!armed && retained && initialized.Value == 1 && child.Attachments == 1).IsTrue();
    }

    /// <summary>The joint scope deduplicates lower base work without changing ordinary double-base semantics.</summary>
    /// <param name="joint">Whether the owner commits both logical and visual membership.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedBaseClaimsAreScopedToTheJointDispatch(bool joint)
    {
        const int Value = 17;
        var child = new ScopedBaseChild { RepeatBase = true };
        child.CoerceValue(ScopedBaseChild.ProbeProperty);
        var before = child.Coercions;
        if (joint)
        {
            var owner = new TestDecorator();
            owner.SetValue(ScopedBaseChild.ProbeProperty, Value);
            owner.Child = child;
        }
        else
        {
            var owner = new TestDecorator();
            owner.SetValue(ScopedBaseChild.ProbeProperty, Value);
            owner.AttachRaw(child);
        }

        var calls = child.Coercions - before;
        var actual = (int)child.GetValue(ScopedBaseChild.ProbeProperty)!;
        await Assert.That(actual == Value && calls == (joint ? 1 : OrdinaryRepeatedBaseCoercions)).IsTrue();
    }

    /// <summary>A delayed outer joint base call cannot suppress or replay a completed nested ordinary transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedOuterBasePreservesTheNestedOrdinaryVisualWinner()
    {
        const int FirstValue = 17;
        const int SecondValue = 42;
        var first = new TestDecorator();
        var second = new TestDecorator();
        first.SetValue(ScopedBaseChild.ProbeProperty, FirstValue);
        second.SetValue(ScopedBaseChild.ProbeProperty, SecondValue);
        var child = new ScopedBaseChild();
        first.Child = child;
        child.CoerceValue(ScopedBaseChild.ProbeProperty);
        var before = child.Coercions;
        child.BeforeBase = () => second.AttachRaw(child);
        first.Child = null;
        var calls = child.Coercions - before;
        var value = (int)child.GetValue(ScopedBaseChild.ProbeProperty)!;
        var winner = first.Child is null && first.VisualChildren.Count == 0 && first.ReadOnlyLogicalChild() is null &&
            second.Child is null && second.ReadOnlyLogicalChild() is null && child.Parent is null &&
            ReferenceEquals(child.VisualParent, second) && second.VisualChildren.Count == 1 &&
            ReferenceEquals(second.VisualChildren[0], child);
        await Assert.That(winner).IsTrue();
        await Assert.That(value).IsEqualTo(SecondValue);
        await Assert.That(calls).IsEqualTo(ExpectedOwnedPhysicalPhases);
    }

    /// <summary>Reparenting inside the protected callback fences both delayed and repeated outer base calls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BeforeBaseReparentAndRepeatedBaseKeepTheNewestJointOwner()
    {
        var observed = RunJointLifetimeScenario();
        await Assert.That(observed.Winner && observed.Coercions == ExpectedReparentCoercions && observed.BaseInvalidations == ExpectedOwnedPhysicalPhases).IsTrue();
        await Assert.That(observed.Loads == 1 && observed.UnloadsBeforeClose == 0 && observed.UnloadsAfterClose == 1 && observed.HostClosed).IsTrue();
    }

    /// <summary>Runs actual Window lifetime and callback reentry before asynchronous assertions.</summary>
    /// <returns>The immutable ownership, context and real lifecycle observations.</returns>
    private static JointObservation RunJointLifetimeScenario()
    {
        const int FirstValue = 17;
        const int SecondValue = 42;
        var first = new TestDecorator();
        var second = new TestDecorator();
        first.SetValue(ScopedBaseChild.ProbeProperty, FirstValue);
        second.SetValue(ScopedBaseChild.ProbeProperty, SecondValue);
        var child = new ScopedBaseChild { RepeatBase = true };
        child.CoerceValue(ScopedBaseChild.ProbeProperty);
        var before = child.Coercions;
        child.BeforeBase = () =>
        {
            first.Child = null;
            second.Child = child;
        };
        var root = new StackPanel();
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        var factory = new JointHostFactory();
        var previousFactory = PresentationRuntime.HostFactory;
        var window = new Window { Content = root };
        var loads = 0;
        var unloads = 0;
        child.Loaded += (_, _) => loads++;
        child.Unloaded += (_, _) => unloads++;
        PresentationRuntime.HostFactory = factory;
        JointObservation observed;
        try
        {
            window.Show();
            first.Child = child;
            window.Dispatcher.Pump();
            var calls = child.Coercions - before;
            var value = (int)child.GetValue(ScopedBaseChild.ProbeProperty)!;
            var winner = first.Child is null && Owns(second, child) && child.IsInitialized && child.IsLoaded && value == SecondValue;
            observed = new(winner, calls, child.BaseInvalidations, loads, unloads, 0, false);
        }
        finally
        {
            try
            {
                window.Close();
                window.Dispatcher.Pump();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
            }
        }

        return observed with { UnloadsAfterClose = unloads, HostClosed = factory.Host is { IsOpen: false } };
    }

    /// <summary>Captures only actual public and event observations before cleanup.</summary>
    /// <param name="Winner">Whether current ownership, initialization, loaded state and value agree.</param>
    /// <param name="Coercions">The actual inherited callbacks after setup.</param>
    /// <param name="BaseInvalidations">The real invalidation events within base calls.</param>
    /// <param name="Loads">The real Loaded events before close.</param>
    /// <param name="UnloadsBeforeClose">The real Unloaded events before close.</param>
    /// <param name="UnloadsAfterClose">The real Unloaded events after close.</param>
    /// <param name="HostClosed">Whether the actual retained host was disposed.</param>
    private readonly record struct JointObservation(bool Winner, int Coercions, int BaseInvalidations, int Loads, int UnloadsBeforeClose, int UnloadsAfterClose, bool HostClosed);

    /// <summary>Supplies only the host boundary; actual Window/dispatcher Loaded machinery remains in use.</summary>
    private sealed class JointHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the actual retained host for cleanup observation.</summary>
        internal JointHost? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Host = new();
            return Host;
        }
    }

    /// <summary>Provides a retained presentation boundary without claiming native execution.</summary>
    private sealed class JointHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show()
        {
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Counts inherited work at the actual lower base call without intercepting private implementation.</summary>
    private sealed class ScopedBaseChild : FrameworkElement
    {
        /// <summary>Identifies the materialized inherited coercion counter.</summary>
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "DecoratorRecoveryScopeValue",
            typeof(int),
            typeof(ScopedBaseChild),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Stores whether an actual base call is currently being observed.</summary>
        private bool _insideBase;

        /// <summary>Initializes a new instance of the <see cref="ScopedBaseChild"/> class.</summary>
        public ScopedBaseChild()
        {
            Invalidated += (_, _) =>
            {
                if (!_insideBase)
                {
                    return;
                }

                BaseInvalidations++;
            };
        }

        /// <summary>Gets or sets one real nested transition before the outer base call.</summary>
        internal Action? BeforeBase { get; set; }

        /// <summary>Gets or sets whether the derived callback calls its base twice.</summary>
        internal bool RepeatBase { get; set; }

        /// <summary>Gets the actual inherited coercion count.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Gets real invalidation events occurring within the protected base call.</summary>
        internal int BaseInvalidations { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            var before = BeforeBase;
            BeforeBase = null;
            before?.Invoke();
            CallBase();
            if (!RepeatBase)
            {
                return;
            }

            CallBase();
        }

        /// <summary>Observes real inherited refreshes without altering the requested value.</summary>
        /// <param name="target">The actual callback target.</param>
        /// <param name="value">The preserved value.</param>
        /// <returns>The unchanged value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            if (target is ScopedBaseChild child)
            {
                child.Coercions++;
            }

            return value;
        }

        /// <summary>Bounds observation around the real base call, including exceptional exit.</summary>
        private void CallBase()
        {
            _insideBase = true;
            try
            {
                base.OnVisualParentChanged();
            }
            finally
            {
                _insideBase = false;
            }
        }
    }
}
