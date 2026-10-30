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

/// <summary>Checks recovery transfer publication and pointer ownership.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Publishes recovery transfer phases in native order even when a callback throws.</summary>
    /// <param name="failurePhase">The transfer callback that throws, or none.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("none")]
    [Arguments("host")]
    [Arguments("dest")]
    public async Task FailedAttachmentTransferMatchesNative(string failurePhase)
    {
        var actual = await OnSta(() => new TransferObservation(failurePhase).Capture());
        await Assert.That(actual).IsEqualTo(NormalizeNativeTrace(ExpectedTransfer(failurePhase)));
    }

    /// <summary>Returns the native callback transcript for the selected failure phase.</summary>
    /// <param name="failurePhase">The transfer callback that throws, or none.</param>
    /// <returns>The native transcript.</returns>
    private static string ExpectedTransfer(string failurePhase) => failurePhase switch
    {
        "none" => TransferSuccess,
        "host" => TransferHostFailure,
        "dest" => TransferDestinationFailure,
        _ => throw new ArgumentException("Unknown transfer phase.", nameof(failurePhase)),
    };

    /// <summary>Reassembles wrapped native trace lines without changing their content.</summary>
    /// <param name="trace">The wrapped native trace.</param>
    /// <returns>The original normalized trace.</returns>
    private static string NormalizeNativeTrace(string trace) =>
        trace.ReplaceLineEndings("\n").Replace("↪\n", string.Empty, StringComparison.Ordinal);

    /// <summary>Records the physical and logical states of an interrupted attachment transfer.</summary>
    private sealed class TransferObservation
    {
        /// <summary>The original host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The destination host.</summary>
        private readonly TextBlock _destination = new();

        /// <summary>The transferred inline.</summary>
        private readonly Run _item = new("S");

        /// <summary>The initial attachment failure.</summary>
        private readonly InvalidOperationException _failure = new("probe host callback");

        /// <summary>The exact requested transfer callback failure.</summary>
        private readonly InvalidOperationException _transferFailure;

        /// <summary>The callback transcript.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The requested transfer failure phase.</summary>
        private readonly string _failurePhase;

        /// <summary>The original host start pointer.</summary>
        private readonly TextPointer _hostStart;

        /// <summary>The original host end pointer.</summary>
        private readonly TextPointer _hostEnd;

        /// <summary>The destination start pointer.</summary>
        private readonly TextPointer _destinationStart;

        /// <summary>The destination end pointer.</summary>
        private readonly TextPointer _destinationEnd;

        /// <summary>The inline element start pointer.</summary>
        private readonly TextPointer _elementStart;

        /// <summary>The inline content start pointer.</summary>
        private readonly TextPointer _contentStart;

        /// <summary>The inline content end pointer.</summary>
        private readonly TextPointer _contentEnd;

        /// <summary>The inline element end pointer.</summary>
        private readonly TextPointer _elementEnd;

        /// <summary>The count of host and destination callbacks.</summary>
        private int _events;

        /// <summary>Whether the initial host callback has thrown.</summary>
        private bool _thrown;

        /// <summary>Initializes a new instance of the <see cref="TransferObservation"/> class.</summary>
        /// <param name="failurePhase">The transfer callback that throws, or none.</param>
        internal TransferObservation(string failurePhase)
        {
            _failurePhase = failurePhase;
            _transferFailure = new($"transfer {failurePhase}");
            Measure(_host);
            Measure(_destination);
            _hostStart = _host.ContentStart;
            _hostEnd = _host.ContentEnd;
            _destinationStart = _destination.ContentStart;
            _destinationEnd = _destination.ContentEnd;
            _elementStart = _item.ElementStart;
            _contentStart = _item.ContentStart;
            _contentEnd = _item.ContentEnd;
            _elementEnd = _item.ElementEnd;
        }

        /// <summary>Captures the native transfer phases and resulting graph.</summary>
        /// <returns>The observed transcript.</returns>
        internal string Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler onHost = (_, _) => HostChanged();
            EventHandler onDestination = (_, _) => DestinationChanged();
            descriptor.AddValueChanged(_host, onHost);
            descriptor.AddValueChanged(_destination, onDestination);
            try
            {
                State("before");
                AddOriginal();
                State("after-host");
                AddDestination();
                State("after-dest");
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, onHost);
                descriptor.RemoveValueChanged(_destination, onDestination);
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Activates text publication for a host.</summary>
        /// <param name="host">The host to arrange.</param>
        private static void Measure(TextBlock host)
        {
            host.Measure(new(LayoutExtent, LayoutExtent));
            host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        /// <summary>Reads text between pointers or records a native exception type.</summary>
        /// <param name="first">The first boundary.</param>
        /// <param name="last">The last boundary.</param>
        /// <returns>The text or exception name.</returns>
        private static string Text(TextPointer first, TextPointer last)
        {
            try
            {
                return new TextRange(first, last).Text.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
            }
            catch (Exception error)
            {
                return error.GetType().Name;
            }
        }

        /// <summary>Compares pointers or records the native exception type.</summary>
        /// <param name="first">The first boundary.</param>
        /// <param name="last">The second boundary.</param>
        /// <returns>The comparison or exception name.</returns>
        private static string Compare(TextPointer first, TextPointer last)
        {
            try
            {
                return first.CompareTo(last).ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception error)
            {
                return error.GetType().Name;
            }
        }

        /// <summary>Starts attachment, retaining the exact interrupted state.</summary>
        private void AddOriginal()
        {
            try
            {
                _host.Inlines.Add(_item);
                _trace.Add("host add returned");
            }
            catch (Exception error)
            {
                _trace.Add($"host caught={error.GetType().Name} expected={ReferenceEquals(error, _failure)}");
            }
        }

        /// <summary>Attempts transfer after the failed attachment.</summary>
        private void AddDestination()
        {
            try
            {
                _destination.Inlines.Add(_item);
                _trace.Add("dest add returned");
            }
            catch (Exception error)
            {
                _trace.Add($"dest caught={error.GetType().Name} {error.Message}");
                if (!ReferenceEquals(error, _transferFailure))
                {
                    _trace.Add("unexpected transfer exception instance");
                }
            }
        }

        /// <summary>Records a source-host publication and performs requested failures.</summary>
        private void HostChanged()
        {
            _events++;
            State($"event{_events}-host");
            if (!_thrown)
            {
                _thrown = true;
                _trace.Add("host throwing");
                throw _failure;
            }

            if (_failurePhase != "host")
            {
                return;
            }

            _trace.Add("transfer host throwing");
            throw _transferFailure;
        }

        /// <summary>Records a destination-host publication and optional failure.</summary>
        private void DestinationChanged()
        {
            _events++;
            State($"event{_events}-dest");
            if (_failurePhase != "dest")
            {
                return;
            }

            _trace.Add("transfer dest throwing");
            throw _transferFailure;
        }

        /// <summary>Records collection ownership, pointer text, and pointer comparisons.</summary>
        /// <param name="tag">The observation phase.</param>
        private void State(string tag)
        {
            var parent = Parent();
            _trace.Add($"{tag}: parent={parent} hostContains={_host.Inlines.Contains(_item)} hostFirst={ReferenceEquals(_host.Inlines.FirstInline, _item)} " +
                $"hostCount={_host.Inlines.Count} hostText=[{_host.Text}] destContains={_destination.Inlines.Contains(_item)} " +
                $"destFirst={ReferenceEquals(_destination.Inlines.FirstInline, _item)} destCount={_destination.Inlines.Count} destText=[{_destination.Text}]");
            _trace.Add($"{tag} pointers: savedHost=[{Text(_hostStart, _hostEnd)}] savedDest=[{Text(_destinationStart, _destinationEnd)}] " +
                $"savedItem=[{Text(_contentStart, _contentEnd)}] currentItem=[{Text(_item.ContentStart, _item.ContentEnd)}] " +
                $"savedElement=[{Text(_elementStart, _elementEnd)}] currentHost=[{Text(_host.ContentStart, _host.ContentEnd)}] " +
                $"currentDest=[{Text(_destination.ContentStart, _destination.ContentEnd)}]");
            _trace.Add($"{tag} compares: savedHostStart/itemStart={Compare(_hostStart, _elementStart)} " +
                $"savedDestStart/itemStart={Compare(_destinationStart, _elementStart)} " +
                $"savedItemStart/currentItemStart={Compare(_contentStart, _item.ContentStart)} " +
                $"hostStart/currentItemStart={Compare(_host.ContentStart, _item.ContentStart)} " +
                $"destStart/currentItemStart={Compare(_destination.ContentStart, _item.ContentStart)}");
        }

        /// <summary>Describes the inline's public logical parent.</summary>
        /// <returns>The parent label.</returns>
        private string Parent()
        {
            if (ReferenceEquals(_item.Parent, _host))
            {
                return "host";
            }

            if (ReferenceEquals(_item.Parent, _destination))
            {
                return "dest";
            }

            return _item.Parent is null ? "null" : _item.Parent.GetType().Name;
        }
    }
}
