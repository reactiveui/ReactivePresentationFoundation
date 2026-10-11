// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Fails construction so skipped journaled object graphs can prove they are not instantiated.</summary>
public sealed class JournalThrowingValue
{
    /// <summary>Initializes a new instance of the <see cref="JournalThrowingValue"/> class.</summary>
    public JournalThrowingValue()
    {
        throw new InvalidOperationException("The skipped journal object graph was constructed.");
    }

    /// <summary>Gets or sets a nested child value used to exercise deeper XAML graph traversal.</summary>
    public object? Child { get; set; }
}
