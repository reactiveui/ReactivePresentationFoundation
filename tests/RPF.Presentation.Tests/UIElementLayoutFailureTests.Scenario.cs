// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Owns bounded native exception/recovery scenarios without swallowing unexpected errors.</summary>
public sealed partial class UIElementLayoutFailureTests
{
    /// <summary>Owns one previously accepted layout tree and an identifiable application exception.</summary>
    /// <param name="phase">The phase selected to fail.</param>
    private sealed class Scenario(string phase)
    {
        /// <summary>The accepted finite measurement constraint.</summary>
        private static readonly Size Constraint = new(100, 80);

        /// <summary>The corresponding accepted root slot.</summary>
        private static readonly Rect Slot = new(default(Point), Constraint);

        /// <summary>The counted application callback owner.</summary>
        private readonly Leaf _leaf = new();

        /// <summary>The complete callback-visible state sequence.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The live parent that must also be invalidated for queue-owned recovery.</summary>
        private Border? _root;

        /// <summary>Gets the native state without depending on framework-specific geometry exception rollback.</summary>
        private string State => $"root:{_root!.IsMeasureValid}/{_root.IsArrangeValid} leaf:{_leaf.Measures}/{_leaf.Arranges}:{_leaf.IsMeasureValid}/{_leaf.IsArrangeValid}";

        /// <summary>Gets the compact dispatcher ordering state from the native oracle.</summary>
        private string IdleState => $"{_leaf.Measures}/{_leaf.Arranges}:{_root!.IsMeasureValid}/{_root.IsArrangeValid}:{_leaf.IsMeasureValid}/{_leaf.IsArrangeValid}";

        /// <summary>Records one failure, a queue retry, a cached retry and explicit recovery.</summary>
        /// <param name="initial">Whether the first layout is intentionally failed.</param>
        /// <returns>The full accepted-callback trace.</returns>
        internal string Run(bool initial)
        {
            Prepare(initial);
            _trace.Add($"ready={State}");
            Invalidate();
            try
            {
                Attempt(initial);
                _trace.Add("attempt:ok");
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, _leaf.Failure))
            {
                _trace.Add($"attempt:{exception.GetType().Name}");
            }

            _trace.Add($"failed={State}");
            _leaf.Phase = string.Empty;
            _root!.UpdateLayout();
            _trace.Add($"updated={State}");
            _root.UpdateLayout();
            _trace.Add($"again={State}");
            _root.Measure(Constraint);
            _root.Arrange(Slot);
            _trace.Add($"explicit={State}");
            return string.Join('\n', _trace);
        }

        /// <summary>Bounds repeated failure by correcting the cause at the first dispatcher exception.</summary>
        /// <returns>The retained render retry, idle marker and final settled observation.</returns>
        internal string RunIdle()
        {
            Prepare(false);
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            dispatcher.UnhandledException += HandleFailure;
            try
            {
                Invalidate();
                CaptureFirstFailure();
                _ = dispatcher.BeginInvoke(() => _trace.Add($"context:{IdleState}"), DispatcherPriority.ContextIdle);
                _ = dispatcher.BeginInvoke(
                    () =>
                    {
                        _trace.Add($"stop:{IdleState}");
                        frame.Continue = false;
                    },
                    DispatcherPriority.SystemIdle);
                Dispatcher.PushFrame(frame);
                _trace.Add($"after:{IdleState}");
                return string.Join('\n', _trace);
            }
            finally
            {
                dispatcher.UnhandledException -= HandleFailure;
            }
        }

        /// <summary>Accepts initial layout before arming the selected application callback.</summary>
        /// <param name="initial">Whether accepted initial layout must be omitted.</param>
        private void Prepare(bool initial)
        {
            _root = new() { Child = _leaf };
            if (!initial)
            {
                Attempt(true);
            }

            _leaf.Phase = phase;
        }

        /// <summary>Requests only the selected ordinary public invalidation.</summary>
        private void Invalidate()
        {
            if (phase == "measure")
            {
                _leaf.InvalidateMeasure();
            }
            else
            {
                _leaf.InvalidateArrange();
            }
        }

        /// <summary>Executes explicit initial layout or an ordinary dispatcher-wide queue drain.</summary>
        /// <param name="initial">Whether this attempt owns the first explicit constraints and slot.</param>
        private void Attempt(bool initial)
        {
            if (!initial)
            {
                _root!.UpdateLayout();
                return;
            }

            _root!.Measure(Constraint);
            _root.Arrange(Slot);
        }

        /// <summary>Records the original synchronous exception while preserving its exact application identity.</summary>
        private void CaptureFirstFailure()
        {
            try
            {
                _root!.UpdateLayout();
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, _leaf.Failure))
            {
                _trace.Add($"caught:{exception.GetType().Name}:{IdleState}");
            }
        }

        /// <summary>Records and handles only the deliberately injected exception, then removes its cause.</summary>
        /// <param name="sender">The native dispatcher.</param>
        /// <param name="args">The original application callback exception.</param>
        private void HandleFailure(object sender, DispatcherUnhandledExceptionEventArgs args)
        {
            if (!ReferenceEquals(args.Exception, _leaf.Failure))
            {
                return;
            }

            _trace.Add($"unhandled:{args.Exception.GetType().Name}:{IdleState}");
            _leaf.Phase = string.Empty;
            args.Handled = true;
        }
    }

    /// <summary>Counts callbacks and throws the same identifiable application exception until corrected.</summary>
    private sealed class Leaf : FrameworkElement
    {
        /// <summary>The unchanged desired extent.</summary>
        private static readonly Size NaturalSize = new(20, 10);

        /// <summary>Gets the application exception whose identity must survive framework recovery.</summary>
        internal InvalidOperationException Failure { get; } = new("Injected layout failure.");

        /// <summary>Gets or sets the selected failing callback.</summary>
        internal string Phase { get; set; } = string.Empty;

        /// <summary>Gets actual measurement callbacks, including failed attempts.</summary>
        internal int Measures { get; private set; }

        /// <summary>Gets actual arrangement callbacks, including failed attempts.</summary>
        internal int Arranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            if (Phase == "measure")
            {
                throw Failure;
            }

            return NaturalSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            if (Phase == "arrange")
            {
                throw Failure;
            }

            return finalSize;
        }
    }
}
