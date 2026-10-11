// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks fresh and saved pointers during interrupted inline recovery.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The native default font size.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>The font size accepted before the detached setter throws.</summary>
    private const double ChangedFontSize = 15;

    /// <summary>The invalid font size used for validation preflight.</summary>
    private const double InvalidFontSize = -1;

    /// <summary>The initial run text.</summary>
    private const string InitialText = "S";

    /// <summary>The marker returned if a detached setter unexpectedly completes.</summary>
    private const string SetterReturned = "returned";

    /// <summary>Identifies one getter or saved-pointer observation during recovery.</summary>
    public enum DetachedGetter
    {
        /// <summary>Reads Run.Text.</summary>
        RunText,

        /// <summary>Reads ContentStart.</summary>
        ContentStart,

        /// <summary>Reads ContentEnd.</summary>
        ContentEnd,

        /// <summary>Reads ElementStart.</summary>
        ElementStart,

        /// <summary>Reads ElementEnd.</summary>
        ElementEnd,

        /// <summary>Constructs a fresh content range.</summary>
        FreshRange,

        /// <summary>Reads the saved start pointer's parent.</summary>
        SavedParent,

        /// <summary>Reads the saved start pointer's forward context.</summary>
        SavedForward,

        /// <summary>Constructs and reads a range from saved pointers.</summary>
        SavedRange,

        /// <summary>Reads the effective FontSize.</summary>
        FontSize,

        /// <summary>Reads the local FontSize value.</summary>
        FontLocal,

        /// <summary>Reads the public logical parent.</summary>
        Parent,

        /// <summary>Reads the public Name.</summary>
        Name,

        /// <summary>Sets Run.Text.</summary>
        SetText,

        /// <summary>Sets the Text dependency property.</summary>
        SetTextValue,

        /// <summary>Sets the current Text value.</summary>
        SetCurrentText,

        /// <summary>Clears the Text dependency property.</summary>
        ClearText,

        /// <summary>Sets the FontSize dependency property.</summary>
        SetFontSize,

        /// <summary>Assigns the already effective Text through its CLR property.</summary>
        SameText,

        /// <summary>Assigns the already effective Text through SetValue.</summary>
        SameTextValue,

        /// <summary>Assigns the already effective Text through SetCurrentValue.</summary>
        SameCurrentText,

        /// <summary>Assigns the effective FontSize as a local value.</summary>
        SameFontValue,

        /// <summary>Assigns the effective FontSize as a current value.</summary>
        SameCurrentFont,

        /// <summary>Clears an unset FontSize local value.</summary>
        ClearUnsetFont,

        /// <summary>Assigns the default Name value.</summary>
        SameName,

        /// <summary>Assigns null Text.</summary>
        NullText,

        /// <summary>Attempts an invalid FontSize.</summary>
        InvalidFont,

        /// <summary>Attempts a FontSize of the wrong type.</summary>
        InvalidFontType,

        /// <summary>Attempts to set a null dependency property.</summary>
        NullProperty,

        /// <summary>Attempts to set a read-only dependency property.</summary>
        ReadOnlyProperty,
    }

    /// <summary>Gets native detached-root getter and saved-pointer cases.</summary>
    /// <returns>The root kind, target kind, destination, probe, and expected result.</returns>
    public static IEnumerable<(bool Wrapped, bool Descendant, bool SameSpan, DetachedGetter Getter, string Expected)> DetachedGetterCases()
    {
        var fresh = new[] { DetachedGetter.ContentStart, DetachedGetter.ContentEnd, DetachedGetter.ElementStart, DetachedGetter.ElementEnd, DetachedGetter.FreshRange };
        foreach (var sameSpan in new[] { false, true })
        {
            yield return (false, false, sameSpan, DetachedGetter.RunText, nameof(InvalidCastException));
            foreach (var getter in fresh)
            {
                yield return (false, false, sameSpan, getter, nameof(InvalidCastException));
            }

            foreach (var saved in SavedGetterCases(false, false, sameSpan))
            {
                yield return saved;
            }

            yield return (false, false, sameSpan, DetachedGetter.FontSize, "12");
            yield return (false, false, sameSpan, DetachedGetter.FontLocal, bool.TrueString);
            yield return (false, false, sameSpan, DetachedGetter.Parent, "null");
            yield return (false, false, sameSpan, DetachedGetter.Name, string.Empty);
            foreach (var setter in new[] { DetachedGetter.SetText, DetachedGetter.SetTextValue, DetachedGetter.SetCurrentText, DetachedGetter.ClearText, DetachedGetter.SetFontSize })
            {
                yield return (false, false, sameSpan, setter, nameof(InvalidCastException));
            }

            foreach (var operation in DetachedPreflightCases(sameSpan))
            {
                yield return operation;
            }
        }

        foreach (var descendant in new[] { false, true })
        {
            foreach (var getter in fresh)
            {
                yield return (true, descendant, false, getter, nameof(InvalidCastException));
            }

            foreach (var saved in SavedGetterCases(true, descendant, false))
            {
                yield return saved;
            }
        }
    }

    /// <summary>Matches native fresh getter failures while previously saved pointers remain readable.</summary>
    /// <param name="wrapped">Whether the pending item is a Span containing a Run.</param>
    /// <param name="descendant">Whether to probe the Span's Run instead of the Span.</param>
    /// <param name="sameSpan">Whether to recover the Run into an existing Span.</param>
    /// <param name="getter">The getter or saved-pointer operation.</param>
    /// <param name="expected">The native result or exception type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DetachedGetterCases))]
    public async Task DetachedRecoveryGettersMatchNative(bool wrapped, bool descendant, bool sameSpan, DetachedGetter getter, string expected)
    {
        var result = await OnSta(() => new DetachedGetterObservation(wrapped, descendant, sameSpan, getter).Capture());
        await Assert.That(result.InitialFailure).IsTrue();
        await Assert.That(result.Probed).IsTrue();
        await Assert.That(result.Result).IsEqualTo(expected);
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.ParentMatches).IsTrue();
        await Assert.That(result.FinalText).IsEqualTo(ExpectedFinalText(getter));
        await Assert.That(result.HostText).IsEqualTo(InitialText);
        await Assert.That(result.FontSize).IsEqualTo(getter == DetachedGetter.SetFontSize ? ChangedFontSize : DefaultFontSize);
        await Assert.That(result.FontLocalUnset).IsEqualTo(getter is not (DetachedGetter.SetFontSize or DetachedGetter.SameFontValue));
        await Assert.That(result.ErrorParameter).IsEqualTo(getter == DetachedGetter.NullProperty ? "dp" : null);
    }

    /// <summary>Returns the text retained after a detached property operation.</summary>
    /// <param name="getter">The observed operation.</param>
    /// <returns>The native final text.</returns>
    private static string ExpectedFinalText(DetachedGetter getter) => getter switch
    {
        DetachedGetter.SetText or DetachedGetter.SetTextValue or DetachedGetter.SetCurrentText => "Q",
        DetachedGetter.ClearText or DetachedGetter.NullText => string.Empty,
        _ => InitialText,
    };

    /// <summary>Gets native no-op and validation-order cases for a detached Run.</summary>
    /// <param name="sameSpan">Whether the Run recovers into an existing Span.</param>
    /// <returns>The operation and its native result.</returns>
    private static IEnumerable<(bool Wrapped, bool Descendant, bool SameSpan, DetachedGetter Getter, string Expected)> DetachedPreflightCases(bool sameSpan)
    {
        foreach (var operation in new[] { DetachedGetter.SameText, DetachedGetter.SameTextValue, DetachedGetter.SameCurrentText, DetachedGetter.SameFontValue, DetachedGetter.NullText })
        {
            yield return (false, false, sameSpan, operation, nameof(InvalidCastException));
        }

        foreach (var operation in new[] { DetachedGetter.SameCurrentFont, DetachedGetter.ClearUnsetFont, DetachedGetter.SameName })
        {
            yield return (false, false, sameSpan, operation, SetterReturned);
        }

        yield return (false, false, sameSpan, DetachedGetter.InvalidFont, nameof(ArgumentException));
        yield return (false, false, sameSpan, DetachedGetter.InvalidFontType, nameof(ArgumentException));
        yield return (false, false, sameSpan, DetachedGetter.NullProperty, nameof(ArgumentNullException));
        yield return (false, false, sameSpan, DetachedGetter.ReadOnlyProperty, nameof(InvalidOperationException));
    }

    /// <summary>Gets representative observations of pointers saved before removal.</summary>
    /// <param name="wrapped">Whether the item is a Span containing a Run.</param>
    /// <param name="descendant">Whether the probed element is the descendant Run.</param>
    /// <param name="sameSpan">Whether the Run is reinserted into the original empty Span.</param>
    /// <returns>The saved-pointer cases.</returns>
    private static IEnumerable<(bool Wrapped, bool Descendant, bool SameSpan, DetachedGetter Getter, string Expected)> SavedGetterCases(
        bool wrapped,
        bool descendant,
        bool sameSpan)
    {
        yield return (wrapped, descendant, sameSpan, DetachedGetter.SavedParent, "TextBlock");
        yield return (wrapped, descendant, sameSpan, DetachedGetter.SavedForward, nameof(TextPointerContext.None));
        yield return (wrapped, descendant, sameSpan, DetachedGetter.SavedRange, string.Empty);
    }

    /// <summary>Confirms a fresh pointer was returned without evaluating unrelated state.</summary>
    /// <param name="pointer">The returned pointer.</param>
    /// <returns>A success marker.</returns>
    private static string Describe(TextPointer pointer) => pointer is null ? "null" : "pointer";

    /// <summary>Records a detached-root getter during same-host recovery.</summary>
    private sealed class DetachedGetterObservation
    {
        /// <summary>The host being recovered.</summary>
        private readonly TextBlock _host = new();

        /// <summary>The empty Span used as an alternate destination.</summary>
        private readonly Span _destination = new();

        /// <summary>The run being inserted or wrapped.</summary>
        private readonly Run _run = new(InitialText);

        /// <summary>The interrupted root inline.</summary>
        private readonly Inline _item;

        /// <summary>The element whose getter is observed.</summary>
        private readonly TextElement _target;

        /// <summary>The exact initial callback failure.</summary>
        private readonly InvalidOperationException _failure = new("callback");

        /// <summary>The requested getter operation.</summary>
        private readonly DetachedGetter _getter;

        /// <summary>Whether to recover the Run into an existing Span.</summary>
        private readonly bool _sameSpan;

        /// <summary>The start pointer saved before removal.</summary>
        private TextPointer? _savedStart;

        /// <summary>The end pointer saved before removal.</summary>
        private TextPointer? _savedEnd;

        /// <summary>Whether the initial callback has fired.</summary>
        private bool _initial;

        /// <summary>Whether the detached phase was observed.</summary>
        private bool _probed;

        /// <summary>The detached getter result.</summary>
        private string _result = string.Empty;

        /// <summary>The parameter name from a validation exception.</summary>
        private string? _errorParameter;

        /// <summary>Initializes a new instance of the <see cref="DetachedGetterObservation"/> class.</summary>
        /// <param name="wrapped">Whether the pending root is a Span.</param>
        /// <param name="descendant">Whether to inspect its descendant Run.</param>
        /// <param name="sameSpan">Whether the Run recovers into an existing Span.</param>
        /// <param name="getter">The getter operation.</param>
        internal DetachedGetterObservation(bool wrapped, bool descendant, bool sameSpan, DetachedGetter getter)
        {
            _sameSpan = sameSpan;
            _getter = getter;
            if (!wrapped)
            {
                _host.Inlines.Add(_destination);
            }

            _host.Measure(new(LayoutExtent, LayoutExtent));
            _host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            _item = wrapped ? new Span(_run) : _run;
            _target = wrapped && !descendant ? _item : _run;
        }

        /// <summary>Observes the initial interruption and detached recovery callback.</summary>
        /// <returns>The result and ownership checks.</returns>
        internal (bool InitialFailure, bool Probed, string Result, bool Recovered, bool ParentMatches,
            string FinalText, string HostText, double FontSize, bool FontLocalUnset, string? ErrorParameter) Capture()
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

                _savedStart ??= _target.ContentStart;
                _savedEnd ??= _target.ContentEnd;
                if (_sameSpan)
                {
                    _destination.Inlines.Add(_run);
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

            var expectedParent = _sameSpan ? (object)_destination : _host;
            var fontUnset = ReferenceEquals(_run.ReadLocalValue(TextElement.FontSizeProperty), DependencyProperty.UnsetValue);
            return (initialFailure, _probed, _result, recovered, ReferenceEquals(_item.Parent, expectedParent), _run.Text, _host.Text, _run.FontSize, fontUnset, _errorParameter);
        }

        /// <summary>Throws on initial publication and probes once while the pending item is detached.</summary>
        private void HostChanged()
        {
            if (!_initial)
            {
                _initial = true;
                if (_item is Span)
                {
                    _savedStart = _target.ContentStart;
                    _savedEnd = _target.ContentEnd;
                }

                throw _failure;
            }

            if (_probed || _host.Inlines.Contains(_item) || _destination.Inlines.Contains(_item))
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
                _errorParameter = (error as ArgumentException)?.ParamName;
            }
        }

        /// <summary>Executes a fresh getter or an operation on previously saved pointers.</summary>
        /// <returns>The observed result.</returns>
        private string Probe() => _getter switch
        {
            DetachedGetter.RunText => _run.Text,
            DetachedGetter.ContentStart => Describe(_target.ContentStart),
            DetachedGetter.ContentEnd => Describe(_target.ContentEnd),
            DetachedGetter.ElementStart => Describe(_target.ElementStart),
            DetachedGetter.ElementEnd => Describe(_target.ElementEnd),
            DetachedGetter.FreshRange => new TextRange(_target.ContentStart, _target.ContentEnd).Text,
            DetachedGetter.SavedParent => _savedStart!.Parent?.GetType().Name ?? "null",
            DetachedGetter.SavedForward => _savedStart!.GetPointerContext(LogicalDirection.Forward).ToString(),
            DetachedGetter.SavedRange => new TextRange(_savedStart!, _savedEnd!).Text,
            DetachedGetter.FontSize => _run.FontSize.ToString(CultureInfo.InvariantCulture),
            DetachedGetter.FontLocal => ReferenceEquals(_run.ReadLocalValue(TextElement.FontSizeProperty), DependencyProperty.UnsetValue).ToString(),
            DetachedGetter.Parent => _run.Parent?.GetType().Name ?? "null",
            DetachedGetter.Name => _run.Name,
            DetachedGetter.SetText => SetText(),
            DetachedGetter.SetTextValue => SetTextValue(),
            DetachedGetter.SetCurrentText => SetCurrentText(),
            DetachedGetter.ClearText => ClearText(),
            DetachedGetter.SetFontSize => SetFontSize(),
            DetachedGetter.SameText => SetSameText(),
            DetachedGetter.SameTextValue => SetSameTextValue(),
            DetachedGetter.SameCurrentText => SetSameCurrentText(),
            DetachedGetter.SameFontValue => SetSameFontValue(),
            DetachedGetter.SameCurrentFont => SetSameCurrentFont(),
            DetachedGetter.ClearUnsetFont => ClearUnsetFont(),
            DetachedGetter.SameName => SetSameName(),
            DetachedGetter.NullText => SetNullText(),
            DetachedGetter.InvalidFont => SetInvalidFont(),
            DetachedGetter.InvalidFontType => SetInvalidFontType(),
            DetachedGetter.NullProperty => SetNullProperty(),
            DetachedGetter.ReadOnlyProperty => SetReadOnlyProperty(),
            _ => throw new ArgumentOutOfRangeException(nameof(_getter)),
        };

        /// <summary>Sets the run's text while detached.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetText()
        {
            _run.Text = "Q";
            return SetterReturned;
        }

        /// <summary>Sets the run's Text property while detached.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetTextValue()
        {
            _run.SetValue(Run.TextProperty, "Q");
            return SetterReturned;
        }

        /// <summary>Sets the run's current Text value while detached.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetCurrentText()
        {
            _run.SetCurrentValue(Run.TextProperty, "Q");
            return SetterReturned;
        }

        /// <summary>Clears the run's Text property while detached.</summary>
        /// <returns>A success marker if the clear returns.</returns>
        private string ClearText()
        {
            _run.ClearValue(Run.TextProperty);
            return SetterReturned;
        }

        /// <summary>Sets the run's FontSize property while detached.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetFontSize()
        {
            _run.SetValue(TextElement.FontSizeProperty, ChangedFontSize);
            return SetterReturned;
        }

        /// <summary>Assigns the already effective CLR Text value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameText()
        {
            _run.Text = InitialText;
            return SetterReturned;
        }

        /// <summary>Assigns the already effective Text local value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameTextValue()
        {
            _run.SetValue(Run.TextProperty, InitialText);
            return SetterReturned;
        }

        /// <summary>Assigns the already effective current Text value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameCurrentText()
        {
            _run.SetCurrentValue(Run.TextProperty, InitialText);
            return SetterReturned;
        }

        /// <summary>Assigns the effective FontSize as a local value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameFontValue()
        {
            _run.SetValue(TextElement.FontSizeProperty, DefaultFontSize);
            return SetterReturned;
        }

        /// <summary>Assigns the effective FontSize as a current value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameCurrentFont()
        {
            _run.SetCurrentValue(TextElement.FontSizeProperty, DefaultFontSize);
            return SetterReturned;
        }

        /// <summary>Clears an unset FontSize local value.</summary>
        /// <returns>A success marker if the clear returns.</returns>
        private string ClearUnsetFont()
        {
            _run.ClearValue(TextElement.FontSizeProperty);
            return SetterReturned;
        }

        /// <summary>Assigns the default Name value.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetSameName()
        {
            _run.SetValue(FrameworkContentElement.NameProperty, string.Empty);
            return SetterReturned;
        }

        /// <summary>Assigns null Text.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetNullText()
        {
            _run.Text = null!;
            return SetterReturned;
        }

        /// <summary>Attempts to assign an invalid FontSize.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetInvalidFont()
        {
            _run.SetValue(TextElement.FontSizeProperty, InvalidFontSize);
            return SetterReturned;
        }

        /// <summary>Attempts to assign a FontSize of the wrong type.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetInvalidFontType()
        {
            _run.SetValue(TextElement.FontSizeProperty, "oops");
            return SetterReturned;
        }

        /// <summary>Attempts to set a null dependency property.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetNullProperty()
        {
            _run.SetValue((DependencyProperty)null!, "x");
            return SetterReturned;
        }

        /// <summary>Attempts to set a read-only dependency property.</summary>
        /// <returns>A success marker if the setter returns.</returns>
        private string SetReadOnlyProperty()
        {
            _run.SetValue(ButtonBase.IsPressedProperty, true);
            return SetterReturned;
        }
    }
}
