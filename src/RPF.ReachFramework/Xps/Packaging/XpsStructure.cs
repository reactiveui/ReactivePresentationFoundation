// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsStructure.cs.
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a document structure or story fragments part of an XPS package.</summary>
public class XpsStructure : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsStructure"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the part belongs to.</param>
    /// <param name="parent">The node that uses the part.</param>
    /// <param name="part">The package part.</param>
    internal XpsStructure(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager, parent, part)
    {
    }
}
