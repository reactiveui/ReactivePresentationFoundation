// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RPF.Framework.ParentChange.FirstError.Probe;

/// <summary>Checks distinct context and mandatory lifetime failures through genuine committed detach and owner shutdown.</summary>
internal static class Program
{
    /// <summary>The finite isolated owner-thread completion bound.</summary>
    private const int OwnerJoinSeconds = 10;

    /// <summary>Mandatory retired-owner unloading must not replace the earlier context error or abandon independent leaf delivery.</summary>
    /// <returns>Zero only when every actual requirement passes in this fresh process.</returns>
    private static int Main()
    {
        try
        {
            var owner = new Owner();
            var thread = new Thread(owner.Run) { IsBackground = true };
            thread.Start();
            if (!thread.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
            {
                throw new TimeoutException("The actual parent-change shutdown owner did not complete.");
            }

            if (owner.Failure is { } failure)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }

            var observed = owner.Observation;
            var requirements = new JsonObject
            {
                ["initiallyLoaded"] = observed.InitiallyLoaded,
                ["committedDetachAtContext"] = observed.CommittedDetachAtContext,
                ["detachedStillLoadedAfterShutdown"] = observed.DetachedStillLoadedAfterShutdown,
                ["oneContextCallback"] = observed.ContextCalls == 1,
                ["contextErrorWon"] = observed.ContextErrorWon,
                ["errorsAreDistinct"] = observed.ErrorsAreDistinct,
                ["oneBranchUnload"] = observed.BranchUnloads == 1,
                ["oneLeafUnloadDespiteBranchThrow"] = observed.LeafUnloads == 1,
                ["statesClearedBeforeCallbacks"] = observed.StatesClearedBeforeCallbacks,
                ["hostClosedBeforeCallbacks"] = observed.HostClosedBeforeCallbacks,
                ["finallyUnloaded"] = observed.FinallyUnloaded,
                ["hostDisposedOnce"] = observed.HostDisposed,
                ["shutdownFinished"] = observed.ShutdownFinished,
            };
            Emit(new JsonObject
            {
                ["scenario"] = "committed-detach-context-shutdown-distinct-unload-error",
                ["contextCallbacks"] = observed.ContextCalls,
                ["branchUnloads"] = observed.BranchUnloads,
                ["leafUnloads"] = observed.LeafUnloads,
                [nameof(requirements)] = requirements,
            });
            foreach (var requirement in requirements)
            {
                if (requirement.Value?.GetValue<bool>() != true)
                {
                    return 1;
                }
            }

            return 0;
        }
        catch (Exception exception)
        {
            EmitError(exception);
            return 1;
        }
    }

    /// <summary>Writes actual primitive observations without reflection-based JSON serialization.</summary>
    /// <param name="value">The actual scenario observations.</param>
    private static void Emit(JsonObject value)
    {
        using var stream = Console.OpenStandardOutput();
        using (var writer = new Utf8JsonWriter(stream))
        {
            value.WriteTo(writer);
        }

        stream.Write("\n"u8);
        stream.Flush();
    }

    /// <summary>Preserves a genuine setup or cleanup error through the actual standard error stream.</summary>
    /// <param name="exception">The actual caught failure.</param>
    private static void EmitError(Exception exception)
    {
        using var stream = Console.OpenStandardError();
        stream.Write(Encoding.UTF8.GetBytes(exception + Environment.NewLine));
        stream.Flush();
    }

    /// <summary>Stores observations captured before fallback cleanup, without moving owner-thread controls across threads.</summary>
    /// <param name="InitiallyLoaded">Whether real Show loaded the Window, branch and leaf.</param>
    /// <param name="CommittedDetachAtContext">Whether both memberships were removed before context notification.</param>
    /// <param name="DetachedStillLoadedAfterShutdown">Whether actual shutdown closed the source while leaving the detached subtree for mandatory reconciliation.</param>
    /// <param name="ContextCalls">The actual context callback count.</param>
    /// <param name="ContextErrorWon">Whether the public mutation retained the exact first context error.</param>
    /// <param name="ErrorsAreDistinct">Whether the context and unload errors are separate objects.</param>
    /// <param name="BranchUnloads">The actual throwing branch event count.</param>
    /// <param name="LeafUnloads">The actual independent leaf event count.</param>
    /// <param name="StatesClearedBeforeCallbacks">Whether both subtree loaded states were false inside each unload callback.</param>
    /// <param name="HostClosedBeforeCallbacks">Whether actual source/host retirement preceded both unload callbacks.</param>
    /// <param name="FinallyUnloaded">Whether source, branch and leaf were genuinely unloaded after the mutation.</param>
    /// <param name="HostDisposed">Whether the real Window disposed its deterministic host exactly once.</param>
    /// <param name="ShutdownFinished">Whether the actual owner dispatcher completed shutdown.</param>
    private readonly record struct Observation(
        bool InitiallyLoaded,
        bool CommittedDetachAtContext,
        bool DetachedStillLoadedAfterShutdown,
        int ContextCalls,
        bool ContextErrorWon,
        bool ErrorsAreDistinct,
        int BranchUnloads,
        int LeafUnloads,
        bool StatesClearedBeforeCallbacks,
        bool HostClosedBeforeCallbacks,
        bool FinallyUnloaded,
        bool HostDisposed,
        bool ShutdownFinished);

