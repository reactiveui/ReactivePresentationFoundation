// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows.Controls;
#endif
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks recovery into the same host and nested inline scopes.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Preserves native ownership, callbacks, and saved pointers when an interrupted inline is reinserted.</summary>
    /// <param name="action">The same host, original Span, or other host's Span destination.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("same")]
    [Arguments("same-span")]
    [Arguments("other-span")]
    public async Task InterruptedInlineNestedRecoveryMatchesNative(string action)
    {
        var actual = await OnSta(() => new NestedRecoveryObservation(action).Capture());
        await Assert.That(actual).IsEqualTo(NormalizeNativeTrace(ExpectedNestedRecovery(action)));
    }

    /// <summary>Preserves native pointer identities regardless of intermediate callback reads.</summary>
    /// <param name="action">The recovery destination.</param>
    /// <param name="read">Whether callbacks inspect saved pointers.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("same", true)]
    [Arguments("same", false)]
    [Arguments("same-span", true)]
    [Arguments("same-span", false)]
    [Arguments("other-span", true)]
    [Arguments("other-span", false)]
    public async Task InterruptedInlinePointerReadsMatchNative(string action, bool read)
    {
        var actual = await OnSta(() => new UnreadRecoveryObservation(action, read).Capture());
        await Assert.That(actual).IsEqualTo(NormalizeNativeTrace(ExpectedUnreadRecovery(action, read)));
    }

    /// <summary>Returns the native trace for the selected destination.</summary>
    /// <param name="action">The recovery destination.</param>
    /// <returns>The native transcript.</returns>
    private static string ExpectedNestedRecovery(string action) => action switch
    {
        "same" => NestedRecoverySameHost,
        "same-span" => NestedRecoverySameSpan,
        "other-span" => NestedRecoveryOtherSpan,
        _ => throw new ArgumentException("Unknown recovery destination.", nameof(action)),
    };

    /// <summary>Returns the native transcript for the requested pointer-read case.</summary>
    /// <param name="action">The recovery destination.</param>
    /// <param name="read">Whether callbacks inspect pointers.</param>
    /// <returns>The native transcript.</returns>
    private static string ExpectedUnreadRecovery(string action, bool read) => (action, read) switch
    {
        ("same", true) => UnreadSameRead,
        ("same", false) => UnreadSameUnread,
        ("same-span", true) => UnreadSameSpanRead,
        ("same-span", false) => UnreadSameSpanUnread,
        ("other-span", true) => UnreadOtherSpanRead,
        ("other-span", false) => UnreadOtherSpanUnread,
        _ => throw new ArgumentException("Unknown pointer-read case.", nameof(action)),
    };

    /// <summary>Records an interrupted insertion and its later nested recovery.</summary>
    private sealed class NestedRecoveryObservation
    {
        /// <summary>The original inline host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The other inline host.</summary>
        private readonly TextBlock _other = new();

        /// <summary>The Span already present in the original host.</summary>
        private readonly Span _originalSpan = new();

        /// <summary>The Span already present in the other host.</summary>
        private readonly Span _otherSpan = new();

        /// <summary>The inline whose interrupted insertion is recovered.</summary>
        private readonly Run _item = new("S");

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("callback");

        /// <summary>The requested destination.</summary>
        private readonly string _action;

        /// <summary>The observable trace.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether the initial host callback has already thrown.</summary>
        private bool _thrown;

        /// <summary>The item start captured inside the failed callback.</summary>
        private TextPointer? _start;

        /// <summary>The item end captured inside the failed callback.</summary>
        private TextPointer? _end;

        /// <summary>The normalized range start captured inside the failed callback.</summary>
        private TextPointer? _rangeStart;

        /// <summary>The normalized range end captured inside the failed callback.</summary>
        private TextPointer? _rangeEnd;

        /// <summary>Initializes a new instance of the <see cref="NestedRecoveryObservation"/> class.</summary>
        /// <param name="action">The requested recovery destination.</param>
        internal NestedRecoveryObservation(string action)
        {
            _action = action;
            _host.Inlines.Add(_originalSpan);
            _other.Inlines.Add(_otherSpan);
            Measure(_host);
            Measure(_other);
        }

        /// <summary>Captures callbacks and final pointer ownership.</summary>
        /// <returns>The observable transcript.</returns>
        internal string Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler hostHandler = (_, _) => HostChanged();
            EventHandler otherHandler = (_, _) => _trace.Add($"other callback: {State()}");
            descriptor.AddValueChanged(_host, hostHandler);
            descriptor.AddValueChanged(_other, otherHandler);
            try
            {
                _trace.Add($"before: {State()}");
                AddOriginal();
                _trace.Add($"after add: {State()}");
                Recover();
                _trace.Add($"after recovery: {State()}");
                _trace.Add($"saved start={Pointer(_start)} end={Pointer(_end)} rangeStart={Pointer(_rangeStart)} rangeEnd={Pointer(_rangeEnd)}");
                _trace.Add($"saved range={Safe(() => new TextRange(_rangeStart!, _rangeEnd!).Text)}");
                _trace.Add($"current start={Pointer(_item.ContentStart)} end={Pointer(_item.ContentEnd)}");
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, hostHandler);
                descriptor.RemoveValueChanged(_other, otherHandler);
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Activates host publication through layout.</summary>
        /// <param name="host">The host to arrange.</param>
        private static void Measure(TextBlock host)
        {
            host.Measure(new(LayoutExtent, LayoutExtent));
            host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        /// <summary>Reads an observable value or records its exception type.</summary>
        /// <param name="read">The observation to perform.</param>
        /// <returns>The value or exception marker.</returns>
        private static string Safe(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception error)
            {
                return $"ERR:{error.GetType().Name}";
            }
        }

        /// <summary>Records the first host callback and interrupts attachment.</summary>
        private void HostChanged()
        {
            _trace.Add($"host callback: {State()}");
            if (_thrown)
            {
                return;
            }

            _thrown = true;
            _start = _item.ContentStart;
            _end = _item.ContentEnd;
            var range = new TextRange(_start, _end);
            _rangeStart = range.Start;
            _rangeEnd = range.End;
            _trace.Add($"saved start={Pointer(_start)} end={Pointer(_end)}");
            throw _failure;
        }

        /// <summary>Attempts the initial insertion.</summary>
        private void AddOriginal()
        {
            try
            {
                _host.Inlines.Add(_item);
                _trace.Add("add returned");
            }
            catch (Exception error)
            {
                _trace.Add($"add caught={error.GetType().Name} same={ReferenceEquals(error, _failure)}");
            }
        }

        /// <summary>Attempts the requested later insertion.</summary>
        private void Recover()
        {
            try
            {
                Action insertion = _action switch
                {
                    "same" => () => _host.Inlines.Add(_item),
                    "same-span" => () => _originalSpan.Inlines.Add(_item),
                    "other-span" => () => _otherSpan.Inlines.Add(_item),
                    _ => throw new ArgumentException("Unknown recovery destination."),
                };
                insertion();
                _trace.Add("recovery returned");
            }
            catch (Exception error)
            {
                _trace.Add($"recovery caught={error.GetType().Name} message={error.Message}");
            }
        }

        /// <summary>Describes a parent by its role in the observation.</summary>
        /// <param name="value">The object to describe.</param>
        /// <returns>The role or type name.</returns>
        private string Parent(object? value)
        {
            if (ReferenceEquals(value, _host))
            {
                return "host";
            }

            if (ReferenceEquals(value, _other))
            {
                return "other";
            }

            if (ReferenceEquals(value, _originalSpan))
            {
                return "originalSpan";
            }

            if (ReferenceEquals(value, _otherSpan))
            {
                return "otherSpan";
            }

            return value is null ? "null" : value.GetType().Name;
        }

        /// <summary>Describes one pointer, including its remaining text.</summary>
        /// <param name="pointer">The observed pointer.</param>
        /// <returns>The pointer description.</returns>
        private string Pointer(TextPointer? pointer) => pointer is null
            ? "null"
            : Safe(() => $"parent={Parent(pointer.Parent)},context={pointer.GetPointerContext(LogicalDirection.Forward)}," +
                $"text=[{new TextRange(pointer, pointer.DocumentEnd).Text}]");

        /// <summary>Describes collection membership and current text.</summary>
        /// <returns>The observed state.</returns>
        private string State() =>
            $"parent={Safe(() => Parent(_item.Parent))} hostContains={Safe(() => _host.Inlines.Contains(_item).ToString())} " +
            $"originalSpanContains={Safe(() => _originalSpan.Inlines.Contains(_item).ToString())} " +
            $"otherContains={Safe(() => _other.Inlines.Contains(_item).ToString())} " +
            $"otherSpanContains={Safe(() => _otherSpan.Inlines.Contains(_item).ToString())} " +
            $"hostCount={Safe(() => _host.Inlines.Count.ToString(CultureInfo.InvariantCulture))} originalSpanCount={Safe(() => _originalSpan.Inlines.Count.ToString(CultureInfo.InvariantCulture))} " +
            $"otherCount={Safe(() => _other.Inlines.Count.ToString(CultureInfo.InvariantCulture))} otherSpanCount={Safe(() => _otherSpan.Inlines.Count.ToString(CultureInfo.InvariantCulture))} " +
            $"host=[{Safe(() => _host.Text)}] other=[{Safe(() => _other.Text)}] " +
            $"range=[{Safe(() => new TextRange(_item.ContentStart, _item.ContentEnd).Text)}]";
    }

    /// <summary>Captures saved pointers through a failed insertion and later recovery.</summary>
    private sealed class UnreadRecoveryObservation
    {
        /// <summary>The original host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The other host.</summary>
        private readonly TextBlock _other = new();

        /// <summary>The original host's empty Span.</summary>
        private readonly Span _span = new();

        /// <summary>The other host's empty Span.</summary>
        private readonly Span _otherSpan = new();

        /// <summary>The interrupted inline.</summary>
        private readonly Run _item = new("S");

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial add callback");

        /// <summary>The recovery destination.</summary>
        private readonly string _action;

        /// <summary>Whether callbacks read saved pointers.</summary>
        private readonly bool _read;

        /// <summary>The observable transcript.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The initial host boundary used for offsets.</summary>
        private readonly TextPointer _root;

        /// <summary>The item start before insertion.</summary>
        private readonly TextPointer _initialItemStart;

        /// <summary>The item end before insertion.</summary>
        private readonly TextPointer _initialItemEnd;

        /// <summary>The host range created before insertion.</summary>
        private readonly TextRange _hostRange;

        /// <summary>The host range start captured before insertion.</summary>
        private readonly TextPointer _savedHostStart;

        /// <summary>The host range end captured before insertion.</summary>
        private readonly TextPointer _savedHostEnd;

        /// <summary>The item start captured after the callback failure.</summary>
        private TextPointer? _pendingStart;

        /// <summary>The item end captured after the callback failure.</summary>
        private TextPointer? _pendingEnd;

        /// <summary>The item range created after the callback failure.</summary>
        private TextRange? _itemRange;

        /// <summary>The saved item range start.</summary>
        private TextPointer? _rangeStart;

        /// <summary>The saved item range end.</summary>
        private TextPointer? _rangeEnd;

        /// <summary>The host callback count.</summary>
        private int _hostEvents;

        /// <summary>The other host callback count.</summary>
        private int _otherEvents;

        /// <summary>Whether the initial callback has yet to fail.</summary>
        private bool _first = true;

        /// <summary>Whether post-failure pointers have been captured.</summary>
        private bool _captured;

        /// <summary>Initializes a new instance of the <see cref="UnreadRecoveryObservation"/> class.</summary>
        /// <param name="action">The recovery destination.</param>
        /// <param name="read">Whether callbacks inspect pointers.</param>
        internal UnreadRecoveryObservation(string action, bool read)
        {
            _action = action;
            _read = read;
            _host.Inlines.Add(_span);
            _other.Inlines.Add(_otherSpan);
            Measure(_host);
            Measure(_other);
            _root = _host.ContentStart;
            _initialItemStart = _item.ContentStart;
            _initialItemEnd = _item.ContentEnd;
            _hostRange = new(_host.ContentStart, _host.ContentEnd);
            _savedHostStart = _hostRange.Start;
            _savedHostEnd = _hostRange.End;
        }

        /// <summary>Captures the interrupted insertion, recovery, and final pointers.</summary>
        /// <returns>The native-compatible transcript.</returns>
        internal string Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler hostHandler = (_, _) => HostChanged();
            EventHandler otherHandler = (_, _) => OtherChanged();
            descriptor.AddValueChanged(_host, hostHandler);
            descriptor.AddValueChanged(_other, otherHandler);
            try
            {
                _trace.Add($"before: {State()}");
                Attach();
                _pendingStart = _item.ContentStart;
                _pendingEnd = _item.ContentEnd;
                _itemRange = new(_pendingStart, _pendingEnd);
                _rangeStart = _itemRange.Start;
                _rangeEnd = _itemRange.End;
                _captured = true;
                _trace.Add($"captured: {State()}");
                Recover();
                _trace.Add($"after: {State()}");
                Dump("AFTER");
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, hostHandler);
                descriptor.RemoveValueChanged(_other, otherHandler);
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Activates host text publication through layout.</summary>
        /// <param name="host">The host to arrange.</param>
        private static void Measure(TextBlock host)
        {
            host.Measure(new(LayoutExtent, LayoutExtent));
            host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        /// <summary>Reads a value or records its exception type.</summary>
        /// <param name="read">The operation to perform.</param>
        /// <returns>The value or exception marker.</returns>
        private static string Safe(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception error)
            {
                return $"ERR:{error.GetType().Name}";
            }
        }

        /// <summary>Starts attachment and records its callback failure.</summary>
        private void Attach()
        {
            try
            {
                _host.Inlines.Add(_item);
                _trace.Add("initial returned");
            }
            catch (Exception error)
            {
                _trace.Add($"initial caught={error.GetType().Name}/{ReferenceEquals(error, _failure)}");
            }
        }

        /// <summary>Runs the requested later insertion.</summary>
        private void Recover()
        {
            try
            {
                Action insertion = _action switch
                {
                    "same" => () => _host.Inlines.Add(_item),
                    "same-span" => () => _span.Inlines.Add(_item),
                    "other-span" => () => _otherSpan.Inlines.Add(_item),
                    _ => throw new ArgumentException("Unknown pointer-read case."),
                };
                insertion();
                _trace.Add("recovery returned");
            }
            catch (Exception error)
            {
                _trace.Add($"recovery caught={error.GetType().Name}");
            }
        }

        /// <summary>Records and optionally reads pointers during a host callback.</summary>
        private void HostChanged()
        {
            _hostEvents++;
            _trace.Add($"host-{_hostEvents}: {State()}");
            if (_first)
            {
                _first = false;
                throw _failure;
            }

            if (!_captured || !_read)
            {
                return;
            }

            Dump("READ-host");
        }

        /// <summary>Records and optionally reads pointers during another host's callback.</summary>
        private void OtherChanged()
        {
            _otherEvents++;
            _trace.Add($"other-{_otherEvents}: {State()}");
            if (!_captured || !_read)
            {
                return;
            }

            Dump("READ-other");
        }

        /// <summary>Records pointer positions and live range identities.</summary>
        /// <param name="prefix">The observation label.</param>
        private void Dump(string prefix)
        {
            _trace.Add($"{prefix} initialItemStart={Position(_initialItemStart)} initialItemEnd={Position(_initialItemEnd)}");
            _trace.Add($"{prefix} savedHostStart={Position(_savedHostStart)} savedHostEnd={Position(_savedHostEnd)}");
            _trace.Add($"{prefix} pendingStart={Position(_pendingStart)} pendingEnd={Position(_pendingEnd)}");
            _trace.Add($"{prefix} rangeStart={Position(_rangeStart)} rangeEnd={Position(_rangeEnd)}");
            _trace.Add($"{prefix} hostRange={DescribeRange(_hostRange, _savedHostStart, _savedHostEnd)}");
            _trace.Add($"{prefix} itemRange={DescribeRange(_itemRange!, _rangeStart!, _rangeEnd!)}");
        }

        /// <summary>Describes a range and its saved endpoint identities.</summary>
        /// <param name="range">The range.</param>
        /// <param name="start">The saved start.</param>
        /// <param name="end">The saved end.</param>
        /// <returns>The observed range or exception marker.</returns>
        private string DescribeRange(TextRange range, TextPointer start, TextPointer end) =>
            Safe(() => $"[{range.Text}]/{Position(range.Start)}/{Position(range.End)}/" +
                $"id={ReferenceEquals(start, range.Start)}/{ReferenceEquals(end, range.End)}");

        /// <summary>Describes a pointer relative to the original host.</summary>
        /// <param name="pointer">The pointer to inspect.</param>
        /// <returns>The pointer state or exception marker.</returns>
        private string Position(TextPointer? pointer) => pointer is null
            ? "null"
            : Safe(() => $"offset={_root.GetOffsetToPosition(pointer)},parent={Parent(pointer.Parent)}," +
                $"gravity={pointer.LogicalDirection},forward={pointer.GetPointerContext(LogicalDirection.Forward)}");

        /// <summary>Describes the parent by its role.</summary>
        /// <param name="value">The observed object.</param>
        /// <returns>The parent label.</returns>
        private string Parent(object? value)
        {
            if (ReferenceEquals(value, _host))
            {
                return "host";
            }

            if (ReferenceEquals(value, _other))
            {
                return "other";
            }

            if (ReferenceEquals(value, _span))
            {
                return "span";
            }

            if (ReferenceEquals(value, _otherSpan))
            {
                return "otherSpan";
            }

            if (ReferenceEquals(value, _item))
            {
                return "item";
            }

            return value is null ? "null" : value.GetType().Name;
        }

        /// <summary>Describes ownership, membership, and host text.</summary>
        /// <returns>The current state.</returns>
        private string State() =>
            $"parent={Parent(_item.Parent)} hostContains={_host.Inlines.Contains(_item)} " +
            $"spanContains={_span.Inlines.Contains(_item)} otherSpanContains={_otherSpan.Inlines.Contains(_item)} " +
            $"hostCount={_host.Inlines.Count} spanCount={_span.Inlines.Count} otherSpanCount={_otherSpan.Inlines.Count} " +
            $"host=[{_host.Text}] other=[{_other.Text}]";
    }
}
