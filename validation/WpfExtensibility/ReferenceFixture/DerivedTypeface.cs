// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace WpfExtensibilityFixture;

/// <summary>Uses the canonical accessible constructor of Typeface.</summary>
public sealed class DerivedTypeface : global::System.Windows.Media.Typeface
{
    /// <summary>Initializes a new instance of the <see cref="DerivedTypeface"/> class.</summary>
    /// <param name="source">The actual family source.</param>
    public DerivedTypeface(string source)
        : base(source)
    {
    }
}
