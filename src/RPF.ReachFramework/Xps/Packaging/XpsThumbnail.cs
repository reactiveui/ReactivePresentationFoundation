// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsThumbnail.cs.
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the thumbnail image of an XPS package, a document or a page.</summary>
public class XpsThumbnail : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsThumbnail"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the part belongs to.</param>
    /// <param name="parent">The node that uses the part.</param>
    /// <param name="part">The package part.</param>
    internal XpsThumbnail(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager, parent, part)
    {
    }
}
