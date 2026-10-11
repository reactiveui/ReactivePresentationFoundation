// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-sensitive reads after physical text edits and interrupted attachment.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Identifies the Run's initial Text value source.</summary>
    public enum PhysicalEditSource
    {
        /// <summary>A local text value.</summary>
        Local,
        /// <summary>A current text value.</summary>
        Current,
        /// <summary>A one-way binding.</summary>
        OneWay,
        /// <summary>A two-way binding.</summary>
        TwoWay,
        /// <summary>A one-way binding with a current value.</summary>
        OneWayCurrent,
        /// <summary>A two-way binding with a current value.</summary>
        TwoWayCurrent,
    }

    /// <summary>Identifies a read during the detached recovery callback.</summary>
    public enum PhysicalEditProbe
    {
        /// <summary>Reads the effective Text.</summary>
        Text,
        /// <summary>Reads the local Text value.</summary>
        Local,
        /// <summary>Enumerates local values.</summary>
        Enumerator,
    }

    /// <summary>Gets native cases for each value source, read, and recovery destination.</summary>
    /// <returns>The source, read, and destination combinations.</returns>
    public static IEnumerable<(PhysicalEditSource Source, PhysicalEditProbe Probe, bool SameSpan)> PhysicalEditCases()
    {
        foreach (var source in Enum.GetValues<PhysicalEditSource>())
        {
            foreach (var probe in Enum.GetValues<PhysicalEditProbe>())
            {
                yield return (source, probe, false);
                yield return (source, probe, true);
            }
        }
    }

    /// <summary>Matches native detached reads after text is deleted and inserted in the physical host.</summary>
    /// <param name="source">The original value source.</param>
    /// <param name="probe">The detached read.</param>
    /// <param name="sameSpan">Whether recovery inserts into the existing Span.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(PhysicalEditCases))]
    public async Task PhysicalEditsBeforeRecoveryMatchNative(PhysicalEditSource source, PhysicalEditProbe probe, bool sameSpan)
    {
        var result = await OnSta(() => new PhysicalEditObservation(source, probe, sameSpan).Capture());
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.Result).IsEqualTo(ExpectedPhysicalEdit(source, probe));
        await Assert.That(result.ParentMatches).IsTrue();
    }

    /// <summary>Describes the native WPF result of the detached read.</summary>
    /// <param name="source">The initial source.</param>
    /// <param name="probe">The read operation.</param>
    /// <returns>The result or exception type.</returns>
    private static string ExpectedPhysicalEdit(PhysicalEditSource source, PhysicalEditProbe probe)
    {
        if (source is PhysicalEditSource.Local or PhysicalEditSource.Current)
        {
            return nameof(InvalidCastException);
        }

        var binding = source is PhysicalEditSource.TwoWay or PhysicalEditSource.TwoWayCurrent;
        return probe switch
        {
            PhysicalEditProbe.Text => "X",
            PhysicalEditProbe.Local => binding ? "BindingExpression" : "String:X",
            PhysicalEditProbe.Enumerator => binding ? "Text/BindingExpression" : "Text/String:X",
            _ => throw new ArgumentOutOfRangeException(nameof(probe)),
        };
    }

    /// <summary>Creates a Run with the requested text source.</summary>
    /// <param name="source">The initial text source.</param>
    /// <returns>The configured Run.</returns>
    private static Run CreatePhysicalItem(PhysicalEditSource source)
    {
        var item = source == PhysicalEditSource.Local ? new Run("S") : new Run();
        if (source == PhysicalEditSource.Current)
        {
            item.SetCurrentValue(Run.TextProperty, "S");
        }
        else if (source is not PhysicalEditSource.Local)
        {
            var twoWay = source is PhysicalEditSource.TwoWay or PhysicalEditSource.TwoWayCurrent;
            _ = BindingOperations.SetBinding(item, Run.TextProperty, new Binding(nameof(PhysicalEditModel.Value))
            {
                Source = new PhysicalEditModel(),
                Mode = twoWay ? BindingMode.TwoWay : BindingMode.OneWay,
            });
            if (source is PhysicalEditSource.OneWayCurrent or PhysicalEditSource.TwoWayCurrent)
            {
                item.SetCurrentValue(Run.TextProperty, "T");
            }
        }

        return item;
    }

    /// <summary>Describes the type and value of a local Text entry.</summary>
    /// <param name="value">The local value.</param>
    /// <returns>The stable value description.</returns>
    private static string DescribePhysicalValue(object? value) => value switch
    {
        null => "null",
        string text => $"String:{text}",
        BindingExpression => "BindingExpression",
        _ when ReferenceEquals(value, DependencyProperty.UnsetValue) => "Unset",
        _ => value.GetType().Name,
    };

    /// <summary>Enumerates the local value descriptions for the Run.</summary>
    /// <param name="item">The pending Run.</param>
    /// <returns>The property names and values.</returns>
    private static string EnumeratePhysicalValues(Run item)
    {
        var enumerator = item.GetLocalValueEnumerator();
        var entries = new List<string>();
        while (enumerator.MoveNext())
        {
            entries.Add($"{enumerator.Current.Property.Name}/{DescribePhysicalValue(enumerator.Current.Value)}");
        }

        return string.Join(';', entries);
    }

    /// <summary>Provides a mutable binding source for physical edits.</summary>
    public sealed class PhysicalEditModel
    {
        /// <summary>Gets or sets the binding value.</summary>
        public string Value { get; set; } = "S";
    }

    /// <summary>Records the interrupted attachment, physical edits, and detached read.</summary>
    private sealed class PhysicalEditObservation
    {
        /// <summary>The host of the interrupted insertion.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternate recovery destination.</summary>
        private readonly Span _span = new();

        /// <summary>The pending Run.</summary>
        private readonly Run _item;

        /// <summary>The requested detached read.</summary>
        private readonly PhysicalEditProbe _probe;

        /// <summary>Whether to recover into the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>The expected initial exception.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>Whether the initial callback occurred.</summary>
        private bool _initial;

        /// <summary>Whether the detached callback was observed.</summary>
        private bool _probed;

        /// <summary>The detached read result.</summary>
        private string _result = string.Empty;

        /// <summary>Initializes a new instance of the <see cref="PhysicalEditObservation"/> class.</summary>
        /// <param name="source">The initial text source.</param>
        /// <param name="probe">The detached read.</param>
        /// <param name="sameSpan">Whether to recover into the Span.</param>
        internal PhysicalEditObservation(PhysicalEditSource source, PhysicalEditProbe probe, bool sameSpan)
        {
            _probe = probe;
            _sameSpan = sameSpan;
            _host.Inlines.Add(_span);
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = CreatePhysicalItem(source);
        }

        /// <summary>Captures the initial failure, physical edits, and later recovery.</summary>
        /// <returns>The observed callback and parent state.</returns>
        internal (bool InitialFailure, bool Probed, string Result, bool ParentMatches) Capture()
        {
            var initialFailure = false;
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler handler = (_, _) => HostChanged();
            descriptor.AddValueChanged(_host, handler);
            try
            {
                try
                {
                    _host.Inlines.Add(_item);
                }
                catch (Exception error)
                {
                    initialFailure = ReferenceEquals(error, _failure);
                }

                _ = _item.ContentStart.DeleteTextInRun(1);
                _item.ContentStart.InsertTextInRun("X");
                _ = new TextRange(_item.ContentStart, _item.ContentEnd);
                if (_sameSpan)
                {
                    _span.Inlines.Add(_item);
                }
                else
                {
                    _host.Inlines.Add(_item);
                }
            }
            finally
            {
                descriptor.RemoveValueChanged(_host, handler);
            }

            return (initialFailure, _probed, _result, ReferenceEquals(_item.Parent, _sameSpan ? (object)_span : _host));
        }

        /// <summary>Throws for initial publication and probes once during recovery detachment.</summary>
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
                _result = _probe switch
                {
                    PhysicalEditProbe.Text => _item.Text,
                    PhysicalEditProbe.Local => DescribePhysicalValue(_item.ReadLocalValue(Run.TextProperty)),
                    PhysicalEditProbe.Enumerator => EnumeratePhysicalValues(_item),
                    _ => throw new ArgumentOutOfRangeException(nameof(_probe)),
                };
            }
            catch (Exception error)
            {
                _result = error.GetType().Name;
            }
        }
    }
}
