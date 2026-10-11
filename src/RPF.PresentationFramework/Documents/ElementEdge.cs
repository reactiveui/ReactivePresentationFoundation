// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ElementEdge.cs.
namespace System.Windows.Documents;

/// <summary>The four edges of an element, as positions around its start and end symbols.</summary>
[Flags]
internal enum ElementEdge
{
    /// <summary>No edge.</summary>
    None = 0,

    /// <summary>Before the start symbol, outside the element.</summary>
    BeforeStart = 1,

    /// <summary>After the start symbol, inside the element.</summary>
    AfterStart = 2,

    /// <summary>Before the end symbol, inside the element.</summary>
    BeforeEnd = 4,

    /// <summary>After the end symbol, outside the element.</summary>
    AfterEnd = 8,
}
