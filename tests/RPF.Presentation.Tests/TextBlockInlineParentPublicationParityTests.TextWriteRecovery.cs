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

/// <summary>Checks changed Text writes during interrupted inline recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Identifies the initial Text value source.</summary>
    public enum RecoveryTextSource
    {
        /// <summary>The default empty value.</summary>
        Default,

        /// <summary>The unread constructor-backed value.</summary>
        Deferred,

        /// <summary>An explicit local value.</summary>
        Local,

        /// <summary>An explicit current value.</summary>
        Current,

        /// <summary>A one-way binding.</summary>
        Binding,

        /// <summary>A one-way binding with a current value.</summary>
        BindingCurrent,
    }

    /// <summary>Identifies a changed Text operation.</summary>
    public enum RecoveryTextWrite
    {
        /// <summary>Uses the CLR property setter.</summary>
        Clr,

        /// <summary>Uses SetValue.</summary>
        Local,

        /// <summary>Uses SetCurrentValue.</summary>
        Current,

        /// <summary>Uses ClearValue.</summary>
        Clear,
    }

    /// <summary>Gets native changed-write cases for both recovery destinations.</summary>
    /// <returns>The destination, source, operation, and pre-read combinations.</returns>
    public static IEnumerable<(bool SameSpan, RecoveryTextSource Source, RecoveryTextWrite Write, bool PreRead)> RecoveryTextWriteCases()
    {
        foreach (var sameSpan in new[] { false, true })
        {
            foreach (var source in Enum.GetValues<RecoveryTextSource>())
            {
                foreach (var write in Enum.GetValues<RecoveryTextWrite>())
                {
                    if (source == RecoveryTextSource.Default && write == RecoveryTextWrite.Clear)
                    {
                        continue;
                    }

                    yield return (sameSpan, source, write, false);
                    yield return (sameSpan, source, write, true);
                }
            }
        }
    }

    /// <summary>Retains accepted Text, value source, binding, and callback state after a detached write throws.</summary>
    /// <param name="sameSpan">Whether recovery inserts into an existing Span.</param>
    /// <param name="source">The initial value source.</param>
    /// <param name="write">The changed Text operation.</param>
    /// <param name="preRead">Whether effective Text was read before recovery.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(RecoveryTextWriteCases))]
    public async Task DetachedChangedTextWritesMatchNative(bool sameSpan, RecoveryTextSource source, RecoveryTextWrite write, bool preRead)
    {
        var result = await OnSta(() => new RecoveryTextWriteObservation(sameSpan, source, write, preRead).Capture());
        var expected = ExpectedRecoveryTextWrite(source, write);
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.ProbeResult).IsEqualTo(nameof(InvalidCastException));
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
        await Assert.That(result.Text).IsEqualTo(expected.Text);
        await Assert.That(result.HostText).IsEqualTo(expected.HostText);
#if RPF_NATIVE_ORACLE
        await Assert.That(result.BaseSource).IsEqualTo(expected.BaseSource);
        await Assert.That(result.IsExpression).IsEqualTo(expected.Bound);
        await Assert.That(result.IsCurrent).IsEqualTo(expected.Current);
        await Assert.That(result.IsCoerced).IsEqualTo(expected.Current);
