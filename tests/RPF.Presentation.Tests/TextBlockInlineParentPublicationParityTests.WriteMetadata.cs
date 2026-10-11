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

/// <summary>Checks derived Text metadata and observer publication during recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The initial text.</summary>
    private const string MetadataInitialText = "S";

    /// <summary>The replacement text.</summary>
    private const string MetadataReplacementText = "Q";

    /// <summary>Identifies a changed Text operation.</summary>
    public enum MetadataTextWrite
    {
        /// <summary>Assigns the CLR Text property.</summary>
        Clr,

        /// <summary>Assigns the dependency-property local value.</summary>
        SetValue,

        /// <summary>Assigns the dependency-property current value.</summary>
        SetCurrentValue,

        /// <summary>Clears the dependency-property local value.</summary>
        ClearValue,
    }

    /// <summary>Gets detached changed-Text operations and recovery destinations.</summary>
    /// <returns>The write operation and destination combinations.</returns>
    public static IEnumerable<(MetadataTextWrite Operation, bool SameSpan)> MetadataWriteCases()
    {
        foreach (var operation in Enum.GetValues<MetadataTextWrite>())
        {
            yield return (operation, false);
            yield return (operation, true);
        }
    }

    /// <summary>Commits a detached Text write without invoking derived metadata or observers.</summary>
    /// <param name="operation">The changed Text write.</param>
    /// <param name="sameSpan">Whether the Run recovers into the original Span.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(MetadataWriteCases))]
    public async Task DetachedChangedTextSuppressesMetadataAndObservers(MetadataTextWrite operation, bool sameSpan)
    {
        var result = await OnSta(() => new MetadataWriteObservation(operation, sameSpan).Capture());
        var cleared = operation == MetadataTextWrite.ClearValue;
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.ProbeException).IsEqualTo(nameof(InvalidCastException));
        await Assert.That(result.MetadataDuring).IsEqualTo(0);
        await Assert.That(result.DescriptorDuring).IsEqualTo(0);
        await Assert.That(result.TypedDuring).IsEqualTo(0);
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
        await Assert.That(result.Text).IsEqualTo(cleared ? string.Empty : MetadataReplacementText);
        await Assert.That(result.HostText).IsEqualTo(MetadataInitialText);
        await Assert.That(result.LocalUnset).IsEqualTo(cleared);
        await Assert.That(result.LocalText).IsEqualTo(cleared ? null : MetadataReplacementText);
    }

    /// <summary>Publishes derived metadata and descriptor notifications for an ordinary attached write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedChangedTextStillPublishesMetadataAndObservers()
    {
        var result = await OnSta(MetadataWriteObservation.CaptureOrdinaryWrite);
        await Assert.That(result.Text).IsEqualTo(MetadataReplacementText);
        await Assert.That(result.Metadata).IsGreaterThan(0);
        await Assert.That(result.Descriptor).IsGreaterThan(0);
#if !RPF_NATIVE_ORACLE
        await Assert.That(result.Typed).IsGreaterThan(0);
#endif
    }

    /// <summary>Records one derived-run write during interrupted attachment recovery.</summary>
    private sealed class MetadataWriteObservation
    {
        /// <summary>The original inline host.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternate same-host destination.</summary>
        private readonly Span _span = new();

        /// <summary>The Run with an overriding Text metadata callback.</summary>
        private readonly MetadataWriteRun _item = new(MetadataInitialText);

        /// <summary>The exact initial host callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>The requested Text write.</summary>
        private readonly MetadataTextWrite _operation;

        /// <summary>Whether recovery inserts into the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>The number of descriptor notifications.</summary>
        private int _descriptor;

        /// <summary>The number of typed observable notifications.</summary>
        private int _typed;

        /// <summary>Whether the first host callback has fired.</summary>
        private bool _initial;

        /// <summary>Whether the detached phase was observed.</summary>
        private bool _probed;

        /// <summary>The detached exception type.</summary>
        private string _probeException = string.Empty;

        /// <summary>The derived metadata count captured immediately after the write.</summary>
        private int _metadataDuring;

        /// <summary>The descriptor count captured immediately after the write.</summary>
        private int _descriptorDuring;

        /// <summary>The typed observer count captured immediately after the write.</summary>
        private int _typedDuring;

        /// <summary>Initializes a new instance of the <see cref="MetadataWriteObservation"/> class.</summary>
        /// <param name="operation">The changed Text write.</param>
        /// <param name="sameSpan">Whether recovery targets the Span.</param>
        internal MetadataWriteObservation(MetadataTextWrite operation, bool sameSpan)
        {
            _operation = operation;
            _sameSpan = sameSpan;
            _host.Inlines.Add(_span);
            Measure(_host);
        }

        /// <summary>Verifies an attached write still reaches ordinary metadata and observers.</summary>
        /// <returns>The final text and notification counts.</returns>
        internal static (string Text, int Metadata, int Descriptor, int Typed) CaptureOrdinaryWrite()
        {
            var item = new MetadataWriteRun(MetadataInitialText);
            var host = new TextBlock(item);
            Measure(host);
            var descriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(MetadataWriteRun));
            var descriptorCount = 0;
            var typedCount = 0;
            EventHandler handler = (_, _) => descriptorCount++;
            descriptor.AddValueChanged(item, handler);
#if !RPF_NATIVE_ORACLE
            using var subscription = item.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => typedCount++));
