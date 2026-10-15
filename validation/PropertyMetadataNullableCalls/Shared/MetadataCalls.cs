// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyMetadataFixture;

/// <summary>Exercises ordinary metadata call boundaries using known assigned values.</summary>
public static class MetadataCalls
{
    /// <summary>The known assigned boxed metadata default.</summary>
    private const int AssignedDefault = 17;

    /// <summary>Returns a known integer default through base metadata.</summary>
    /// <returns>The actual assigned boxed default.</returns>
    public static object BaseDefault() => new PropertyMetadata(AssignedDefault).DefaultValue;

    /// <summary>Returns a known integer default through UI metadata.</summary>
    /// <returns>The actual UI metadata default.</returns>
    public static object UiDefault() => new UIPropertyMetadata(AssignedDefault).DefaultValue;

    /// <summary>Returns a known integer default through framework metadata.</summary>
    /// <returns>The actual framework metadata default.</returns>
    public static object FrameworkDefault() => new FrameworkPropertyMetadata(AssignedDefault).DefaultValue;

    /// <summary>Returns the actual callback supplied during base construction.</summary>
    /// <returns>The registered base change callback.</returns>
    public static PropertyChangedCallback BaseChanged() => new PropertyMetadata(OnChanged).PropertyChangedCallback;

    /// <summary>Returns the actual callback supplied during UI construction.</summary>
    /// <returns>The registered UI change callback.</returns>
    public static PropertyChangedCallback UiChanged() => new UIPropertyMetadata(OnChanged).PropertyChangedCallback;

    /// <summary>Returns the actual callback supplied during framework construction.</summary>
    /// <returns>The registered framework change callback.</returns>
    public static PropertyChangedCallback FrameworkChanged() => new FrameworkPropertyMetadata(OnChanged).PropertyChangedCallback;

    /// <summary>Returns the actual base coercion callback.</summary>
    /// <returns>The explicitly supplied base coercion callback.</returns>
    public static CoerceValueCallback BaseCoerce() => new PropertyMetadata(AssignedDefault, OnChanged, Coerce).CoerceValueCallback;

    /// <summary>Returns the actual UI coercion callback.</summary>
    /// <returns>The explicitly supplied UI coercion callback.</returns>
    public static CoerceValueCallback UiCoerce() => new UIPropertyMetadata(AssignedDefault, OnChanged, Coerce).CoerceValueCallback;

    /// <summary>Returns the actual framework coercion callback.</summary>
    /// <returns>The explicitly supplied framework coercion callback.</returns>
    public static CoerceValueCallback FrameworkCoerce() => new FrameworkPropertyMetadata(AssignedDefault, OnChanged, Coerce).CoerceValueCallback;

    /// <summary>Exercises the real change callback signature without dereferencing a default event's property.</summary>
    /// <param name="target">The callback owner.</param>
    /// <param name="change">The actual change description.</param>
    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs change)
    {
        if (change.Property is null)
        {
            return;
        }

        target.VerifyAccess();
    }

    /// <summary>Returns the requested value after checking the actual callback owner.</summary>
    /// <param name="target">The coercion owner.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The unmodified value.</returns>
    private static object Coerce(DependencyObject target, object value)
    {
        target.VerifyAccess();
        return value;
    }

    /// <summary>Exposes the canonical protected merge hook for nullable forwarding admission.</summary>
    public class Forwarder : PropertyMetadata
    {
        /// <summary>Forwards the call without asserting that null identifiers are valid runtime inputs.</summary>
        /// <param name="inherited">The forwarded base metadata.</param>
        /// <param name="property">The receiving property identity.</param>
        public void Forward(PropertyMetadata? inherited, DependencyProperty? property) => Merge(baseMetadata: inherited, dp: property);
    }
}
