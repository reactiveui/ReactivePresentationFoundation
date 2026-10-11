// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrameworkParentChangeVisualSample;

/// <summary>Owns two ordinary C# loaded branches and displays their actual lifetime observations.</summary>
internal sealed class SampleScene : IDisposable
{
    /// <summary>The detached failure case.</summary>
    private readonly Scenario _detach = new("detach", reparent: false);

    /// <summary>The latest-parent nested failure case.</summary>
    private readonly Scenario _reentry = new("reentry", reparent: true);

    /// <summary>The readable, retained observation rows.</summary>
    private readonly StackPanel _rows = new();

    /// <summary>Cancels pending observation work when the owned window closes.</summary>
    private readonly CancellationTokenSource _closed = new();

    /// <summary>Whether the window has released its observation resources.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SampleScene"/> class.</summary>
    internal SampleScene()
    {
        Window = new() { Title = "Parent-change lifecycle", Width = 1040, Height = 520, Background = Brushes.White, Tag = this };
        _detach.Build();
        _reentry.Build();
        var root = new StackPanel();
        var run = new Button { Content = "Run parent-change observation", Margin = new Thickness(0, 0, 0, 8) };
        run.Click += async (_, _) =>
        {
            run.IsEnabled = false;
            try
            {
                Results = await ObserveAsync(_closed.Token);
            }
            catch (OperationCanceledException) when (_disposed)
            {
            }
            catch (Exception error)
            {
                Row($"Observation failed: {error.Message}");
            }
            finally
            {
                PrepareCleanup();
                Completed = true;
            }
        };
        Window.Closed += (_, _) => Dispose();
        _ = root.Children.Add(run);
        _ = root.Children.Add(_rows);
        _ = root.Children.Add(_detach.Left);
        _ = root.Children.Add(_detach.Right);
        _ = root.Children.Add(_reentry.Left);
        _ = root.Children.Add(_reentry.Right);
        Window.Content = new ScrollViewer { Content = new Border { Padding = new(18), Child = root }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Row("Parent-change lifecycle observation", 22);
        Row("Two genuine collection removals fail in DataContextChanged; observations precede cleanup.");
    }

    /// <summary>Gets the actual native presentation source.</summary>
    internal Window Window { get; }

    /// <summary>Gets whether the observation finished or was cancelled.</summary>
    internal bool Completed { get; private set; }

    /// <summary>Gets the recorded results when the observation completed.</summary>
    internal Observation[]? Results { get; private set; }

    /// <summary>Cancels observation work and detaches any active failure callbacks.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _closed.Cancel();
        _closed.Dispose();
        PrepareCleanup();
    }

    /// <summary>Runs both cases once and freezes their results before close or fallback cleanup.</summary>
    /// <returns>The independently recorded observations.</returns>
    internal async Task<Observation[]> ObserveAsync(CancellationToken cancellationToken)
    {
        var results = new[] { await _detach.RunAsync(Window, cancellationToken), await _reentry.RunAsync(Window, cancellationToken) };
        Row(results.All(static item => item.Passed) ? "PASS: expected lifecycle observations" : "DIFFERS: inspect the observed lifecycle values", 21);
        foreach (var item in results)
        {
            Row($"{item.Name}: exact exception retained={item.OriginalFailure}; latest owner committed={item.OwnerCommitted}");
            Row($"  before dispatcher wait: branch/leaf loaded={item.BeforePump.BranchLoaded}/{item.BeforePump.LeafLoaded}; unloads={item.BeforePump.Unloads} (expected 0)");
            Row($"  after dispatcher wait: unloads={item.AfterPump.Unloads} (expected {(item.Reparent ? 0 : 1)}); loads={item.AfterPump.Loads} (expected 1)");
            Row($"  final: branch/leaf loaded={item.Final.BranchLoaded}/{item.Final.LeafLoaded}; unloads={item.Final.Unloads}/{item.Final.LeafUnloads} (expected 1/1)");
            foreach (var observation in item.Events)
            {
                Row($"  {observation.Event} [{observation.Phase}]: parent={observation.Parent}; loaded={observation.State.BranchLoaded}/{observation.State.LeafLoaded}; thread={observation.State.ThreadId}");
            }
        }

        Row($"Owner thread={Environment.CurrentManagedThreadId}; results are observations, not a claim of WPF parity.");
        return results;
    }

    /// <summary>Removes throwing callbacks before ordinary application cleanup can run.</summary>
    internal void PrepareCleanup()
    {
        _detach.PrepareCleanup();
        _reentry.PrepareCleanup();
    }

