// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks effective-value pre-reads during interrupted inline recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Identifies a read performed before recovery begins.</summary>
    public enum PreRecoveryRead
    {
        /// <summary>No property is read.</summary>
        None,

        /// <summary>The CLR Text property is read.</summary>
        Text,

        /// <summary>The effective dependency-property value is read.</summary>
        GetValue,

        /// <summary>The local dependency-property value is read.</summary>
        ReadLocal,

        /// <summary>Local values are enumerated.</summary>
        Enumerator,
    }

    /// <summary>Identifies the Text value source before interrupted attachment.</summary>
    public enum PreRecoverySource
    {
        /// <summary>Stores nonempty Text as a local value.</summary>
        Local,

        /// <summary>Stores nonempty Text using SetCurrentValue.</summary>
        Current,

        /// <summary>Retains distinct coerced effective and local Text values.</summary>
        DistinctCoercion,
    }

    /// <summary>Gets native pre-read, source, and detached-read combinations.</summary>
    /// <returns>The recovery destination, source setup, pre-read, probe, and expected result.</returns>
    public static IEnumerable<(bool SameSpan, PreRecoverySource Source, PreRecoveryRead Read, DetachedLocalProbe Probe, string Expected)> PreRecoveryReadCases()
    {
        var probes = new[]
        {
            DetachedLocalProbe.Text,
            DetachedLocalProbe.TextValue,
            DetachedLocalProbe.TextLocal,
            DetachedLocalProbe.TextDescriptor,
            DetachedLocalProbe.EnumeratorCreate,
            DetachedLocalProbe.EnumeratorValues,
        };
        foreach (var sameSpan in new[] { false, true })
        {
            foreach (var source in Enum.GetValues<PreRecoverySource>())
            {
                foreach (var read in Enum.GetValues<PreRecoveryRead>())
                {
                    foreach (var probe in probes)
                    {
                        yield return (sameSpan, source, read, probe, ExpectedPreRecoveryResult(source, read, probe));
                    }
                }
            }
        }
    }

    /// <summary>Matches native effective-value and local-value reads while the pending Run is detached.</summary>
    /// <param name="sameSpan">Whether recovery inserts the Run into an existing Span.</param>
    /// <param name="source">The Text value source before interruption.</param>
    /// <param name="read">The property read before recovery.</param>
    /// <param name="probe">The operation performed during detachment.</param>
    /// <param name="expected">The native detached result or exception name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(PreRecoveryReadCases))]
    public async Task PreRecoveryReadMatchesNative(bool sameSpan, PreRecoverySource source, PreRecoveryRead read, DetachedLocalProbe probe, string expected)
    {
        var result = await OnSta(() => new PreRecoveryObservation(sameSpan, source, read, probe).Capture());
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.PreRead).IsEqualTo(ExpectedPreRead(source, read));
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.Result).IsEqualTo(expected);
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
        await Assert.That(result.Text).IsEqualTo(source == PreRecoverySource.DistinctCoercion ? "Z" : "S");
        await Assert.That(result.HostText).IsEqualTo("S");
        await Assert.That(result.UnexpectedEvents).IsEqualTo(0);
    }

    /// <summary>Returns the native result of a pre-recovery read.</summary>
    /// <param name="source">The Text value source.</param>
    /// <param name="read">The requested pre-read.</param>
    /// <returns>The expected value.</returns>
    private static string ExpectedPreRead(PreRecoverySource source, PreRecoveryRead read) => read switch
    {
        PreRecoveryRead.None => "none",
        PreRecoveryRead.Enumerator => "Text/[S]",
        PreRecoveryRead.Text or PreRecoveryRead.GetValue when source == PreRecoverySource.DistinctCoercion => "Z",
        _ => "S",
    };

    /// <summary>Returns the native detached result for the source and pre-read.</summary>
    /// <param name="source">The Text value source.</param>
    /// <param name="read">The read performed before recovery.</param>
    /// <param name="probe">The detached operation.</param>
    /// <returns>The native result or exception name.</returns>
    private static string ExpectedPreRecoveryResult(PreRecoverySource source, PreRecoveryRead read, DetachedLocalProbe probe)
    {
        return source == PreRecoverySource.Local && read is not (PreRecoveryRead.Text or PreRecoveryRead.GetValue)
            ? nameof(InvalidCastException)
            : probe switch
            {
                DetachedLocalProbe.EnumeratorCreate => DetachedReturned,
                DetachedLocalProbe.EnumeratorValues => "Text/[S]",
                DetachedLocalProbe.Text or DetachedLocalProbe.TextValue or DetachedLocalProbe.TextDescriptor when source == PreRecoverySource.DistinctCoercion => "Z",
                _ => "S",
            };
    }

    /// <summary>Observes a detached read following a controlled pre-read.</summary>
    private sealed class PreRecoveryObservation
    {
        /// <summary>The original TextBlock.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternate same-host Span.</summary>
        private readonly Span _span = new();

        /// <summary>The pending Run.</summary>
        private readonly Run _item;

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>Whether recovery inserts into the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>The Text value source before interruption.</summary>
        private readonly PreRecoverySource _source;

        /// <summary>The operation performed before recovery.</summary>
        private readonly PreRecoveryRead _read;

        /// <summary>The detached operation.</summary>
        private readonly DetachedLocalProbe _probe;

        /// <summary>Whether the initial callback has fired.</summary>
        private bool _initial;

        /// <summary>Whether the detached callback was observed.</summary>
        private bool _probed;

        /// <summary>The detached operation's result.</summary>
        private string _result = string.Empty;

        /// <summary>The number of unexpected Run text or font publications.</summary>
        private int _unexpectedEvents;

        /// <summary>Initializes a new instance of the <see cref="PreRecoveryObservation"/> class.</summary>
        /// <param name="sameSpan">Whether recovery inserts into the Span.</param>
        /// <param name="source">The Text value source.</param>
        /// <param name="read">The pre-recovery read.</param>
        /// <param name="probe">The detached operation.</param>
        internal PreRecoveryObservation(bool sameSpan, PreRecoverySource source, PreRecoveryRead read, DetachedLocalProbe probe)
        {
            _sameSpan = sameSpan;
            _source = source;
            _read = read;
            _probe = probe;
            _host.Inlines.Add(_span);
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = source switch
            {
                PreRecoverySource.Current => new Run(),
                PreRecoverySource.DistinctCoercion => new DistinctCoercionRun("S"),
                _ => new Run("S"),
            };
            InitializeSource();
        }

        /// <summary>Captures the pre-read, detached result, and final ownership.</summary>
        /// <returns>The result and ownership checks.</returns>
        internal (bool InitialFailure, string PreRead, bool Probed, string Result, bool Recovered,
            bool ParentMatches, string Text, string HostText, int UnexpectedEvents) Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            var textDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
            var fontDescriptor = DependencyPropertyDescriptor.FromProperty(TextElement.FontSizeProperty, typeof(Run));
            EventHandler handler = (_, _) => HostChanged();
            EventHandler unexpected = (_, _) => _unexpectedEvents++;
            descriptor.AddValueChanged(_host, handler);
            textDescriptor.AddValueChanged(_item, unexpected);
            fontDescriptor.AddValueChanged(_item, unexpected);
            var initialFailure = false;
            var recovered = false;
            var preRead = string.Empty;
            try
            {
                initialFailure = Attach();
                RewritePhysicalText();
                preRead = ReadBeforeRecovery();
                var start = _item.ContentStart;
                var end = _item.ContentEnd;
                _ = new TextRange(start, end);
                if (_sameSpan)
                {
                    _span.Inlines.Add(_item);
                }
                else
                {
                    _host.Inlines.Add(_item);
                }

                recovered = true;
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, handler);
                textDescriptor.RemoveValueChanged(_item, unexpected);
                fontDescriptor.RemoveValueChanged(_item, unexpected);
            }

            var parent = _sameSpan ? (object)_span : _host;
            return (initialFailure, preRead, _probed, _result, recovered, ReferenceEquals(_item.Parent, parent), _item.Text, _host.Text, _unexpectedEvents);
        }

        /// <summary>Installs the selected current or distinct-coercion source.</summary>
        private void InitializeSource()
        {
            if (_source == PreRecoverySource.Current)
            {
                _item.SetCurrentValue(Run.TextProperty, "S");
            }
            else if (_item is DistinctCoercionRun coerced)
            {
                coerced.Fixed = true;
                coerced.CoerceValue(Run.TextProperty);
                coerced.SetValue(Run.TextProperty, "S");
            }
        }

        /// <summary>Rewrites physical text while retaining a distinct effective value.</summary>
        private void RewritePhysicalText()
        {
            if (_source != PreRecoverySource.DistinctCoercion)
            {
                return;
            }

            _ = _item.ContentStart.DeleteTextInRun(1);
            _item.ContentStart.InsertTextInRun("S");
        }

        /// <summary>Attempts initial attachment and checks the exception instance.</summary>
        /// <returns>Whether the expected callback failure propagated.</returns>
        private bool Attach()
        {
            try
            {
                _host.Inlines.Add(_item);
                return false;
            }
            catch (Exception error)
            {
                return ReferenceEquals(error, _failure);
            }
        }

        /// <summary>Reads only the requested property before recovery.</summary>
        /// <returns>The read result.</returns>
        private string ReadBeforeRecovery() => _read switch
        {
            PreRecoveryRead.None => "none",
            PreRecoveryRead.Text => _item.Text,
            PreRecoveryRead.GetValue => (string)_item.GetValue(Run.TextProperty),
            PreRecoveryRead.ReadLocal => (string)_item.ReadLocalValue(Run.TextProperty),
            PreRecoveryRead.Enumerator => Enumerate(),
            _ => throw new ArgumentOutOfRangeException(nameof(_read)),
        };

        /// <summary>Runs the detached probe from the source-host removal callback.</summary>
        private void HostChanged()
        {
            if (!_initial)
            {
                _initial = true;
                throw _failure;
            }

            if (_probed || _host.Inlines.Contains(_item) || _span.Inlines.Contains(_item))
            {
                return;
            }

            _probed = true;
            try
            {
                _result = Probe();
            }
            catch (Exception error)
            {
                _result = error.GetType().Name;
            }
        }

        /// <summary>Executes a detached property or local-value operation.</summary>
        /// <returns>The operation result.</returns>
        private string Probe() => _probe switch
        {
            DetachedLocalProbe.Text => _item.Text,
            DetachedLocalProbe.TextValue => (string)_item.GetValue(Run.TextProperty),
            DetachedLocalProbe.TextLocal => (string)_item.ReadLocalValue(Run.TextProperty),
            DetachedLocalProbe.TextDescriptor => (string)DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)).GetValue(_item)!,
            DetachedLocalProbe.EnumeratorCreate => CreateEnumerator(),
            DetachedLocalProbe.EnumeratorValues => Enumerate(),
            _ => throw new ArgumentOutOfRangeException(nameof(_probe)),
        };

        /// <summary>Creates a local-value enumerator.</summary>
        /// <returns>A success marker.</returns>
        private string CreateEnumerator()
        {
            _ = _item.GetLocalValueEnumerator();
            return DetachedReturned;
        }

        /// <summary>Enumerates local property names and values.</summary>
        /// <returns>The local entries.</returns>
        private string Enumerate()
        {
            var enumerator = _item.GetLocalValueEnumerator();
            var entries = new List<string>();
            while (enumerator.MoveNext())
            {
                var entry = enumerator.Current;
                var value = Convert.ToString(entry.Value, CultureInfo.InvariantCulture);
                entries.Add($"{entry.Property.Name}/[{value}]");
            }

            return string.Join('|', entries);
        }
    }

    /// <summary>Coerces the effective Text to a value distinct from its local text.</summary>
    /// <param name="text">The initial local text.</param>
    private sealed class DistinctCoercionRun(string text) : Run(text)
    {
        /// <summary>Installs the native-compatible Text coercion.</summary>
        static DistinctCoercionRun() => TextProperty.OverrideMetadata(
            typeof(DistinctCoercionRun),
            new FrameworkPropertyMetadata(string.Empty, null, static (owner, value) => ((DistinctCoercionRun)owner).Fixed ? "Z" : value));

        /// <summary>Gets or sets whether to coerce the effective Text.</summary>
        internal bool Fixed { get; set; }
    }
}
