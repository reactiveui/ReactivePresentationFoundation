// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Supplies real sources and observable target extension callbacks for nonvisual binding tests.</summary>
public sealed partial class NonvisualOneTimeBindingTests
{
    /// <summary>The independently specified initial source base.</summary>
    private const int SourceValue = 7;

    /// <summary>The independently specified initial coerced source result.</summary>
    private const int InitialEffectiveValue = 8;

    /// <summary>The independently specified replacement source base.</summary>
    private const int ReplacementValue = 19;

    /// <summary>The independently specified plain replacement.</summary>
    private const int PlainValue = 23;

    /// <summary>The independently specified prior local input.</summary>
    private const int PreviousValue = 5;

    /// <summary>The independently specified prior raw current input.</summary>
    private const int PreviousCurrentValue = 3;

    /// <summary>The independently specified prior effective result.</summary>
    private const int PreviousEffectiveValue = 6;

    /// <summary>The independently specified prior current result.</summary>
    private const int PreviousCurrentEffectiveValue = 4;

    /// <summary>The independently specified changing coercion offset.</summary>
    private const int ChangedOffset = 2;

    /// <summary>The independently specified prepared fallback input.</summary>
    private const int NextFallbackValue = 9;

    /// <summary>The independently specified prepared fallback result.</summary>
    private const int NextFallbackEffectiveValue = 10;

    /// <summary>The independently specified lower-layer result.</summary>
    private const int LowerEffectiveValue = 11;

    /// <summary>The independently specified newer current input.</summary>
    private const int NewCurrentValue = 13;

    /// <summary>The independently specified newer current result.</summary>
    private const int NewCurrentEffectiveValue = 14;

    /// <summary>The independently specified replacement result.</summary>
    private const int ReplacementEffectiveValue = 20;

    /// <summary>The independently specified refreshed result.</summary>
    private const int RefreshedEffectiveValue = 21;

    /// <summary>The finite number of collection rounds after release frames return.</summary>
    private const int CollectionRounds = 3;

    /// <summary>The finite physical-worker join bound in seconds.</summary>
    private const int ThreadJoinSeconds = 10;

    /// <summary>The number of distinct rejected foreign public operations.</summary>
    private const int ForeignOperationCount = 5;

    /// <summary>The shared nonvisual property.</summary>
    private static readonly DependencyProperty PlainProperty = DependencyProperty.RegisterAttached(
        "NonvisualOneTimeValue",
        typeof(int),
        typeof(NonvisualOneTimeBindingTests),
        new(0));

    /// <summary>Creates an explicitly supported definition.</summary>
    /// <param name="source">The actual source.</param>
    /// <param name="converter">The optional application converter.</param>
    /// <returns>The retained definition.</returns>
    private static Binding Define(ValueSource source, IValueConverter? converter = null) =>
        new(nameof(ValueSource.Number)) { Source = source, Mode = BindingMode.OneTime, Converter = converter };

    /// <summary>Captures the actual first exception without replacing it with an assertion exception.</summary>
    /// <param name="operation">The real public operation.</param>
    /// <returns>The actual exception or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Exposes a genuine producer whose registration counts have a visual positive control.</summary>
    private sealed class ValueSource : INotifyPropertyChanged
    {
        /// <summary>The actual registered handlers.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _changed += value;
            }