    /// <summary>Transfers only completed observations or genuine setup/cleanup failure after a real finite Join.</summary>
    private sealed class Owner
    {
        /// <summary>Gets the immutable completed scenario observations.</summary>
        internal Observation Observation { get; private set; }

        /// <summary>Gets any actual owner-thread setup or cleanup failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>Constructs all controls and retires their dispatcher on the fresh actual owner thread.</summary>
        internal void Run()
        {
            try
            {
                Observation = new Scenario().Run();
            }
            catch (Exception exception)
            {
                Failure = exception;
            }
        }
    }

    /// <summary>Retains real tree membership and distinct callback errors only for one synchronous isolated scenario.</summary>
    private sealed class Scenario
    {
        /// <summary>The actual parent retained in the shown source.</summary>
        private readonly StackPanel _parent = new();

        /// <summary>The genuinely loaded branch whose committed detach loses source ancestry.</summary>
        private readonly StackPanel _branch = new();

        /// <summary>The independently notified loaded descendant.</summary>
        private readonly Button _leaf = new();

        /// <summary>The genuine presentation source and owner-dispatcher shutdown registration.</summary>
        private readonly Window _window = new();

        /// <summary>The exact first error thrown after context-triggered owner shutdown.</summary>
        private readonly InvalidOperationException _contextError = new("original detached context failure");

        /// <summary>The distinct later error thrown by actual mandatory branch unloading.</summary>
        private readonly InvalidOperationException _unloadError = new("later mandatory unload failure");

        /// <summary>The actual deterministic host supplied through the public presentation seam.</summary>
        private readonly HostFactory _factory = new();

        /// <summary>Counts genuine context notifications.</summary>
        private int _contextCalls;

        /// <summary>Counts genuine throwing branch unload callbacks.</summary>
        private int _branchUnloads;

        /// <summary>Counts independent actual leaf unload callbacks after the branch error.</summary>
        private int _leafUnloads;

        /// <summary>Records actual ownership and loaded state at the start of context notification.</summary>
        private bool _committedDetachAtContext;

        /// <summary>Records the detached still-loaded subtree after real source shutdown but before the original error.</summary>
        private bool _detachedStillLoadedAfterShutdown;

        /// <summary>Records states observed inside each genuine unload callback.</summary>
        private bool _statesClearedBeforeCallbacks = true;

        /// <summary>Records source and host retirement observed inside each genuine unload callback.</summary>
        private bool _hostClosedBeforeCallbacks = true;

