// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>A dependency object whose CLR wrappers must never be used for dependency-property access.</summary>
public sealed class MemberTarget : DependencyObject
{
    /// <summary>Identifies the writable value dependency property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(MemberTarget),
        new(DefaultValue));

    /// <summary>Identifies the read-only dependency property.</summary>
    public static readonly DependencyProperty ReadOnlyValueProperty = RegisterReadOnlyValueProperty();

    /// <summary>Identifies the guarded dependency property.</summary>
    public static readonly DependencyProperty GuardedValueProperty = DependencyProperty.Register(
        nameof(GuardedValue),
        typeof(string),
        typeof(MemberTarget),
        new(DefaultGuardedValue));

    /// <summary>The default value for the writable dependency property.</summary>
    private const string DefaultValue = WpfSchemaMemberTests.EmptyString;

    /// <summary>The default value for the read-only dependency property.</summary>
    private const string DefaultReadOnlyValue = "read only default";

    /// <summary>The default value for the custom serialization property.</summary>
    private const string DefaultGuardedValue = "guarded default";

    /// <summary>Gets or sets the value through the dependency-property store.</summary>
    public string Value
    {
        get => throw new InvalidOperationException("The CLR getter must not be used for a dependency property.");
        set => throw new InvalidOperationException("The CLR setter must not be used for a dependency property.");
    }

    /// <summary>Gets an ordinary CLR property that is deliberately not attachable.</summary>
    public string OrdinaryValue => DefaultValue;

    /// <summary>Gets the read-only dependency-property value.</summary>
    public string ReadOnlyValue => throw new InvalidOperationException("The read-only CLR getter must not be used.");

    /// <summary>Gets or sets the guarded value through the dependency-property store.</summary>
    public string GuardedValue
    {
        get => throw new InvalidOperationException("The guarded CLR getter must not be used.");
        set => throw new InvalidOperationException("The guarded CLR setter must not be used.");
    }

    /// <summary>Gets or sets the custom ShouldSerializeValue result.</summary>
    public bool SerializeGuardedValue { get; set; }

    /// <summary>Overrides the dependency-property serialization decision for the guarded property.</summary>
    /// <param name="target">The object being serialized.</param>
    /// <returns>Whether the guarded property should be serialized.</returns>
    public bool ShouldSerializeGuardedValue(DependencyObject target)
    {
        _ = target;
        return SerializeGuardedValue;
    }

    /// <summary>Registers and returns the read-only dependency property without exposing its key.</summary>
    /// <returns>The read-only dependency property.</returns>
    private static DependencyProperty RegisterReadOnlyValueProperty()
    {
        DependencyPropertyKey key = DependencyProperty.RegisterReadOnly(
            nameof(ReadOnlyValue),
            typeof(string),
            typeof(MemberTarget),
            new(DefaultReadOnlyValue));
        return key.DependencyProperty;
    }
}
