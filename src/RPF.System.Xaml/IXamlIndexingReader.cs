// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Provides indexed access to the position of an external XAML node set.</summary>
public interface IXamlIndexingReader
{
    /// <summary>Gets the number of nodes in the external node set.</summary>
    int Count { get; }

    /// <summary>Gets or sets the current position within the external node set.</summary>
    int CurrentIndex { get; set; }
}
