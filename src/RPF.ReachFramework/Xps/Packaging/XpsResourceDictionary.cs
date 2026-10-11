// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsResourceDictionary.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a resource dictionary part of an XPS package.</summary>
[SuppressMessage("Naming", "CA1711", Justification = "WPF declares this type name.")]
public class XpsResourceDictionary : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsResourceDictionary"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the part belongs to.</param>
    /// <param name="parent">The node that uses the part.</param>
    /// <param name="part">The package part.</param>
    internal XpsResourceDictionary(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager, parent, part)
    {
    }
}