#endif
            item.MetadataEvents = 0;
            try
            {
                item.Text = MetadataReplacementText;
            }
            finally
            {
                descriptor.RemoveValueChanged(item, handler);
            }

            return (item.Text, item.MetadataEvents, descriptorCount, typedCount);
        }

        /// <summary>Captures the interruption, write, and final source state.</summary>
        /// <returns>The observed results.</returns>
        internal (bool InitialFailure, bool Probed, string ProbeException, int MetadataDuring, int DescriptorDuring, int TypedDuring,
            bool Recovered, bool ParentMatches, string Text, string HostText, bool LocalUnset, string? LocalText) Capture()
        {
            var hostDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            var textDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(MetadataWriteRun));
            EventHandler hostHandler = (_, _) => HostChanged();
            EventHandler textHandler = (_, _) => _descriptor++;
            hostDescriptor.AddValueChanged(_host, hostHandler);
            textDescriptor.AddValueChanged(_item, textHandler);
#if !RPF_NATIVE_ORACLE
            using var subscription = _item.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => _typed++));
#endif
            var initialFailure = false;
            var recovered = false;
            try
            {
                initialFailure = Attach();
                _item.MetadataEvents = 0;
                _descriptor = 0;
                _typed = 0;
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
                hostDescriptor.RemoveValueChanged(_host, hostHandler);
                textDescriptor.RemoveValueChanged(_item, textHandler);
            }

            var local = _item.ReadLocalValue(Run.TextProperty);
            var localUnset = ReferenceEquals(local, DependencyProperty.UnsetValue);
            var parent = _sameSpan ? (object)_span : _host;
            return (initialFailure, _probed, _probeException, _metadataDuring, _descriptorDuring, _typedDuring,
                recovered, ReferenceEquals(_item.Parent, parent), _item.Text, _host.Text, localUnset, localUnset ? null : (string)local);
        }

        /// <summary>Activates native host text publication.</summary>
        /// <param name="host">The TextBlock to arrange.</param>
        private static void Measure(TextBlock host)
        {
            host.Measure(new(LayoutExtent, LayoutExtent));
            host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        /// <summary>Attempts initial attachment and checks the exact exception instance.</summary>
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

        /// <summary>Runs the changed write while the interrupted Run is detached.</summary>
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
                Write();
            }
            catch (Exception error)
            {
                _probeException = error.GetType().Name;
            }

            _metadataDuring = _item.MetadataEvents;
            _descriptorDuring = _descriptor;
            _typedDuring = _typed;
        }

        /// <summary>Executes the selected changed Text write.</summary>
        private void Write()
        {
            Action write = _operation switch
            {
                MetadataTextWrite.Clr => () => _item.Text = MetadataReplacementText,
                MetadataTextWrite.SetValue => () => _item.SetValue(Run.TextProperty, MetadataReplacementText),
                MetadataTextWrite.SetCurrentValue => () => _item.SetCurrentValue(Run.TextProperty, MetadataReplacementText),
                MetadataTextWrite.ClearValue => () => _item.ClearValue(Run.TextProperty),
                _ => throw new ArgumentOutOfRangeException(nameof(_operation)),
            };
            write();
        }
    }

    /// <summary>Observes derived Text metadata without altering its native value behavior.</summary>
    /// <param name="text">The initial Run text.</param>
    private sealed class MetadataWriteRun(string text) : Run(text)
    {
        /// <summary>Registers the derived Text metadata callback.</summary>
        static MetadataWriteRun() => TextProperty.OverrideMetadata(
            typeof(MetadataWriteRun),
            new FrameworkPropertyMetadata(string.Empty, static (owner, _) => ((MetadataWriteRun)owner).MetadataEvents++));

        /// <summary>Gets or sets the observed metadata callback count.</summary>
        internal int MetadataEvents { get; set; }
    }
}
