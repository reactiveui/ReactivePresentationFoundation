// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsImage.cs.
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents an image part of an XPS package.</summary>
public class XpsImage : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsImage"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the part belongs to.</param>
    /// <param name="parent">The node that uses the part.</param>
    /// <param name="part">The package part.</param>
    internal XpsImage(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager, parent, part)
    {
    }
}
