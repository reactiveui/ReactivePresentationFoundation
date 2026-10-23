// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A dependency object with a dependency-property name that defeats CLR-name reflection fallback.</summary>
public sealed class ServiceTarget : DependencyObject
{
    /// <summary>Identifies the dependency property whose field intentionally has a nonconventional name.</summary>
    public static readonly DependencyProperty ServiceValueIdentity = DependencyProperty.Register(
        nameof(ServiceValue),
        typeof(object),
        typeof(ServiceTarget),
        new(null));

    /// <summary>Gets or sets a CLR wrapper that must not be used during dependency-property assignment.</summary>
    public object? ServiceValue
    {
        get => throw new InvalidOperationException("The CLR getter must not be used for a dependency property.");
        set => throw new InvalidOperationException("The CLR setter must not be used for a dependency property.");
    }
}
