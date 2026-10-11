// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides independently observable exact accessors and conflicting named members.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>The conflicting named property's distinct value.</summary>
    private const string ShadowText = "shadow";

    /// <summary>Exposes fixture evidence without using a property whose name matches the injected accessor.</summary>
    private interface IExactSource
    {
        /// <summary>Gets the injected accessor identity.</summary>
        object Accessor { get; }

        /// <summary>Gets or sets the storage selected by the injected accessor.</summary>
        int Actual { get; set; }

        /// <summary>Gets the number of erroneous writes to the conflicting property.</summary>
        int DecoyWrites { get; }

        /// <summary>Gets the remaining actual event subscriptions.</summary>
        int Subscribers { get; }
    }

    /// <summary>Deliberately has no CLR wrapper or conventional field for the registered Number property.</summary>
    private sealed class DependencySource : DependencyObject, IExactSource
    {
        /// <summary>The exact dependency-property identity.</summary>
        internal static readonly DependencyProperty ExactProperty = DependencyProperty.RegisterAttached(nameof(Number), typeof(int), typeof(DependencySource), new(Initial));

        /// <inheritdoc/>
        public object Accessor => ExactProperty;

        /// <inheritdoc/>
        public int Actual
        {
            get => (int)GetValue(ExactProperty);
            set => SetValue(ExactProperty, value);
        }

        /// <summary>Gets or sets a conflicting CLR property that must never be selected.</summary>
        public string Number
        {
            get;
            set
            {
                field = value;
                DecoyWrites++;
            }
        } = ShadowText;

        /// <inheritdoc/>
        public int DecoyWrites { get; private set; }

        /// <inheritdoc/>
        public int Subscribers => 0;
    }

    /// <summary>Declares the exact nonvirtual property selected by a PropertyInfo.</summary>
    private class PropertySource : INotifyPropertyChanged
    {
        /// <summary>The actual registered listeners.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        /// <summary>Gets or sets the actual property hidden by a more derived member.</summary>
        public int Number
        {
            get;
            set
            {
                field = value;
                _changed?.Invoke(this, new(nameof(Number)));
            }
        } = Initial;

        /// <summary>Gets the number of actual retained listeners.</summary>
        internal int ListenerCount => _changed?.GetInvocationList().Length ?? 0;
    }

    /// <summary>Conflicts with the exact PropertyInfo by introducing a same-named string property.</summary>
    private sealed class ShadowSource : PropertySource, IExactSource
    {
        /// <inheritdoc/>
        public object Accessor => typeof(PropertySource).GetProperty(nameof(PropertySource.Number))!;

        /// <inheritdoc/>
        public int Actual
        {
            get => base.Number;
            set => base.Number = value;
        }

        /// <summary>Gets or sets the unrelated derived member.</summary>
        public new string Number
        {
            get;
            set
            {
                field = value;
                DecoyWrites++;
            }
        } = ShadowText;

        /// <inheritdoc/>
        public int DecoyWrites { get; private set; }

        /// <inheritdoc/>
        public int Subscribers => ListenerCount;
    }

    /// <summary>Stores a value available only through a supplied descriptor, with observable add/remove callbacks.</summary>
    private sealed class DescriptorSource : IExactSource
    {
        /// <summary>The actual descriptor listeners.</summary>
        private EventHandler? _changed;

        /// <summary>Raises the descriptor's genuine change event.</summary>
        internal event EventHandler? Changed
        {
            add
            {
                _changed += value;
                var callback = Adding;
                Adding = null;
                callback?.Invoke();
            }

            remove
            {
                _changed -= value;
                var callback = Removing;
                Removing = null;
                callback?.Invoke();
            }
        }

        /// <inheritdoc/>
        public object Accessor { get; } = new NumberDescriptor(false);

        /// <inheritdoc/>
        public int Actual
        {
            get;
            set
            {
                field = value;
                _changed?.Invoke(this, EventArgs.Empty);
            }
        } = Initial;

        /// <summary>Gets or sets the unrelated CLR name match.</summary>
        public string Number
        {
            get;
            set
            {
                field = value;
                DecoyWrites++;
            }
        } = ShadowText;

        /// <inheritdoc/>
        public int DecoyWrites { get; private set; }

        /// <inheritdoc/>
        public int Subscribers => _changed?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets an application callback from an exact descriptor read.</summary>
        internal Action? Reading { get; set; }

        /// <summary>Gets or sets an application callback from a genuine descriptor subscription.</summary>
        internal Action? Adding { get; set; }

        /// <summary>Gets or sets an application callback from a genuine descriptor unsubscription.</summary>
        internal Action? Removing { get; set; }

        /// <summary>Reads the independently stored value after one application callback.</summary>
        /// <returns>The actual descriptor value.</returns>
        internal int Read()
        {
            var callback = Reading;
            Reading = null;
            callback?.Invoke();
            return Actual;
        }
    }

    /// <summary>Supplies a real descriptor whose name intentionally matches a different CLR property.</summary>
    /// <param name="readOnly">Whether the descriptor rejects reflective binding.</param>
    /// <param name="offset">The distinguishable projection owned by this descriptor identity.</param>
    private sealed class NumberDescriptor(bool readOnly, int offset = 0) : PropertyDescriptor("Number", null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(DescriptorSource);

        /// <inheritdoc/>
        public override bool IsReadOnly => readOnly;

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override bool SupportsChangeEvents => true;

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override object GetValue(object? component) => ((DescriptorSource)component!).Read() + offset;

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => ((DescriptorSource)component!).Actual = (int)value! - offset;

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;

        /// <inheritdoc/>
        public override void AddValueChanged(object component, EventHandler handler) => ((DescriptorSource)component).Changed += handler;

        /// <inheritdoc/>
        public override void RemoveValueChanged(object component, EventHandler handler) => ((DescriptorSource)component).Changed -= handler;
    }

    /// <summary>Exposes genuine readonly dependency-property and nonpublic CLR setter identities.</summary>
    private sealed class ReadOnlySource : DependencyObject
    {
        /// <summary>The readable readonly dependency property.</summary>
        internal static readonly DependencyProperty ReadOnlyProperty = DependencyProperty.RegisterAttachedReadOnly(
            "ReadOnlyNumber",
            typeof(int),
            typeof(ReadOnlySource),
            new(Initial)).DependencyProperty;

        /// <summary>Gets the value whose private setter is unavailable to reflective binding.</summary>
        public int Number { get; private set; } = Initial;

        /// <summary>Writes through the genuine private setter from authorized owner code.</summary>
        /// <param name="value">The owner-selected value.</param>
        internal void Assign(int value) => Number = value;
    }
}
