// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A public root used to ensure ordinary XAML visibility remains available.</summary>
public class VisibilityPublicFixture
{
    /// <summary>Gets or sets the value available to ordinary public XAML roots.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Gets the private nested fixture type.</summary>
    internal static Type PrivateNestedType => typeof(PrivateNested);

    /// <summary>Gets the protected nested fixture type.</summary>
    internal static Type ProtectedNestedType => typeof(ProtectedNested);

    /// <summary>A protected nested value that remains inaccessible to the mapper hook.</summary>
    protected struct ProtectedNested
    {
        /// <summary>Gets or sets a value that could be assigned by a XAML writer.</summary>
        public int Value { get; set; }
    }

    /// <summary>A private nested value that remains inaccessible to the mapper hook.</summary>
    private struct PrivateNested
    {
        /// <summary>Gets or sets a value that could be assigned by a XAML writer.</summary>
        public int Value { get; set; }
    }
}
