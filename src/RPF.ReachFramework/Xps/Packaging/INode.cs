// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsManager.cs.
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

/// <summary>Describes a node of the tree of open XPS parts.</summary>
internal interface INode
{
    /// <summary>Writes pending data of the node, such as its print ticket.</summary>
    void Flush();

    /// <summary>Commits the node and releases its part.</summary>
    void CommitInternal();

    /// <summary>Gets the package part of the node.</summary>
    /// <returns>The part, or null for the document itself.</returns>
    PackagePart? GetPart();
}
