// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedFlowMap.cs.
namespace System.Windows.Documents;

/// <summary>The kind of a <see cref="FlowNode"/>.</summary>
internal enum FlowNodeType
{
    /// <summary>The boundary of the container; the first and the last node of the flow order.</summary>
    Boundary = 0x0,

    /// <summary>The start of a scope; the node holds the element of the scope.</summary>
    Start = 0x01,

    /// <summary>A run of text within a scope; the value is the number of characters of the run.</summary>
    Run = 0x02,

    /// <summary>The end of a scope; the node holds the element of the scope.</summary>
    End = 0x04,

    /// <summary>An object that has no scope, such as an image, which counts as one character.</summary>
    Object = 0x08,

    /// <summary>A page that is not loaded yet; the value is the page index.</summary>
    Virtual = 0x10,

    /// <summary>A run that holds nothing; the value is the page index.</summary>
    Noop = 0x20,
}
