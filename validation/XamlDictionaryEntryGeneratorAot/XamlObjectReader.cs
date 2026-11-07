// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Minimal reader contract used to isolate generator and registry behavior.</summary>
public sealed class XamlObjectReader
{
    /// <summary>Initializes a new instance of the <see cref="XamlObjectReader"/> class.</summary>
    /// <param name="instance">The object to read.</param>
    public XamlObjectReader(object instance) => ArgumentNullException.ThrowIfNull(instance);
}
