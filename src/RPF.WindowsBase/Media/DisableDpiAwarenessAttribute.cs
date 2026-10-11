// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Marks an assembly that disables WPF DPI awareness.</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class DisableDpiAwarenessAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="DisableDpiAwarenessAttribute"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit constructor preserves the canonical WPF public metadata.")]
    public DisableDpiAwarenessAttribute()
    {
    }
}
