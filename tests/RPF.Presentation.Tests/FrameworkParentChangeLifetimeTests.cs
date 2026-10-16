// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retained Window lifetime after genuine parent-change callback failures.</summary>
[NotInParallel]
public sealed class FrameworkParentChangeLifetimeTests
{
    /// <summary>A failing data-context callback must not abandon the real detached loaded subtree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingDataContextOnDetachStillQueuesSubtreeUnloaded()
    {
        var observed = RunScenario(reparent: false);
        await Assert.That(observed.InitiallyLoaded).IsTrue();
        await Assert.That(observed.InitiallyInheritedContext).IsTrue();
        await Assert.That(observed.OriginalFailure).IsTrue();
        await Assert.That(observed.OwnerCommitted).IsTrue();
        await Assert.That(observed.LoadedBeforePump).IsTrue();
        await Assert.That(observed.UnloadsBeforePump).IsEqualTo(0);
        await Assert.That(observed.UnloadsAfterPump).IsEqualTo(1);
        await Assert.That(observed.LeafUnloads).IsEqualTo(1);
        await Assert.That(observed.UnloadedStatesCommitted).IsTrue();
        await Assert.That(observed.FinallyUnloaded).IsTrue();
        await Assert.That(observed.HostDisposed).IsTrue();
    }

    /// <summary>Nested failing attachment must reconcile the latest parent rather than restore stale detach ancestry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantDataContextFailurePreservesLatestParentLifetime()
    {
        var observed = RunScenario(reparent: true);
        await Assert.That(observed.InitiallyLoaded).IsTrue();
        await Assert.That(observed.InitiallyInheritedContext).IsTrue();
        await Assert.That(observed.OriginalFailure).IsTrue();
        await Assert.That(observed.OwnerCommitted).IsTrue();
        await Assert.That(observed.LoadedBeforePump).IsTrue();
        await Assert.That(observed.UnloadsBeforePump).IsEqualTo(0);
        await Assert.That(observed.UnloadsAfterPump).IsEqualTo(0);
        await Assert.That(observed.LoadsAfterPump).IsEqualTo(1);
        await Assert.That(observed.FinalUnloads).IsEqualTo(1);
        await Assert.That(observed.LeafUnloads).IsEqualTo(1);
        await Assert.That(observed.UnloadedStatesCommitted).IsTrue();
        await Assert.That(observed.FinallyUnloaded).IsTrue();
        await Assert.That(observed.HostDisposed).IsTrue();
    }

    /// <summary>Runs the real owner-thread lifecycle without altering application publication or private loaded fields.</summary>
    /// <param name="reparent">Whether the failing callback performs another genuine collection attachment.</param>
    /// <returns>Only immutable observations captured before fallback cleanup.</returns>
    private static Observation RunScenario(bool reparent)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var factory = new HostFactory();
        var scenario = new Scenario();
        PresentationRuntime.HostFactory = factory;
        Observation observed;
        try
        {
            observed = scenario.Run(reparent);
        }
        finally
        {
            try
            {
                scenario.Cleanup();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
            }
        }

