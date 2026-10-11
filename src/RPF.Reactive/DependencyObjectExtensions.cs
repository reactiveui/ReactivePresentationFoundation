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
                var descriptor = DependencyPropertyDescriptor.FromProperty(property, source.GetType())
                    ?? throw new ArgumentException("The property cannot be observed on this object.", nameof(property));
                EventHandler changed = (_, _) => observer.OnNext(source.GetValue(property));
                descriptor.AddValueChanged(source, changed);
                try
                {
                    observer.OnNext(source.GetValue(property));
                }
                catch
                {
                    descriptor.RemoveValueChanged(source, changed);
                    throw;
                }

                return new ActionDisposable(() => descriptor.RemoveValueChanged(source, changed));
            });
#else
            return source.ObserveValue(property);
#endif
        }
    }
}
