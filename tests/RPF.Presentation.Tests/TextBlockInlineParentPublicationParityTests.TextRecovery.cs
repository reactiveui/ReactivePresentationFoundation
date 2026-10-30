// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows.Controls;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks content edits after an interrupted inline attachment.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Gets native pending-inline content edit cases.</summary>
    /// <returns>The inline kind, operation, and expected transcript.</returns>
    public static IEnumerable<(bool Span, string Action, string Expected)> TextRecoveryCases()
    {
        yield return (false, "set", RecoveryRunSet);
        yield return (false, "empty", RecoveryRunEmpty);
        yield return (false, "insert", RecoveryRunInsert);
        yield return (true, "set", RecoverySpanSet);
        yield return (true, "empty", RecoverySpanEmpty);
        yield return (true, "insert", RecoverySpanInsert);
        yield return (true, "spanadd", RecoverySpanAdd);
    }

    /// <summary>Publishes edits to a physically hosted inline whose logical parent is still unset.</summary>
    /// <param name="span">Whether the run is a child of an interrupted Span.</param>
    /// <param name="action">The subsequent content edit.</param>
    /// <param name="expected">The native WPF transcript.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(TextRecoveryCases))]
    public async Task PendingInlineTextEditsMatchNative(bool span, string action, string expected)
    {
        var actual = await OnSta(() => new TextRecoveryObservation(span).Capture(action));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Records content edits after the initial host callback fails.</summary>
    private sealed class TextRecoveryObservation
    {
        /// <summary>The inline host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The edited run.</summary>
        private readonly Run _run = new("S");

        /// <summary>The run or its wrapping Span.</summary>
        private readonly Inline _item;

        /// <summary>The host boundary used to measure offsets.</summary>
        private readonly TextPointer _root;

        /// <summary>The exact host callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial host callback");

        /// <summary>The observed transcript.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The live range created after attachment fails.</summary>
        private TextRange? _range;

        /// <summary>The range start captured before the edit.</summary>
        private TextPointer? _savedStart;

        /// <summary>The range end captured before the edit.</summary>
        private TextPointer? _savedEnd;

        /// <summary>The number of callback events.</summary>
        private int _events;

        /// <summary>Whether the initial host callback is still pending.</summary>
        private bool _firstHost = true;

        /// <summary>Initializes a new instance of the <see cref="TextRecoveryObservation"/> class.</summary>
        /// <param name="span">Whether the run belongs to a wrapping Span.</param>
        internal TextRecoveryObservation(bool span)
        {
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = span ? new Span(_run) : _run;
            _root = _host.ContentStart;
        }

        /// <summary>Captures interruption and the later content edit.</summary>
        /// <param name="action">The subsequent content edit.</param>
        /// <returns>The callback transcript.</returns>
        internal string Capture(string action)
        {
            var hostProperty = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            var runProperty = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
            EventHandler hostHandler = (_, _) => HostChanged();
            EventHandler runHandler = (_, _) => Changed("run");
            EventHandler rangeHandler = (_, _) => Changed("range");
            hostProperty.AddValueChanged(_host, hostHandler);
            runProperty.AddValueChanged(_run, runHandler);
            try
            {
                _trace.Add($"before: {State()}");
                Attach();
                _range = new(_item.ContentStart, _item.ContentEnd);
                _savedStart = _range.Start;
                _savedEnd = _range.End;
                _range.Changed += rangeHandler;
                _trace.Add($"after-failure: {State()}");
                Edit(action);
                _range.Changed -= rangeHandler;
            }
            finally
            {
                hostProperty.RemoveValueChanged(_host, hostHandler);
                runProperty.RemoveValueChanged(_run, runHandler);
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Attempts attachment and records its expected callback failure.</summary>
        private void Attach()
        {
            try
            {
                _host.Inlines.Add(_item);
                _trace.Add("unexpected-add-return");
            }
            catch (Exception error)
            {
                _trace.Add($"caught={error.GetType().Name}/{ReferenceEquals(error, _failure)}");
            }
        }

        /// <summary>Runs a content edit against the still-hosted inline.</summary>
        /// <param name="action">The requested edit.</param>
        private void Edit(string action)
        {
            _trace.Add($"post-enter {action}");
            try
            {
                Action edit = action switch
                {
                    "set" => () => _run.Text = "Q",
                    "empty" => () => _run.Text = string.Empty,
                    "insert" => () => _run.ContentStart.InsertTextInRun("Q"),
                    "spanadd" => () => ((Span)_item).Inlines.Add(new Run("T")),
                    _ => throw new ArgumentException("Unknown recovery edit.", nameof(action)),
                };
                edit();
                _trace.Add("post-returned");
            }
            catch (Exception error)
            {
                _trace.Add($"post-caught={error.GetType().Name}");
            }

            _trace.Add($"post-after: {State()}");
        }

        /// <summary>Records host changes and throws only for initial attachment.</summary>
        private void HostChanged()
        {
            Changed("host");
            if (!_firstHost)
            {
                return;
            }

            _firstHost = false;
            throw _failure;
        }

        /// <summary>Records a callback with its current graph and range state.</summary>
        /// <param name="source">The callback source.</param>
        private void Changed(string source)
        {
            _events++;
            _trace.Add($"{_events} {source}: {State()}");
        }

        /// <summary>Describes the current public ownership and range state.</summary>
        /// <returns>The observed state.</returns>
        private string State()
        {
            var itemParent = ReferenceEquals(_item.Parent, _host) ? "host" : _item.Parent?.GetType().Name ?? "null";
            var runParent = RunParent();
            return $"host=[{_host.Text}] itemParent={itemParent} contains={_host.Inlines.Contains(_item)} " +
                $"count={_host.Inlines.Count} run=[{_run.Text}] runParent={runParent} range={RangeState()}";
        }

        /// <summary>Describes the run's public parent.</summary>
        /// <returns>The parent label.</returns>
        private string RunParent()
        {
            if (ReferenceEquals(_run.Parent, _item))
            {
                return "item";
            }

            return ReferenceEquals(_run.Parent, _host) ? "host" : _run.Parent?.GetType().Name ?? "null";
        }

        /// <summary>Describes live endpoints and saved endpoint identity.</summary>
        /// <returns>The range state or unset marker.</returns>
        private string RangeState() => _range is null
            ? "unset"
            : $"[{_range.Text}]/{_root.GetOffsetToPosition(_range.Start)}/{_root.GetOffsetToPosition(_range.End)} " +
              $"saved={_root.GetOffsetToPosition(_savedStart!)}/{_root.GetOffsetToPosition(_savedEnd!)} " +
              $"identity={ReferenceEquals(_savedStart, _range.Start)}/{ReferenceEquals(_savedEnd, _range.End)}";
    }
}
