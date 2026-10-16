// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that a rejected protected-hook call cannot queue real lifetime work on a foreign thread.</summary>
[NotInParallel]
public sealed class FrameworkParentChangeOwnerThreadTests
{
    /// <summary>The finite foreign-call completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Rejects before scheduling an unload; a later owner-thread hook completes the actual deferred cleanup.</summary>
    /// <returns>The asynchronous assertions over immutable owner-thread observations.</returns>
    [Test]
    public async Task ForeignProtectedHookCannotQueueAnUnloadBeforeRejectingAccess()
    {
        var observed = RunScenario();
        await Assert.That(observed.InitiallyLoaded).IsTrue();
        await Assert.That(observed.DetachedAndLoaded).IsTrue();
        await Assert.That(observed.OwnerErrorPreserved).IsTrue();
        await Assert.That(observed.ForeignCallbacks).IsEqualTo(0);
        await Assert.That(observed.UnloadsAfterForeignCall).IsEqualTo(0);
        await Assert.That(observed.StillLoadedAfterForeignCall).IsTrue();
        await Assert.That(observed.UnloadsAfterOwnerCall).IsEqualTo(1);
        await Assert.That(observed.UnloadDeliveredOnOwner).IsTrue();
        await Assert.That(observed.FinallyUnloaded).IsTrue();
        await Assert.That(observed.HostDisposed).IsTrue();
    }

    /// <summary>Runs all actual Window and collection transitions before asynchronous assertions can change the calling thread.</summary>
    /// <returns>The immutable public observations captured before cleanup.</returns>
    private static Observation RunScenario()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var factory = new HostFactory();
        var child = new DeferredParentElement();
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        var window = new Window { Content = panel };
        var counters = new Counters();
        child.DataContextChanged += counters.OnDataContextChanged;
        child.Unloaded += counters.OnUnloaded;
        PresentationRuntime.HostFactory = factory;
        Observation observed;
        try
        {
            window.Show();
            var initiallyLoaded = child.IsLoaded;
            child.DeferParentNotification = true;
            _ = panel.Children.Remove(child);
            var detachedAndLoaded = panel.Children.Count == 0 && child.VisualParent is null && child.IsLoaded;
            var foreignCallbacksBefore = counters.DataContextChanges;
            var rejected = RejectOnForeignThread(child);
            window.Dispatcher.Pump();
            var unloadsAfterForeignCall = counters.Unloads;
            var stillLoaded = child.IsLoaded;
            var foreignCallbacks = counters.DataContextChanges - foreignCallbacksBefore;
            child.DeferParentNotification = false;
            child.RefreshParentNotification();
            window.Dispatcher.Pump();
            observed = new(
                initiallyLoaded,
                detachedAndLoaded,
                rejected,
                foreignCallbacks,
                unloadsAfterForeignCall,
                stillLoaded,
                counters.Unloads,
                counters.UnloadDeliveredOnOwner,
                !child.IsLoaded,
                HostDisposed: false);
        }
        finally
        {
            try
            {
                child.DeferParentNotification = false;
                child.RefreshParentNotification();
                window.Close();
                window.Dispatcher.Pump();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
            }
        }