            remove
            {
                Removes++;
                _changed -= value;
            }
        }

        /// <summary>Gets the actual path value after invoking one armed application callback.</summary>
        public int Number
        {
            get
            {
                Reads++;
                var callback = Reading;
                Reading = null;
                callback?.Invoke();
                return Value;
            }
        }

        /// <summary>Gets or sets the next source value.</summary>
        internal int Value { get; set; } = SourceValue;

        /// <summary>Gets or sets one application callback during a getter.</summary>
        internal Action? Reading { get; set; }

        /// <summary>Gets the actual getter count.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the actual producer registration count.</summary>
        internal int Adds { get; private set; }

        /// <summary>Gets the actual producer removal count.</summary>
        internal int Removes { get; private set; }

        /// <summary>Raises a real notification after the source value changes.</summary>
        internal void Raise() => _changed?.Invoke(this, new(nameof(Number)));
    }

    /// <summary>Invokes a real application converter without introducing a source-writing mode.</summary>
    /// <param name="convert">The independently authored conversion.</param>
    private sealed class CallbackConverter(Func<object?, object?> convert) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => convert(value);

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            throw new NotSupportedException("OneTime has no reverse transfer.");
    }

    /// <summary>Exposes real raw/effective, metadata and owner-extension boundaries.</summary>
    private sealed class ProjectionTarget : DependencyObject
    {
        /// <summary>The independently registered value with deliberately non-idempotent coercion.</summary>
        internal static readonly DependencyProperty Property = DependencyProperty.Register(
            "ProjectedNonvisualValue",
            typeof(int),
            typeof(ProjectionTarget),
            new(
                0,
                static (owner, change) => ((ProjectionTarget)owner).Changed?.Invoke((int)change.NewValue),
                static (owner, value) => ((ProjectionTarget)owner).Coerce((int)value)));

        /// <summary>Gets or sets an application callback at the mutation guard.</summary>
        internal Action? BeforeMutation { get; set; }

        /// <summary>Gets or sets an application callback in the public getter extension.</summary>
        internal Action? BeforeRead { get; set; }

        /// <summary>Gets or sets an application callback at fallback resolution.</summary>
        internal Action? BeforeFallback { get; set; }

        /// <summary>Gets or sets a callback-free fallback input independently of cached effective storage.</summary>
        internal int? FallbackValue { get; set; }

        /// <summary>Gets the actual fallback resolution count.</summary>
        internal int FallbackReads { get; private set; }

        /// <summary>Gets or sets the real post-write metadata callback.</summary>
        internal Action<int>? Changed { get; set; }

        /// <summary>Gets or sets the original getter failure.</summary>
        internal Exception? ReadFailure { get; set; }

        /// <summary>Gets the last uncoerced input.</summary>
        internal int LastCoerceInput { get; private set; }

        /// <summary>Gets the real metadata coercion invocation count.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Gets or sets independently changing metadata coercion state.</summary>
        internal int CoerceOffset { get; set; } = 1;

        /// <summary>Writes a genuine lower style layer.</summary>
        /// <param name="value">The uncoerced style value.</param>
        internal void WriteStyle(int value) => SetStyleValue(Property, value);

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            var callback = BeforeMutation;
            BeforeMutation = null;
            callback?.Invoke();
            base.VerifyMutationAccess();
        }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, Property))
            {
                var callback = BeforeRead;
                BeforeRead = null;
                callback?.Invoke();
                if (ReadFailure is { } error)
                {
                    throw error;
                }
            }

            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
        {
            if (ReferenceEquals(dependencyProperty, Property))
            {
                FallbackReads++;
                var callback = BeforeFallback;
                BeforeFallback = null;
                callback?.Invoke();
                if (FallbackValue is { } value)
                {
                    return value;
                }
            }

            return base.ResolveFallbackValue(dependencyProperty);
        }

        /// <summary>Changes every input so re-coercing an effective snapshot would be observable.</summary>
        /// <param name="value">The actual uncoerced input.</param>
        /// <returns>The independently specified effective value.</returns>
        private int Coerce(int value)
        {
            CoerceCalls++;
            LastCoerceInput = value;
            return value + CoerceOffset;
        }
    }

    /// <summary>A mutable/frozen target whose clone factory is real but binding support remains deferred.</summary>
    private sealed class FreezableTarget : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezableTarget();
    }

    /// <summary>A real animation-base target which remains outside this admitted slice.</summary>
    private sealed class AnimationTarget : System.Windows.Media.Animation.Animatable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new AnimationTarget();
    }

    /// <summary>Distinguishes a raw child from the currently coerced effective child.</summary>
    private sealed class ChildTarget : DependencyObject
    {
        /// <summary>The independently registered child-valued property.</summary>
        internal static readonly DependencyProperty Property = DependencyProperty.Register(
            "NonvisualPendingChild",
            typeof(SolidColorBrush),
            typeof(ChildTarget),
            new(
                null,
                static (owner, _) => ((ChildTarget)owner).Notifications++,
                static (owner, value) => ((ChildTarget)owner).Coerce(value)));

        /// <summary>Gets or sets the selected effective child.</summary>
        internal SolidColorBrush? Replacement { get; set; }

        /// <summary>Gets the actual uncoerced child identity.</summary>
        internal object? LastInput { get; private set; }

        /// <summary>Gets the actual coercion count.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Gets the actual change/subproperty notifications.</summary>
        internal int Notifications { get; private set; }

        /// <summary>Records the raw child while preserving a distinct effective child.</summary>
        /// <param name="value">The real raw input.</param>
        /// <returns>The configured effective child.</returns>
        private object? Coerce(object? value)
        {
            LastInput = value;
            Coercions++;
            return Replacement ?? value;
        }
    }

    /// <summary>Exposes a child through an actual public path getter.</summary>
    /// <param name="child">The explicit source child.</param>
    private sealed class ChildSource(SolidColorBrush child)
    {
        /// <summary>Gets the actual source child.</summary>
        public SolidColorBrush Child => child;
    }
}
