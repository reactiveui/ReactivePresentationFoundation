// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/IAvalonAdapter.cs.
namespace System.Windows.Input;

/// <summary>Implemented by the site of a presentation source that hosts WPF content in another UI framework, which decides whether a Tab key that left the content is handled or passed on.</summary>
internal interface IAvalonAdapter
{
    /// <summary>Offers a request that no element of the presentation source could take to the host around it.</summary>
    /// <param name="request">The request.</param>
    /// <param name="shouldCycle">Receives whether focus should wrap around inside the presentation source when the host takes no focus.</param>
    /// <returns>Whether the host took focus.</returns>
    bool OnNoMoreTabStops(TraversalRequest request, ref bool shouldCycle);
}