#endif
        await Assert.That(result.Local).IsEqualTo(expected.Local);
        await Assert.That(result.Bound).IsEqualTo(expected.Bound);
        await Assert.That(result.DescriptorCallbacks).IsEqualTo(0);
        await Assert.That(result.TypedCallbacks).IsEqualTo(0);
        await Assert.That(result.AfterWrite).IsTrue();
    }

    /// <summary>Returns native post-write state for a changed Text operation.</summary>
    /// <param name="source">The initial Text source.</param>
    /// <param name="write">The requested operation.</param>
    /// <returns>The expected value-source state.</returns>
    private static (string Text, string HostText, string BaseSource, bool Bound, bool Current, string Local) ExpectedRecoveryTextWrite(
        RecoveryTextSource source,
        RecoveryTextWrite write)
    {
        var host = source switch
        {
            RecoveryTextSource.Default => string.Empty,
            RecoveryTextSource.BindingCurrent => "T",
            _ => "S",
        };
        if (write == RecoveryTextWrite.Clear)
        {
            return (string.Empty, host, "Default", false, false, DetachedUnset);
        }

        if (write is RecoveryTextWrite.Clr or RecoveryTextWrite.Local)
        {
            return ("Q", host, "Local", false, false, "Q");
        }

        var bound = source is RecoveryTextSource.Binding or RecoveryTextSource.BindingCurrent;
        var local = bound || source == RecoveryTextSource.Local;
        return ("Q", host, local ? "Local" : "Default", bound, true, "Q");
    }

    /// <summary>Observes one changed Text operation during the detached recovery phase.</summary>
    private sealed class RecoveryTextWriteObservation
    {
        /// <summary>The original TextBlock.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternate same-host Span.</summary>
        private readonly Span _span = new();

        /// <summary>The pending Run.</summary>
        private readonly Run _item;

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>Whether recovery targets the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>The requested Text operation.</summary>
        private readonly RecoveryTextWrite _write;

        /// <summary>Whether to materialize effective Text before recovery.</summary>
        private readonly bool _preRead;

        /// <summary>Whether the first host callback has fired.</summary>
        private bool _initial;

        /// <summary>Whether the detached phase has been observed.</summary>
        private bool _probed;

        /// <summary>Whether the Text write is being observed.</summary>
        private bool _probing;

        /// <summary>The detached write result.</summary>
        private string _probeResult = string.Empty;

        /// <summary>The number of Text descriptor callbacks during the write.</summary>
        private int _descriptorCallbacks;

        /// <summary>The number of typed Text callbacks during the write.</summary>
        private int _typedCallbacks;

        /// <summary>Initializes a new instance of the <see cref="RecoveryTextWriteObservation"/> class.</summary>
        /// <param name="sameSpan">Whether recovery targets the Span.</param>
        /// <param name="source">The initial Text source.</param>
        /// <param name="write">The requested Text operation.</param>
        /// <param name="preRead">Whether effective Text is read before recovery.</param>
        internal RecoveryTextWriteObservation(bool sameSpan, RecoveryTextSource source, RecoveryTextWrite write, bool preRead)
        {
            _sameSpan = sameSpan;
            _write = write;
            _preRead = preRead;
            _host.Inlines.Add(_span);
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = source == RecoveryTextSource.Deferred ? new Run("S") : new Run();
            InitializeSource(source);
        }

        /// <summary>Captures the interrupted write and final source state.</summary>
        /// <returns>The observed values and callback counts.</returns>
        internal (bool InitialFailure, bool Probed, string ProbeResult, bool Recovered, bool ParentMatches, string Text,
            string HostText, string BaseSource, bool IsExpression, bool IsCurrent, bool IsCoerced, string Local,
            bool Bound, int DescriptorCallbacks, int TypedCallbacks, bool AfterWrite) Capture()
        {
            var hostDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            var textDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
            EventHandler hostHandler = (_, _) => HostChanged();
            EventHandler textHandler = (_, _) => TextChanged();
            hostDescriptor.AddValueChanged(_host, hostHandler);
            textDescriptor.AddValueChanged(_item, textHandler);
#if !RPF_NATIVE_ORACLE
            using var typed = _item.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => TypedChanged()));
