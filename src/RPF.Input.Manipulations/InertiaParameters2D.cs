// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Base class for inertia behavior parameters.</summary>
[SuppressMessage("Compatibility", "SST1496", Justification = "The canonical public contract requires an abstract base without abstract members and an internal constructor.")]
public abstract class InertiaParameters2D
{
    /// <summary>Initializes a new instance of the <see cref="InertiaParameters2D"/> class.</summary>
    internal InertiaParameters2D()
    {
    }

    /// <summary>Notifies attached processors after all property storage has changed.</summary>
    [SuppressMessage("Compatibility", "SST2304", Justification = "Processor callbacks require the changed property name and preserve the canonical synchronous multicast notification contract.")]
    internal event Action<InertiaParameters2D, string> Changed;

    /// <summary>Preserves multicast subscription order and propagates callback exceptions.</summary>
    /// <param name="propertyName">The setting whose storage has changed.</param>
    internal void NotifyChanged(string propertyName) => Changed?.Invoke(this, propertyName);
}