    /// <summary>Appends a visible fixed observation row.</summary>
    /// <param name="text">The actual displayed text.</param>
    /// <param name="size">The readable font size.</param>
    private void Row(string text, double size = 16) => _rows.Children.Add(new TextBlock { Text = text, FontSize = size, Foreground = Brushes.Black });

    /// <summary>Immutable actual state/counters at one owner-thread boundary.</summary>
    /// <param name="BranchLoaded">The actual branch state.</param>
    /// <param name="LeafLoaded">The actual descendant state.</param>
    /// <param name="Loads">The branch load count.</param>
    /// <param name="Unloads">The branch unload count.</param>
    /// <param name="LeafUnloads">The descendant unload count.</param>
    /// <param name="ThreadId">The observing thread.</param>
    internal readonly record struct State(bool BranchLoaded, bool LeafLoaded, int Loads, int Unloads, int LeafUnloads, int ThreadId);

    /// <summary>Immutable values read during a real event callback.</summary>
    /// <param name="Event">The actual callback name.</param>
    /// <param name="Phase">The public-operation phase.</param>
    /// <param name="Parent">The actual retained visual owner.</param>
    /// <param name="State">The state and counters inside the callback.</param>
    internal readonly record struct EventObservation(string Event, string Phase, string Parent, State State);

    /// <summary>Immutable case evidence frozen before cleanup, with independent repaired expectations.</summary>
    /// <param name="Name">The case name.</param>
    /// <param name="Reparent">Whether the callback reentered with another parent.</param>
    /// <param name="OwnerThread">The thread that owns the objects.</param>
    /// <param name="InitiallyLoaded">The real initial loaded state.</param>
    /// <param name="OriginalFailure">Whether the original exception identity survived.</param>
    /// <param name="OwnerCommitted">Whether actual collection and visual ownership agree.</param>
    /// <param name="BeforePump">The deferred state before pumping.</param>
    /// <param name="AfterPump">The first-pump state.</param>
    /// <param name="Final">The final genuine detach state.</param>
    /// <param name="Events">The frozen actual callback transcript.</param>
    internal sealed record Observation(string Name, bool Reparent, int OwnerThread, bool InitiallyLoaded, bool OriginalFailure,
        bool OwnerCommitted, State BeforePump, State AfterPump, State Final, ReadOnlyCollection<EventObservation> Events)
    {
        /// <summary>Gets whether independent expectations match every retained observation.</summary>
        public bool Passed => InitiallyLoaded && OriginalFailure && OwnerCommitted && BeforePump.BranchLoaded && BeforePump.LeafLoaded &&
            BeforePump.Unloads == 0 && AfterPump.Unloads == (Reparent ? 0 : 1) && AfterPump.Loads == 1 &&
            AfterPump.BranchLoaded == Reparent && AfterPump.LeafLoaded == Reparent && !Final.BranchLoaded && !Final.LeafLoaded &&
            Final.Unloads == 1 && Final.LeafUnloads == 1 && Events.All(item => item.State.ThreadId == OwnerThread &&
                (!item.Event.EndsWith("Unloaded", StringComparison.Ordinal) || !item.State.BranchLoaded && !item.State.LeafLoaded));
    }

    /// <summary>Retains a real subtree and records values without reading private lifecycle storage.</summary>
    private sealed class Scenario
    {
        /// <summary>The retained case name.</summary>
        private readonly string _name;

        /// <summary>The requested genuine reentry behavior.</summary>
        private readonly bool _reparent;

        /// <summary>The independently expected callback exception.</summary>
        private readonly InvalidOperationException _expected = new("parent context failure");

        /// <summary>The actual loaded branch.</summary>
        private readonly StackPanel _branch = new();

        /// <summary>The independently observed descendant.</summary>
        private readonly Button _leaf;

        /// <summary>The mutable transcript before its immutable copy is made.</summary>
        private readonly List<EventObservation> _events = [];

        /// <summary>The genuine load count.</summary>
        private int _loads;

        /// <summary>The genuine branch unload count.</summary>
        private int _unloads;

        /// <summary>The genuine descendant unload count.</summary>
        private int _leafUnloads;

        /// <summary>Prevents recursive reentry while retaining nested failure.</summary>
        private bool _reentered;

        /// <summary>Names the current public operation.</summary>
        private string _phase = "initial construction/load";

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="name">The case name.</param>
        /// <param name="reparent">Whether to reenter a genuine collection add.</param>
        internal Scenario(string name, bool reparent)
        {
            _name = name;
            _reparent = reparent;
            _leaf = new() { Content = name + " loaded native branch" };
        }