        /// <summary>Observes genuine detach, context retirement, and competing mandatory callback errors before cleanup.</summary>
        /// <returns>Immutable actual observations from the retired owner.</returns>
        internal Observation Run()
        {
            var previousFactory = PresentationRuntime.HostFactory;
            PresentationRuntime.HostFactory = _factory;
            try
            {
                _parent.DataContext = new object();
                _ = _branch.Children.Add(_leaf);
                _ = _parent.Children.Add(_branch);
                _window.Content = _parent;
                _window.Show();
                var initiallyLoaded = _window.IsLoaded && _branch.IsLoaded && _leaf.IsLoaded;
                _branch.DataContextChanged += OnContextChanged;
                _branch.Unloaded += OnBranchUnloaded;
                _leaf.Unloaded += OnLeafUnloaded;
                var failure = CaptureFailure(() => _ = _parent.Children.Remove(_branch));
                return new(
                    initiallyLoaded,
                    _committedDetachAtContext,
                    _detachedStillLoadedAfterShutdown,
                    _contextCalls,
                    ReferenceEquals(failure, _contextError),
                    !ReferenceEquals(_contextError, _unloadError),
                    _branchUnloads,
                    _leafUnloads,
                    _statesClearedBeforeCallbacks,
                    _hostClosedBeforeCallbacks,
                    !_window.IsLoaded && !_branch.IsLoaded && !_leaf.IsLoaded,
                    _factory.Host is { IsOpen: false, Disposals: 1 },
                    _window.Dispatcher.HasShutdownFinished);
            }
            finally
            {
                try
                {
                    _branch.DataContextChanged -= OnContextChanged;
                    _branch.Unloaded -= OnBranchUnloaded;
                    _leaf.Unloaded -= OnLeafUnloaded;
                    _window.Close();
                }
                finally
                {
                    try
                    {
                        _window.Dispatcher.InvokeShutdown();
                    }
                    finally
                    {
                        PresentationRuntime.HostFactory = previousFactory;
                    }
                }
            }
        }

        /// <summary>Captures only the original error actually propagated by the public committed mutation.</summary>
        /// <param name="operation">The real child collection mutation.</param>
        /// <returns>The genuine thrown exception, or null.</returns>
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

        /// <summary>Retires the actual owner while this detached subtree has no queued unload, then throws the first error.</summary>
        /// <param name="sender">The genuinely detached branch.</param>
        /// <param name="args">The actual context notification.</param>
        private void OnContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
        {
            _contextCalls++;
            _committedDetachAtContext = IsCommittedDetachedLoadedSubtree();
            _window.Dispatcher.InvokeShutdown();
            _detachedStillLoadedAfterShutdown = IsRetiredSourceWithDetachedLoadedSubtree();
            throw _contextError;
        }

        /// <summary>Observes genuine committed detach membership and existing loaded state before owner retirement.</summary>
        /// <returns>Whether both memberships are removed while the actual subtree remains loaded.</returns>
        private bool IsCommittedDetachedLoadedSubtree() => _branch.VisualParent is null && _parent.Children.Count == 0 && _parent.VisualChildren.Count == 0 &&
            _branch.IsLoaded && _leaf.IsLoaded;

        /// <summary>Observes source/host retirement without manufacturing the pending detached subtree transition.</summary>
        /// <returns>Whether shutdown finished before either actual detached subtree unload event.</returns>
        private bool IsRetiredSourceWithDetachedLoadedSubtree() => _window.Dispatcher.HasShutdownFinished && !_window.IsLoaded && !_window.IsVisible &&
            _window.NativeHost is null && _factory.Host is { IsOpen: false, Disposals: 1 } && _branch.IsLoaded && _leaf.IsLoaded &&
            _branchUnloads == 0 && _leafUnloads == 0;

        /// <summary>Throws the distinct later error from an actual branch event after all mandatory states commit.</summary>
        /// <param name="sender">The actual unloaded branch.</param>
        /// <param name="args">The actual independent unload event.</param>
        private void OnBranchUnloaded(object? sender, RoutedEventArgs args)
        {
            _branchUnloads++;
            ObserveUnloadedState();
            throw _unloadError;
        }

        /// <summary>Observes actual independent descendant delivery despite the preceding branch callback failure.</summary>
        /// <param name="sender">The actual unloaded leaf.</param>
        /// <param name="args">The actual independent unload event.</param>
        private void OnLeafUnloaded(object? sender, RoutedEventArgs args)
        {
            _leafUnloads++;
            ObserveUnloadedState();
        }

        /// <summary>Reads only genuine public state inside each actual unload callback.</summary>
        private void ObserveUnloadedState()
        {
            _statesClearedBeforeCallbacks &= !_branch.IsLoaded && !_leaf.IsLoaded;
            _hostClosedBeforeCallbacks &= !_window.IsLoaded && !_window.IsVisible && _window.NativeHost is null &&
                _factory.Host is { IsOpen: false, Disposals: 1 };
        }
    }

    /// <summary>Supplies the real Window host boundary without altering application publication or lifecycle flags.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the actual host returned to the Window.</summary>
        internal Host? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Host = new();
            return Host;
        }
    }

    /// <summary>Retains deterministic genuine host ownership without claiming native desktop execution.</summary>
    private sealed class Host : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the actual Window disposal count.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            IsOpen = false;
            Disposals++;
        }
    }
}
