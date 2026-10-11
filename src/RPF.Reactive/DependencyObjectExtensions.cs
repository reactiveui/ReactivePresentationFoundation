// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Observes effective dependency-property values on either UI implementation.</summary>
public static class DependencyObjectExtensions
{
    /// <summary>Extension members for dependency objects.</summary>
    /// <param name="source">The dependency object.</param>
    extension(DependencyObject source)
    {
        /// <summary>Observes the current value followed by effective value changes.</summary>
        /// <param name="property">The dependency property.</param>
        /// <returns>The current value and subsequent changes.</returns>
        public IObservable<object?> ObserveValue(DependencyProperty property)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(property);
#if WINDOWS
            return new AnonymousSignal<object?>(observer =>
            {
                source.VerifyAccess();
                var target = new PropertyObserver();
                try
                {
                    _ = System.Windows.Data.BindingOperations.SetBinding(target, PropertyObserver.ValueProperty, new System.Windows.Data.Binding
                    {
                        Source = source,
                        Path = new(property),
                        Mode = System.Windows.Data.BindingMode.OneWay,
                    });
                    target.Observer = observer;
                    observer.OnNext(source.GetValue(property));
                }
                catch
                {
                    target.Detach();
                    throw;
                }

                return new ActionDisposable(target.Detach);
            });
#else
            return source.ObserveValue(property);
#endif
        }
    }

#if WINDOWS
    /// <summary>Keeps each native property's change tracking on its owner dispatcher.</summary>
    private sealed class PropertyObserver : DependencyObject
    {
        /// <summary>The observed effective value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(object),
            typeof(PropertyObserver),
            new(null, static (target, args) => ((PropertyObserver)target).Observer?.OnNext(args.NewValue)));

        /// <summary>Gets or sets the observer after the binding's initial transfer.</summary>
        internal IObserver<object?>? Observer { get; set; }

        /// <summary>Stops delivery and releases the source binding.</summary>
        internal void Detach()
        {
            VerifyAccess();
            Observer = null;
            System.Windows.Data.BindingOperations.ClearBinding(this, ValueProperty);
        }
    }
#endif
}