        return observed with { HostDisposed = factory.Host is { IsOpen: false } };
    }

    /// <summary>Stores actual immutable observations rather than predicted lifecycle storage.</summary>
    /// <param name="InitiallyLoaded">Whether Show completed the real subtree load.</param>
    /// <param name="InitiallyInheritedContext">Whether the old owner supplied a real nonnull effective context before subscription.</param>
    /// <param name="OriginalFailure">Whether the genuine callback exception retained its identity.</param>
    /// <param name="OwnerCommitted">Whether both visual and collection ownership represent the latest parent.</param>
    /// <param name="LoadedBeforePump">Whether existing deferred unload semantics were preserved.</param>
    /// <param name="UnloadsBeforePump">The actual pre-pump event count.</param>
    /// <param name="UnloadsAfterPump">The actual first-pump event count.</param>
    /// <param name="LoadsAfterPump">The actual first-pump load count.</param>
    /// <param name="FinalUnloads">The event count after the final genuine detach.</param>
    /// <param name="LeafUnloads">The actual descendant event count.</param>
    /// <param name="UnloadedStatesCommitted">Whether both subtree states were cleared before every unload callback.</param>
    /// <param name="FinallyUnloaded">Whether the actual final subtree state is unloaded.</param>
    /// <param name="HostDisposed">Whether ordinary Close released the retained host.</param>
    private readonly record struct Observation(
        bool InitiallyLoaded,
        bool InitiallyInheritedContext,
        bool OriginalFailure,
        bool OwnerCommitted,
        bool LoadedBeforePump,
        int UnloadsBeforePump,
        int UnloadsAfterPump,
        int LoadsAfterPump,
        int FinalUnloads,
        int LeafUnloads,
        bool UnloadedStatesCommitted,
        bool FinallyUnloaded,
        bool HostDisposed);

    /// <summary>Retains real controls and callback counters solely for a synchronous test scenario.</summary>
    private sealed class Scenario
    {
        /// <summary>The real effective value inherited before detachment.</summary>
        private const string LeftContext = "left owner context";

        /// <summary>The distinct effective value supplied by the nested destination.</summary>
        private const string RightContext = "right owner context";

        /// <summary>The first loaded parent.</summary>
        private readonly StackPanel _left = new();

        /// <summary>The reentrant destination parent.</summary>
        private readonly StackPanel _right = new();

        /// <summary>The loaded subtree that will detach.</summary>
        private readonly StackPanel _branch = new();

        /// <summary>The descendant whose independent unload must also occur.</summary>
        private readonly Button _leaf = new();

        /// <summary>The genuine presentation source.</summary>
        private readonly Window _window = new();

        /// <summary>The exact callback error retained through mandatory lifetime work.</summary>
        private readonly InvalidOperationException _expected = new("parent context failure");

        /// <summary>Tracks actual branch load events.</summary>
        private int _loads;

        /// <summary>Tracks actual branch unload events.</summary>
        private int _unloads;

        /// <summary>Tracks actual descendant unload events.</summary>
        private int _leafUnloads;

        /// <summary>Tracks states observed inside genuine unloaded callbacks.</summary>
        private bool _unloadedStatesCommitted = true;

        /// <summary>Tracks the requested reentry scenario.</summary>
        private bool _reparent;

        /// <summary>Prevents a recursive reparenting loop while still throwing in the nested callback.</summary>
        private bool _reentered;

        /// <summary>Runs all transitions before returning immutable observations.</summary>
        /// <param name="reparent">Whether to attach to the latest parent from inside the failing callback.</param>
        /// <returns>The real event and state observations before fallback cleanup.</returns>
        internal Observation Run(bool reparent)
        {
            _reparent = reparent;
            BuildLoadedTree();
            var initiallyLoaded = _window.IsLoaded && _branch.IsLoaded && _leaf.IsLoaded;
            var initiallyInheritedContext = Equals(_branch.DataContext, LeftContext);
            _branch.DataContextChanged += OnDataContextChanged;
            var failure = CaptureFailure(() => _ = _left.Children.Remove(_branch));
            _branch.DataContextChanged -= OnDataContextChanged;
            var ownerCommitted = IsCurrentOwner(reparent);
            var loadedBeforePump = _branch.IsLoaded && _leaf.IsLoaded;
            var unloadsBeforePump = _unloads;
            if (reparent)
            {
                _ = _right.Children.Remove(_branch);
                _ = _right.Children.Add(_branch);
            }

            _window.Dispatcher.Pump();
            var unloadsAfterPump = _unloads;
            var loadsAfterPump = _loads;
            if (reparent)
            {
                _ = _right.Children.Remove(_branch);
                _window.Dispatcher.Pump();
            }

            return new(
                initiallyLoaded,
                initiallyInheritedContext,
                ReferenceEquals(failure, _expected),
                ownerCommitted,
                loadedBeforePump,
                unloadsBeforePump,
                unloadsAfterPump,
                loadsAfterPump,
                _unloads,
                _leafUnloads,
                _unloadedStatesCommitted,
                !_branch.IsLoaded && !_leaf.IsLoaded,
                HostDisposed: false);
        }

        /// <summary>Releases the real shown source after observations and removes the throwing callback first.</summary>
        internal void Cleanup()
        {
            _branch.DataContextChanged -= OnDataContextChanged;
            _window.Close();
            _window.Dispatcher.Pump();
        }

        /// <summary>Captures only a real public operation's original thrown exception.</summary>
        /// <param name="operation">The public collection mutation.</param>
        /// <returns>The actual original exception or null.</returns>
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

        /// <summary>Reads the actual committed membership and context at the original observation point.</summary>
        /// <param name="reparent">Whether the nested destination must own the branch.</param>
        /// <returns>Whether every original owner check and the effective-context check succeeds.</returns>
        private bool IsCurrentOwner(bool reparent) =>
            _left.Children.Count == 0 && ReferenceEquals(_branch.VisualParent, reparent ? _right : null) &&
            _right.Children.Contains(_branch) == reparent && Equals(_branch.DataContext, reparent ? RightContext : null);

        /// <summary>Creates ordinary C# membership and loads through real Window.Show.</summary>
        private void BuildLoadedTree()
        {
            _left.DataContext = LeftContext;
            _right.DataContext = RightContext;
            _ = _branch.Children.Add(_leaf);
            _ = _left.Children.Add(_branch);
            var root = new StackPanel();
            _ = root.Children.Add(_left);
            _ = root.Children.Add(_right);
            _window.Content = root;
            _branch.Loaded += OnLoaded;
            _branch.Unloaded += OnUnloaded;
            _leaf.Unloaded += OnLeafUnloaded;
            _window.Show();
        }

        /// <summary>Changes genuine membership during the callback, then throws the exact original failure.</summary>
        /// <param name="sender">The actual branch.</param>
        /// <param name="args">The real data-context notification.</param>
        private void OnDataContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
        {
            if (_reparent && !_reentered)
            {
                _reentered = true;
                _ = _right.Children.Add(_branch);
            }

            throw _expected;
        }

        /// <summary>Counts actual load events.</summary>
        /// <param name="sender">The branch.</param>
        /// <param name="args">The real routed event.</param>
        private void OnLoaded(object? sender, RoutedEventArgs args) => _loads++;

        /// <summary>Counts actual unload events after both subtree states are cleared.</summary>
        /// <param name="sender">The branch.</param>
        /// <param name="args">The real routed event.</param>
        private void OnUnloaded(object? sender, RoutedEventArgs args)
        {
            _unloads++;
            _unloadedStatesCommitted &= !_branch.IsLoaded && !_leaf.IsLoaded;
        }

        /// <summary>Counts actual descendant unloads independently.</summary>
        /// <param name="sender">The leaf.</param>
        /// <param name="args">The real routed event.</param>
        private void OnLeafUnloaded(object? sender, RoutedEventArgs args)
        {
            _leafUnloads++;
            _unloadedStatesCommitted &= !_branch.IsLoaded && !_leaf.IsLoaded;
        }
    }

    /// <summary>Supplies only a retained host boundary; Window and dispatcher lifecycle remain genuine.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the actual owned host for cleanup observation.</summary>
        internal Host? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Host = new();
            return Host;
        }
    }

    /// <summary>Provides a retained deterministic presentation boundary without claiming native execution.</summary>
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