        return observed with { HostDisposed = factory.Host is { IsOpen: false } };
    }

    /// <summary>Compares the genuine dispatcher rejection with the wrapper rejection and waits for its finite completion.</summary>
    /// <param name="child">The actual owner-thread element.</param>
    /// <returns>Whether the rejected wrapper retained the same access error type and message.</returns>
    private static bool RejectOnForeignThread(DeferredParentElement child)
    {
        var rejected = false;
        var foreign = new Thread(() =>
        {
            var expected = CaptureFailure(child.VerifyAccess);
            var actual = CaptureFailure(child.RefreshParentNotification);
            rejected = expected is InvalidOperationException && actual is not null &&
                actual.GetType() == expected.GetType() && actual.Message == expected.Message;
        }) { IsBackground = true };
        foreign.Start();
        if (!foreign.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The foreign protected parent hook did not finish.");
        }

        return rejected;
    }

    /// <summary>Observes the real exception without altering protected or private lifecycle state.</summary>
    /// <param name="operation">The genuine owner-check or hook operation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Stores only observed public effects of the two real hook calls.</summary>
    /// <param name="InitiallyLoaded">Whether real Show loaded the child.</param>
    /// <param name="DetachedAndLoaded">Whether the derived owner deliberately deferred its base hook after coherent detachment.</param>
    /// <param name="OwnerErrorPreserved">Whether the foreign wrapper reports the genuine owner access error.</param>
    /// <param name="ForeignCallbacks">The data-context callback count from the rejected call.</param>
    /// <param name="UnloadsAfterForeignCall">The real unload count after pumping any improperly queued work.</param>
    /// <param name="StillLoadedAfterForeignCall">Whether the rejected call left the owner's existing loaded state unchanged.</param>
    /// <param name="UnloadsAfterOwnerCall">The real unload count after the owner completes its deferred hook.</param>
    /// <param name="UnloadDeliveredOnOwner">Whether actual Unloaded delivery stayed on the creating thread.</param>
    /// <param name="FinallyUnloaded">Whether owner completion cleared real loaded state.</param>
    /// <param name="HostDisposed">Whether cleanup disposed the real retained host boundary.</param>
    private readonly record struct Observation(
        bool InitiallyLoaded,
        bool DetachedAndLoaded,
        bool OwnerErrorPreserved,
        int ForeignCallbacks,
        int UnloadsAfterForeignCall,
        bool StillLoadedAfterForeignCall,
        int UnloadsAfterOwnerCall,
        bool UnloadDeliveredOnOwner,
        bool FinallyUnloaded,
        bool HostDisposed);

    /// <summary>Defers its normal base hook on the owner while exposing the genuine protected hook through a public wrapper.</summary>
    private sealed class DeferredParentElement : FrameworkElement
    {
        /// <summary>Gets or sets whether this test control defers its ordinary parent notification.</summary>
        public bool DeferParentNotification { get; set; }

        /// <summary>Completes the actual FrameworkElement base notification; no test state or events are synthesized.</summary>
        public void RefreshParentNotification() => base.OnVisualParentChanged();

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            if (DeferParentNotification)
            {
                return;
            }

            base.OnVisualParentChanged();
        }
    }

    /// <summary>Records genuine callback delivery and creating-thread identity.</summary>
    private sealed class Counters
    {
        /// <summary>The actual creating thread.</summary>
        private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;

        /// <summary>Gets the real data-context callback count.</summary>
        internal int DataContextChanges { get; private set; }

        /// <summary>Gets the real Unloaded count.</summary>
        internal int Unloads { get; private set; }

        /// <summary>Gets whether every actual Unloaded callback ran on the owner.</summary>
        internal bool UnloadDeliveredOnOwner { get; private set; } = true;

        /// <summary>Counts real data-context callbacks.</summary>
        /// <param name="sender">The real source.</param>
        /// <param name="args">The real event data.</param>
        internal void OnDataContextChanged(object? sender, DependencyPropertyChangedEventArgs args) => DataContextChanges++;

        /// <summary>Counts real unloads and observes actual callback thread identity.</summary>
        /// <param name="sender">The real source.</param>
        /// <param name="args">The real routed event data.</param>
        internal void OnUnloaded(object? sender, RoutedEventArgs args)
        {
            Unloads++;
            UnloadDeliveredOnOwner &= Environment.CurrentManagedThreadId == _ownerThreadId;
        }
    }

    /// <summary>Owns a retained deterministic presentation boundary without simulating element lifecycle events.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the actual host for cleanup observation.</summary>
        internal Host? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Host = new();
            return Host;
        }
    }

    /// <summary>Leaves Show and dispatcher lifecycle to the actual framework implementation.</summary>
    private sealed class Host : IWindowHost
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
}
