// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Typed dependency property observation for the generated observable members.</summary>
internal static class ObservableProperties
{
    /// <summary>Observes the effective value of a dependency property as its declared type: the current value, then each change.</summary>
    /// <typeparam name="T">The declared type of the property.</typeparam>
    /// <param name="source">The dependency object.</param>
    /// <param name="property">The dependency property.</param>
    /// <returns>The current value followed by its changes.</returns>
    internal static IObservable<T> Observe<T>(DependencyObject source, DependencyProperty property) =>
        LinqExtensions.Select(DependencyObjectExtensions.ObserveValue(source, property), static value => (T)value!);
}
