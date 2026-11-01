// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Input;

/// <summary>Provides a read-only list of stylus devices.</summary>
public class StylusDeviceCollection : ReadOnlyCollection<StylusDevice>
{
    /// <summary>Initializes a new instance of the <see cref="StylusDeviceCollection"/> class over a list.</summary>
    /// <param name="list">The stylus devices to expose.</param>
    internal StylusDeviceCollection(IList<StylusDevice> list)
        : base(list)
    {
    }
}
