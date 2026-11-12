// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i story fragment provider contract.</summary>
public interface IStoryFragmentProvider
{
    /// <summary>Performs the add story fragment operation.</summary>
    /// <returns>The xps structure.</returns>
    XpsStructure AddStoryFragment();
}
