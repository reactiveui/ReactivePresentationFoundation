// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps resource dictionary.</summary>
[SuppressMessage("Naming", "CA1711", Justification = "WPF declares this type name.")]
public class XpsResourceDictionary : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsResourceDictionary"/> class.</summary>
    internal XpsResourceDictionary()
    {
    }
}
