// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !RPF_NATIVE_ORACLE
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the existing RPF GetValueCore extension point during inline recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>Allows a derived Run to handle Text without calling the base value provider.</summary>
    /// <param name="sameSpan">Whether recovery targets an existing Span.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedRecoveryHonorsDerivedGetValueCoreOverride(bool sameSpan)
    {
        var result = await OnSta(() => new OverrideObservation(sameSpan).Capture());
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.Value).IsEqualTo(OverrideRun.OverrideValue);
        await Assert.That(result.OverrideCalls).IsEqualTo(1);
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
    }

    /// <summary>Observes GetValue while the interrupted inline is temporarily detached.</summary>
    private sealed class OverrideObservation
    {
        /// <summary>The original TextBlock.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The alternate same-host Span.</summary>
        private readonly Span _span = new();

        /// <summary>The pending derived Run.</summary>
        private readonly OverrideRun _item = new();

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("initial callback");

        /// <summary>Whether recovery targets the Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>Whether the initial callback has fired.</summary>
        private bool _initial;

        /// <summary>Whether the detached phase was observed.</summary>
        private bool _probed;

        /// <summary>The observed GetValue result or exception type.</summary>
        private string _value = string.Empty;

        /// <summary>The number of calls made by the detached GetValue operation.</summary>
        private int _overrideCalls;

        /// <summary>Initializes a new instance of the <see cref="OverrideObservation"/> class.</summary>
        /// <param name="sameSpan">Whether recovery targets the Span.</param>
        internal OverrideObservation(bool sameSpan)
        {
            _sameSpan = sameSpan;
            _host.Inlines.Add(_span);
            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item.Text = "S";
        }

        /// <summary>Captures the interruption, override invocation, and final ownership.</summary>
        /// <returns>The observed result.</returns>
        internal (bool InitialFailure, bool Probed, string Value, int OverrideCalls, bool Recovered, bool ParentMatches) Capture()
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler handler = (_, _) => HostChanged();
            descriptor.AddValueChanged(_host, handler);
            var initialFailure = false;
            var recovered = false;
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

                _item.OverrideText = true;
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
            return (initialFailure, _probed, _value, _overrideCalls, recovered, ReferenceEquals(_item.Parent, parent));
        }

        /// <summary>Throws on initial attachment and invokes the override while detached.</summary>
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
            var before = _item.OverrideCalls;
            try
            {
                _value = (string)_item.GetValue(Run.TextProperty);
            }
            catch (Exception error)
            {
                _value = error.GetType().Name;
            }

            _overrideCalls = _item.OverrideCalls - before;
        }
    }

    /// <summary>Handles Text through the RPF virtual GetValueCore extension point.</summary>
    private sealed class OverrideRun : Run
    {
        /// <summary>The value returned by the custom Text provider.</summary>
        internal const string OverrideValue = "custom Text value";

        /// <summary>Gets or sets whether to bypass the base Text provider.</summary>
        internal bool OverrideText { get; set; }

        /// <summary>Gets the number of Text override invocations.</summary>
        internal int OverrideCalls { get; private set; }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            if (!OverrideText || dp != TextProperty)
            {
                return base.GetValueCore(dp);
            }

            OverrideCalls++;
            return OverrideValue;
        }
    }
}
#endif
