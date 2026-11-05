// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>An external dependency object implicitly allowed by the restrictive reader's namespace policy.</summary>
public sealed class NavigationPolicySetterProbe : DependencyObject
{
    /// <summary>Gets or sets a marker whose assignment dereferences the deliberately absent test value.</summary>
    public string Trigger
    {
        get => string.Empty;
        set => _ = MissingValue!.Equals(value, StringComparison.Ordinal);
    }

    /// <summary>Gets or sets the absent value whose dereference produces a runtime null-reference failure.</summary>
    public string? MissingValue { get; set; }
}
