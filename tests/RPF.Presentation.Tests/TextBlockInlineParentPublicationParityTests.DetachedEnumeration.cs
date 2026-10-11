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

/// <summary>Checks detached local-value and pointer reads during inline recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The native default font size.</summary>
    private const double DetachedDefaultFontSize = 12;

    /// <summary>The explicitly stored font size.</summary>
    private const double DetachedLocalFontSize = 15;

    /// <summary>The marker for a locally unset value.</summary>
    private const string DetachedUnset = "unset";

    /// <summary>The marker for a successful enumerator creation.</summary>
    private const string DetachedReturned = "returned";

    /// <summary>Specifies the Run's local values before interrupted attachment.</summary>
    public enum DetachedLocalSetup
    {
        /// <summary>Leaves the Run without local values.</summary>
        Empty,

        /// <summary>Stores only FontSize.</summary>
        Font,

        /// <summary>Stores only Name.</summary>
        Name,

        /// <summary>Stores only Text.</summary>
        Text,

        /// <summary>Stores Text and FontSize.</summary>
        TextAndFont,
    }

    /// <summary>Specifies one detached property or pointer operation.</summary>
    public enum DetachedLocalProbe
    {
        /// <summary>Creates the local-value enumerator.</summary>
        EnumeratorCreate,

        /// <summary>Enumerates local property names.</summary>
        EnumeratorProperties,

        /// <summary>Enumerates local property names and values.</summary>
        EnumeratorValues,

        /// <summary>Reads the public Text property.</summary>
        Text,

        /// <summary>Reads the Text dependency-property value.</summary>
        TextValue,

        /// <summary>Reads the local Text value.</summary>
        TextLocal,

        /// <summary>Reads Text through its property descriptor.</summary>
        TextDescriptor,

        /// <summary>Reads a fresh ContentStart pointer.</summary>
        ContentStart,

        /// <summary>Reads a fresh ContentEnd pointer.</summary>
        ContentEnd,

        /// <summary>Reads a fresh ElementStart pointer.</summary>
        ElementStart,

        /// <summary>Reads a fresh ElementEnd pointer.</summary>
        ElementEnd,
    }

    /// <summary>Gets native detached source and pointer cases.</summary>
    /// <returns>The local setup, operation, destination, and native result.</returns>
    public static IEnumerable<(DetachedLocalSetup Setup, DetachedLocalProbe Probe, bool SameSpan, string Expected)> DetachedLocalCases()
    {
        foreach (var setup in Enum.GetValues<DetachedLocalSetup>())
        {
            foreach (var sameSpan in new[] { false, true })
            {
                foreach (var probe in Enum.GetValues<DetachedLocalProbe>())
                {
                    yield return (setup, probe, sameSpan, ExpectedDetachedLocal(setup, probe));
                }
            }
        }
    }

    /// <summary>Matches native local-value and fresh-pointer behavior while a pending Run is detached.</summary>
    /// <param name="setup">The local values applied before interrupted attachment.</param>
    /// <param name="probe">The property or pointer operation.</param>
    /// <param name="sameSpan">Whether recovery inserts into the existing Span.</param>
    /// <param name="expected">The native result or exception type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DetachedLocalCases))]
    public async Task DetachedRecoveryLocalValuesMatchNative(DetachedLocalSetup setup, DetachedLocalProbe probe, bool sameSpan, string expected)
    {
        var result = await OnSta(() => new DetachedLocalObservation(setup, probe, sameSpan).Capture());
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.Result).IsEqualTo(expected);
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
        await Assert.That(result.Text).IsEqualTo(HasLocalText(setup) ? "S" : string.Empty);
        await Assert.That(result.HostText).IsEqualTo(HasLocalText(setup) ? "S" : string.Empty);
        await Assert.That(result.Font).IsEqualTo(HasLocalFont(setup) ? DetachedLocalFontSize : DetachedDefaultFontSize);
        await Assert.That(result.FontUnset).IsEqualTo(!HasLocalFont(setup));
        await Assert.That(result.Name).IsEqualTo(setup == DetachedLocalSetup.Name ? "tag" : string.Empty);
        await Assert.That(result.NameUnset).IsEqualTo(setup != DetachedLocalSetup.Name);
    }

    /// <summary>Determines whether the setup stores Text locally.</summary>
    /// <param name="setup">The local-value setup.</param>
    /// <returns>Whether Text is local.</returns>
    private static bool HasLocalText(DetachedLocalSetup setup) => setup is DetachedLocalSetup.Text or DetachedLocalSetup.TextAndFont;

    /// <summary>Determines whether the setup stores FontSize locally.</summary>
    /// <param name="setup">The local-value setup.</param>
    /// <returns>Whether FontSize is local.</returns>
    private static bool HasLocalFont(DetachedLocalSetup setup) => setup is DetachedLocalSetup.Font or DetachedLocalSetup.TextAndFont;

    /// <summary>Returns the native result for a local-value or pointer operation.</summary>
    /// <param name="setup">The local-value setup.</param>
    /// <param name="probe">The requested operation.</param>
    /// <returns>The native result or exception type.</returns>
    private static string ExpectedDetachedLocal(DetachedLocalSetup setup, DetachedLocalProbe probe)
    {
        return HasLocalText(setup) || probe is DetachedLocalProbe.ContentStart or DetachedLocalProbe.ContentEnd or DetachedLocalProbe.ElementStart or DetachedLocalProbe.ElementEnd
            ? nameof(InvalidCastException)
            : probe switch
            {
                DetachedLocalProbe.EnumeratorCreate => DetachedReturned,
                DetachedLocalProbe.EnumeratorProperties => ExpectedLocalProperty(setup, false),
                DetachedLocalProbe.EnumeratorValues => ExpectedLocalProperty(setup, true),
                DetachedLocalProbe.TextLocal => DetachedUnset,
                _ => string.Empty,
            };
    }

    /// <summary>Returns the single native local property description when present.</summary>
    /// <param name="setup">The local-value setup.</param>
    /// <param name="value">Whether to include the value.</param>
    /// <returns>The enumerated property description.</returns>
    private static string ExpectedLocalProperty(DetachedLocalSetup setup, bool value) => setup switch
    {
        DetachedLocalSetup.Font => value ? "FontSize/[15]" : "FontSize",
        DetachedLocalSetup.Name => value ? "Name/[tag]" : "Name",
        _ => string.Empty,
    };

    /// <summary>Confirms a fresh pointer returned without evaluating unrelated state.</summary>
    /// <param name="pointer">The returned pointer.</param>
    /// <returns>A success marker.</returns>
    private static string DescribeDetachedPointer(TextPointer pointer) => pointer is null ? "null" : DetachedReturned;

    /// <summary>Observes one local value or pointer operation during a recovery callback.</summary>
    private sealed class DetachedLocalObservation
    {
        /// <summary>The original host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The Span available as a recovery destination.</summary>
        private readonly Span _span = new();

        /// <summary>The pending Run.</summary>
        private readonly Run _item;

        /// <summary>The expected initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>The requested detached operation.</summary>
        private readonly DetachedLocalProbe _probe;

        /// <summary>Whether recovery inserts into the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>Whether the initial host callback has already failed.</summary>
        private bool _initial;

        /// <summary>Whether the detached phase was observed.</summary>
        private bool _probed;

        /// <summary>The detached operation's result.</summary>
        private string _result = string.Empty;

        /// <summary>Initializes a new instance of the <see cref="DetachedLocalObservation"/> class.</summary>
        /// <param name="setup">The local-value setup.</param>
        /// <param name="probe">The operation to perform.</param>
        /// <param name="sameSpan">Whether recovery inserts into the Span.</param>
        internal DetachedLocalObservation(DetachedLocalSetup setup, DetachedLocalProbe probe, bool sameSpan)
        {
            _probe = probe;
            _sameSpan = sameSpan;
            _host.Inlines.Add(_span);
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = HasLocalText(setup) ? new Run("S") : new Run();
            if (HasLocalFont(setup))
            {
                _item.FontSize = DetachedLocalFontSize;
            }

            if (setup != DetachedLocalSetup.Name)
            {
                return;
            }

            _item.Name = "tag";
        }

        /// <summary>Records interruption, detached observation, and later recovery.</summary>
        /// <returns>The observed result and final ownership.</returns>
        internal (bool InitialFailure, bool Probed, string Result, bool Recovered, bool ParentMatches, string Text, string HostText, double Font, bool FontUnset, string Name, bool NameUnset) Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler handler = (_, _) => HostChanged();
            descriptor.AddValueChanged(_host, handler);
            var initialFailure = false;
            var recovered = false;
            try
            {
                initialFailure = Attach();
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
            }

            var parent = _sameSpan ? (object)_span : _host;
            var fontUnset = ReferenceEquals(_item.ReadLocalValue(TextElement.FontSizeProperty), DependencyProperty.UnsetValue);
            var nameUnset = ReferenceEquals(_item.ReadLocalValue(FrameworkContentElement.NameProperty), DependencyProperty.UnsetValue);
            return (initialFailure, _probed, _result, recovered, ReferenceEquals(_item.Parent, parent), _item.Text, _host.Text, _item.FontSize, fontUnset, _item.Name, nameUnset);
        }

        /// <summary>Attempts the initial insertion and checks the exact failure instance.</summary>
        /// <returns>Whether the expected callback exception propagated.</returns>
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

        /// <summary>Observes the detached phase after the first callback failure.</summary>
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

        /// <summary>Executes the selected property, enumeration, or pointer operation.</summary>
        /// <returns>The observed operation result.</returns>
        private string Probe() => _probe switch
        {
            DetachedLocalProbe.EnumeratorCreate => CreateEnumerator(),
            DetachedLocalProbe.EnumeratorProperties => Enumerate(false),
            DetachedLocalProbe.EnumeratorValues => Enumerate(true),
            DetachedLocalProbe.Text => _item.Text,
            DetachedLocalProbe.TextValue => (string)_item.GetValue(Run.TextProperty),
            DetachedLocalProbe.TextLocal => ReadTextLocal(),
            DetachedLocalProbe.TextDescriptor => (string)DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)).GetValue(_item)!,
            DetachedLocalProbe.ContentStart => DescribeDetachedPointer(_item.ContentStart),
            DetachedLocalProbe.ContentEnd => DescribeDetachedPointer(_item.ContentEnd),
            DetachedLocalProbe.ElementStart => DescribeDetachedPointer(_item.ElementStart),
            DetachedLocalProbe.ElementEnd => DescribeDetachedPointer(_item.ElementEnd),
            _ => throw new ArgumentOutOfRangeException(nameof(_probe)),
        };

        /// <summary>Creates an enumerator without advancing it.</summary>
        /// <returns>A success marker.</returns>
        private string CreateEnumerator()
        {
            _ = _item.GetLocalValueEnumerator();
            return DetachedReturned;
        }

        /// <summary>Enumerates local property names and optionally their values.</summary>
        /// <param name="values">Whether to include values.</param>
        /// <returns>The local property descriptions.</returns>
        private string Enumerate(bool values)
        {
            var enumerator = _item.GetLocalValueEnumerator();
            var entries = new List<string>();
            while (enumerator.MoveNext())
            {
                var entry = enumerator.Current;
                var value = Convert.ToString(entry.Value, CultureInfo.InvariantCulture);
                entries.Add(values ? $"{entry.Property.Name}/[{value}]" : entry.Property.Name);
            }

            return string.Join('|', entries);
        }

        /// <summary>Reads the local Text value or the unset marker.</summary>
        /// <returns>The local Text result.</returns>
        private string ReadTextLocal()
        {
            var value = _item.ReadLocalValue(Run.TextProperty);
            return ReferenceEquals(value, DependencyProperty.UnsetValue) ? DetachedUnset : (string)value;
        }
    }
}
