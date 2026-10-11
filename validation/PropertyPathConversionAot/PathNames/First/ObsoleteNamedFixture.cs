// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation.PathNames.First;

/// <summary>Provides an obsolete mapped type referenced only by its metadata name.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2310", Justification = "WPF namespace lookup must continue to resolve types that reject source references.")]
[Obsolete("This fixture cannot be referenced directly.", true)]
public sealed class ObsoleteNamedFixture
{
    /// <summary>Gets or sets a sample value.</summary>
    public int Value { get; set; }
}
