// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace System.Windows;

/// <summary>
/// Evaluates the binding of a style setter for one content element. The proxy is an element outside any tree that holds a real
/// binding expression and mirrors the data context of the content element, so a binding to the data context or to a source of its
/// own has the value it would have on the content element. A binding that looks for an element by name or relative to itself finds
/// nothing, because the proxy is in no tree.
/// </summary>
internal sealed class StyleBindingProxy : FrameworkElement, IDisposable
{
    /// <summary>Identifies the property the binding of the setter gives its value.</summary>
    internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(StyleBindingProxy),
        new(null, OnValueChanged));

    /// <summary>The content element the binding is evaluated for.</summary>
    private readonly FrameworkContentElement _owner;

    /// <summary>Tells the content element that the value changed.</summary>
    private Action? _changed;

    /// <summary>Initializes a new instance of the <see cref="StyleBindingProxy"/> class.</summary>
    /// <param name="owner">The content element the binding is evaluated for.</param>
    private StyleBindingProxy(FrameworkContentElement owner) => _owner = owner;

    /// <summary>Gets the value the binding has for the content element.</summary>
    internal object? Value => GetValue(ValueProperty);

    /// <summary>Stops following the binding and the data context of the content element.</summary>
    public void Dispose()
    {
        _changed = null;
        _owner.DataContextChanged -= OnOwnerDataContextChanged;
        BindingOperations.ClearBinding(this, ValueProperty);
    }

    /// <summary>Creates a proxy that follows a binding for a content element.</summary>
    /// <param name="owner">The content element the binding is evaluated for.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="changed">Tells the content element that the value changed.</param>
    /// <returns>The proxy, with the first value of the binding.</returns>
    internal static StyleBindingProxy Create(FrameworkContentElement owner, BindingBase binding, Action changed)
    {
        var proxy = new StyleBindingProxy(owner) { DataContext = owner.DataContext };
        owner.DataContextChanged += proxy.OnOwnerDataContextChanged;
        _ = proxy.SetBinding(ValueProperty, binding);

        // The first transfer is read by the content element that is creating the proxy.
        proxy._changed = changed;
        return proxy;
    }

    /// <summary>Tells the content element that the binding has a new value.</summary>
    /// <param name="d">The proxy.</param>
    /// <param name="e">The change.</param>
    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((StyleBindingProxy)d)._changed?.Invoke();

    /// <summary>Mirrors the data context of the content element.</summary>
    /// <param name="sender">The content element.</param>
    /// <param name="e">The change.</param>
    private void OnOwnerDataContextChanged(object? sender, DependencyPropertyChangedEventArgs e) => DataContext = e.NewValue;
}
