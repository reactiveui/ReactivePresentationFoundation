// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Captures inline publication against native WPF.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Runs a single attachment observation.</summary>
    /// <param name="kind">The inserted inline kind.</param>
    /// <param name="action">The callback action.</param>
    /// <param name="measured">Whether layout activates publication.</param>
    /// <param name="recovery">The optional subsequent collection operation.</param>
    /// <returns>The observed transcript.</returns>
    private static string Capture(string kind, string action, bool measured, string? recovery = null) =>
        new Observation(kind, measured).Capture(action, recovery);

    /// <summary>Owns one native-compatible callback observation.</summary>
    private sealed class Observation
    {
        /// <summary>The original inline host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternative host used for recovery.</summary>
        private readonly TextBlock _other = new();

        /// <summary>The inline being inserted.</summary>
        private readonly Inline _item;

        /// <summary>The populated Span's child, when present.</summary>
        private readonly Run? _child;

        /// <summary>The initial host content boundary.</summary>
        private readonly TextPointer _root;

        /// <summary>The exact callback exception.</summary>
        private readonly InvalidOperationException _failure = new("probe host callback");

        /// <summary>The callback and recovery transcript.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The selected callback action.</summary>
        private string _action = string.Empty;

        /// <summary>The number of observed host callbacks.</summary>
        private int _events;

        /// <summary>Whether the selected callback action has run.</summary>
        private bool _handled;

        /// <summary>Initializes a new instance of the <see cref="Observation"/> class.</summary>
        /// <param name="kind">The inserted inline kind.</param>
        /// <param name="measured">Whether layout activates text publication.</param>
        internal Observation(string kind, bool measured)
        {
            if (measured)
            {
                _host.Measure(new(LayoutExtent, LayoutExtent));
                _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            }

            if (kind == TextSpan)
            {
                _child = new("S");
            }

            _item = kind switch
            {
                EmptyRun => new Run(),
                TextRun => new Run("S"),
                EmptySpan => new Span(),
                TextSpan => new Span(_child!),
                _ => throw new ArgumentException(UnknownInlineKind, nameof(kind)),
            };
            _root = _host.ContentStart;
        }

        /// <summary>Executes attachment and its optional subsequent recovery.</summary>
        /// <param name="action">The callback action.</param>
        /// <param name="recovery">The optional later operation.</param>
        /// <returns>The observed transcript.</returns>
        internal string Capture(string action, string? recovery)
        {
            _action = action;
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler handler = (_, _) => Changed();
            descriptor.AddValueChanged(_host, handler);
            _trace.Add($"before: {State()}");
            try
            {
                _host.Inlines.Add(_item);
                _trace.Add("returned");
            }
            catch (Exception error)
            {
                _trace.Add($"caught={error.GetType().Name}/{ReferenceEquals(error, _failure)}");
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, handler);
            }

            _trace.Add($"after: {State()}");
            if (recovery is not null)
            {
                Recover(recovery);
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Records one host publication and performs its requested action once.</summary>
        private void Changed()
        {
            _events++;
            _trace.Add($"{_events} host: {State()}");
            if (_handled || _action == "none")
            {
                return;
            }

            _handled = true;
            _trace.Add($"enter {_action}");
            PerformAction();
            _trace.Add($"leave {_action}");
        }

        /// <summary>Performs the requested host callback action.</summary>
        private void PerformAction()
        {
            Action callback = _action switch
            {
                ThrowAction => () => throw _failure,
                RemoveAction => Remove,
                "inspect" => Inspect,
                SelectFromHost or "selectfromitem" => Select,
                _ => throw new ArgumentException("Unknown callback action.", nameof(_action)),
            };
            callback();
        }

        /// <summary>Attempts removal while the logical parent is unpublished.</summary>
        private void Remove() => _trace.Add($"remove={_host.Inlines.Remove(_item)}");

        /// <summary>Records pointers and normalized ranges while the parent is unpublished.</summary>
        private void Inspect()
        {
            _trace.Add($"content-start={Position(_item.ContentStart)} content-end={Position(_item.ContentEnd)}");
            _trace.Add($"element-start={Position(_item.ElementStart)} element-end={Position(_item.ElementEnd)}");
            _trace.Add($"item-range {Range(new(_item.ContentStart, _item.ContentEnd))}");
            _trace.Add($"host-range {Range(new(_host.ContentStart, _host.ContentEnd))}");
        }

        /// <summary>Selects across the item and host views of the same container.</summary>
        private void Select()
        {
            var fromHost = _action == SelectFromHost;
            var source = fromHost ? "host" : "item";
            var target = fromHost ? "item" : "host";
            var range = fromHost ? new TextRange(_host.ContentStart, _host.ContentEnd) : new TextRange(_item.ContentStart, _item.ContentEnd);
            var changed = 0;
            range.Changed += (_, _) =>
            {
                changed++;
                _trace.Add($"{source}-range changed");
            };
            range.Select(fromHost ? _item.ContentStart : _host.ContentStart, fromHost ? _item.ContentEnd : _host.ContentEnd);
            _trace.Add($"{source}-selected-{target} {Range(range)}");
            _trace.Add($"changed={changed}");
        }

        /// <summary>Records a later operation after a callback failure.</summary>
        /// <param name="recovery">The later collection operation.</param>
        private void Recover(string recovery)
        {
            _trace.Add($"post-enter {recovery}");
            try
            {
                if (recovery is RemoveAction or "move")
                {
                    _trace.Add($"post-remove={_host.Inlines.Remove(_item)}");
                }

                if (recovery is "move" or ReinsertAction)
                {
                    _other.Inlines.Add(_item);
                }
                else if (recovery == "clear")
                {
                    _host.Inlines.Clear();
                }

                _trace.Add("post-returned");
            }
            catch (Exception error)
            {
                _trace.Add($"post-caught={error.GetType().Name}/{ReferenceEquals(error, _failure)}");
            }

            _trace.Add($"post-after: {State()}");
        }

        /// <summary>Describes one public parent without observing hidden implementation state.</summary>
        /// <param name="value">The observed parent.</param>
        /// <returns>The parent label.</returns>
        private string Parent(DependencyObject? value)
        {
            if (ReferenceEquals(value, _host))
            {
                return "host";
            }

            if (ReferenceEquals(value, _other))
            {
                return "other";
            }

            if (ReferenceEquals(value, _item))
            {
                return "item";
            }

            return value is null ? "null" : value.GetType().Name;
        }

        /// <summary>Describes the graph visible to a host callback.</summary>
        /// <returns>The current state.</returns>
        private string State() =>
            $"item={_item.GetType().Name} parent={Parent(_item.Parent)} contains={_host.Inlines.Contains(_item)} " +
            $"first={ReferenceEquals(_host.Inlines.FirstInline, _item)} count={_host.Inlines.Count} " +
            $"host=[{_host.Text}] other=[{_other.Text}] childParent={Parent(_child?.Parent)}";

        /// <summary>Describes a pointer relative to the original host boundary.</summary>
        /// <param name="pointer">The pointer to describe.</param>
        /// <returns>The offset, owner, gravity, and forward context.</returns>
        private string Position(TextPointer pointer) =>
            $"{_root.GetOffsetToPosition(pointer)}/{pointer.Parent?.GetType().Name ?? "null"}/" +
            $"{pointer.LogicalDirection}/{pointer.GetPointerContext(LogicalDirection.Forward)}";

        /// <summary>Describes a normalized text range.</summary>
        /// <param name="range">The range to describe.</param>
        /// <returns>The text and endpoint positions.</returns>
        private string Range(TextRange range) => $"text=[{range.Text}] start={Position(range.Start)} end={Position(range.End)}";
    }
}
