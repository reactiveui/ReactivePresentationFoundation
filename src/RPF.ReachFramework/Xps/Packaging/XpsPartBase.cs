// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsPartBase.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a part of an XPS package.</summary>
[SuppressMessage("Design", "SST1496", Justification = "WPF declares this base class as abstract without abstract members.")]
public abstract class XpsPartBase
{
    /// <summary>Initializes a new instance of the <see cref="XpsPartBase"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the part belongs to.</param>
    internal XpsPartBase(XpsManager xpsManager)
    {
        ArgumentNullException.ThrowIfNull(xpsManager);
        CurrentXpsManager = xpsManager;
    }

    /// <summary>Gets or sets the name of the part within its package.</summary>
    public Uri Uri { get; set; }

    /// <summary>Gets the manager of the package the part belongs to; null once the part is committed.</summary>
    internal XpsManager CurrentXpsManager { get; private set; }

    /// <summary>Commits the part and detaches it from its package manager.</summary>
    internal virtual void CommitInternal() => CurrentXpsManager = null;
}