        /// <summary>Gets the original real parent, constructing the retained branch once.</summary>
        internal StackPanel Left { get; } = new();

        /// <summary>Gets the genuine reentry destination.</summary>
        internal StackPanel Right { get; } = new();

        /// <summary>Constructs the real branch before its presentation source is shown.</summary>
        internal void Build()
        {
            Left.DataContext = new object();
            _ = _branch.Children.Add(_leaf);
            _ = Left.Children.Add(_branch);
            _branch.Loaded += (_, _) => { _loads++; Record("branch.Loaded"); };
            _branch.Unloaded += (_, _) => { _unloads++; Record("branch.Unloaded"); };
            _leaf.Unloaded += (_, _) => { _leafUnloads++; Record("leaf.Unloaded"); };
        }

        /// <summary>Runs the failure and cancellation boundaries before freezing all observation values.</summary>
        /// <param name="window">The actual shown source.</param>
        /// <returns>The actual independent case observation.</returns>
        internal async Task<Observation> RunAsync(Window window, CancellationToken cancellationToken)
        {
            var ownerThread = Environment.CurrentManagedThreadId;
            var initiallyLoaded = window.IsLoaded && _branch.IsLoaded && _leaf.IsLoaded && _loads == 1;
            _branch.DataContextChanged += OnDataContextChanged;
            Exception? failure = null;
            _phase = "throwing detach/reentry";
            try
            {
                Left.Children.Remove(_branch);
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            PrepareCleanup();
            var ownerCommitted = Left.Children.Count == 0 && ReferenceEquals(VisualTreeHelper.GetParent(_branch), _reparent ? Right : null) &&
                Right.Children.Contains(_branch) == _reparent;
            var before = Snapshot();
            _phase = "latest-parent remove/add then first pump";
            if (_reparent)
            {
                Right.Children.Remove(_branch);
                _ = Right.Children.Add(_branch);
            }

            await WaitForUnloadedAsync(!_reparent, cancellationToken);
            var after = Snapshot();
            _phase = "final ordinary detach/pump";
            if (_reparent)
            {
                Right.Children.Remove(_branch);
                await WaitForUnloadedAsync(true, cancellationToken);
            }

            return new(_name, _reparent, ownerThread, initiallyLoaded, ReferenceEquals(failure, _expected), ownerCommitted,
                before, after, Snapshot(), new List<EventObservation>(_events).AsReadOnly());
        }

        /// <summary>Allows deferred lifecycle work to run, with a bounded wait for an expected unload.</summary>
        /// <param name="expectUnload">Whether the branch should unload.</param>
        /// <param name="cancellationToken">Cancellation when the window closes.</param>
        /// <returns>A task representing the dispatcher wait.</returns>
        private async Task WaitForUnloadedAsync(bool expectUnload, CancellationToken cancellationToken)
        {
            for (var attempt = 0; attempt < 100; attempt++)
            {
                await Task.Delay(20, cancellationToken);
                if (expectUnload && _unloads > 0) return;
                if (!expectUnload && attempt >= 4) return;
            }
        }

        /// <summary>Removes the expected failing callback without changing branch ownership or loaded state.</summary>
        internal void PrepareCleanup() => _branch.DataContextChanged -= OnDataContextChanged;

        /// <summary>Records genuine nested membership and throws the same retained error.</summary>
        /// <param name="sender">The actual event source.</param>
        /// <param name="args">The actual notification.</param>
        private void OnDataContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
        {
            Record("branch.DataContextChanged");
            if (_reparent && !_reentered)
            {
                _reentered = true;
                _ = Right.Children.Add(_branch);
            }

            throw _expected;
        }

        /// <summary>Reads only actual public state and event counters.</summary>
        /// <returns>The immutable values at this boundary.</returns>
        private State Snapshot() => new(_branch.IsLoaded, _leaf.IsLoaded, _loads, _unloads, _leafUnloads, Environment.CurrentManagedThreadId);

        /// <summary>Records values at the event boundary rather than after cleanup.</summary>
        /// <param name="callback">The actual callback name.</param>
        private void Record(string callback) => _events.Add(new(callback, _phase,
            ReferenceEquals(VisualTreeHelper.GetParent(_branch), Left) ? "left" : ReferenceEquals(VisualTreeHelper.GetParent(_branch), Right) ? "right" :
            VisualTreeHelper.GetParent(_branch) is null ? "none" : "other", Snapshot()));
    }
}