#endif
            var initialFailure = false;
            var recovered = false;
            try
            {
                initialFailure = Attach();
                if (_preRead)
                {
                    _ = _item.Text;
                }

                var start = _item.ContentStart;
                var end = _item.ContentEnd;
                _ = new TextRange(start, end);
                Recover();
                recovered = true;
            }
            finally
            {
                hostDescriptor.RemoveValueChanged(_host, hostHandler);
                textDescriptor.RemoveValueChanged(_item, textHandler);
            }

            var result = Result(initialFailure, recovered);
            _item.Text = "Z";
            return (result.InitialFailure, result.Probed, result.ProbeResult, result.Recovered, result.ParentMatches,
                result.Text, result.HostText, result.BaseSource, result.IsExpression, result.IsCurrent, result.IsCoerced,
                result.Local, result.Bound, result.DescriptorCallbacks, result.TypedCallbacks,
                _item.Text == "Z" && _host.Text == "Z" && Equals(_item.ReadLocalValue(Run.TextProperty), "Z")
                && !BindingOperations.IsDataBound(_item, Run.TextProperty));
        }

        /// <summary>Initializes a native Text value source.</summary>
        /// <param name="source">The requested source.</param>
        private void InitializeSource(RecoveryTextSource source)
        {
            if (source == RecoveryTextSource.Local)
            {
                _item.Text = "S";
                return;
            }

            if (source == RecoveryTextSource.Current)
            {
                _item.SetCurrentValue(Run.TextProperty, "S");
                return;
            }

            if (source is not (RecoveryTextSource.Binding or RecoveryTextSource.BindingCurrent))
            {
                return;
            }

            _ = BindingOperations.SetBinding(_item, Run.TextProperty, new Binding(nameof(RecoveryBindingSource.Value))
            {
                Source = new RecoveryBindingSource(),
                Mode = BindingMode.OneWay,
            });
            if (source != RecoveryTextSource.BindingCurrent)
            {
                return;
            }

            _item.SetCurrentValue(Run.TextProperty, "T");
        }

        /// <summary>Attempts initial insertion and checks the exception instance.</summary>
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

        /// <summary>Reinserts into the selected same-host destination.</summary>
        private void Recover()
        {
            if (_sameSpan)
            {
                _span.Inlines.Add(_item);
            }
            else
            {
                _host.Inlines.Add(_item);
            }
        }

        /// <summary>Runs the changed write during the detached host callback.</summary>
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
            _probing = true;
            try
            {
                Write();
                _probeResult = SetterReturned;
            }
            catch (Exception error)
            {
                _probeResult = error.GetType().Name;
            }
            finally
            {
                _probing = false;
            }
        }

        /// <summary>Applies the selected changed Text operation.</summary>
        private void Write()
        {
            Action write = _write switch
            {
                RecoveryTextWrite.Clr => () => _item.Text = "Q",
                RecoveryTextWrite.Local => () => _item.SetValue(Run.TextProperty, "Q"),
                RecoveryTextWrite.Current => () => _item.SetCurrentValue(Run.TextProperty, "Q"),
                RecoveryTextWrite.Clear => () => _item.ClearValue(Run.TextProperty),
                _ => throw new ArgumentOutOfRangeException(nameof(_write)),
            };
            write();
        }

        /// <summary>Counts descriptor callbacks only during the detached write.</summary>
        private void TextChanged()
        {
            if (!_probing)
            {
                return;
            }

            _descriptorCallbacks++;
        }

        /// <summary>Counts typed callbacks only during the detached write.</summary>
        private void TypedChanged()
        {
            if (!_probing)
            {
                return;
            }

            _typedCallbacks++;
        }

        /// <summary>Reads final accepted values and source flags.</summary>
        /// <param name="initialFailure">Whether the initial callback failure propagated.</param>
        /// <param name="recovered">Whether reinsertion completed.</param>
        /// <returns>The observed value-source state.</returns>
        private (bool InitialFailure, bool Probed, string ProbeResult, bool Recovered, bool ParentMatches, string Text,
            string HostText, string BaseSource, bool IsExpression, bool IsCurrent, bool IsCoerced, string Local,
            bool Bound, int DescriptorCallbacks, int TypedCallbacks) Result(bool initialFailure, bool recovered)
        {
            var parent = _sameSpan ? (object)_span : _host;
#if RPF_NATIVE_ORACLE
            var source = DependencyPropertyHelper.GetValueSource(_item, Run.TextProperty);
            var baseSource = source.BaseValueSource.ToString();
            var isExpression = source.IsExpression;
            var isCurrent = source.IsCurrent;
            var isCoerced = source.IsCoerced;
#else
            var baseSource = string.Empty;
            const bool isExpression = false;
            const bool isCurrent = false;
            const bool isCoerced = false;
#endif
            var local = _item.ReadLocalValue(Run.TextProperty);
            var localText = ReferenceEquals(local, DependencyProperty.UnsetValue) ? DetachedUnset : (string)local;
            return (initialFailure, _probed, _probeResult, recovered, ReferenceEquals(_item.Parent, parent), _item.Text,
                _host.Text, baseSource, isExpression, isCurrent, isCoerced,
                localText, BindingOperations.IsDataBound(_item, Run.TextProperty), _descriptorCallbacks, _typedCallbacks);
        }
    }

    /// <summary>Provides the source value for one-way binding cases.</summary>
    private sealed class RecoveryBindingSource
    {
        /// <summary>Gets the source Text value.</summary>
        public string Value => "S";
    }
}
