// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Provides the base class for manipulation parameter classes.</summary>
[SuppressMessage("Compatibility", "SST1496", Justification = "The canonical public contract requires an abstract base without public abstract members and an internal constructor.")]
public abstract class ManipulationParameters2D
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationParameters2D"/> class.</summary>
    internal ManipulationParameters2D()
    {
    }

    /// <summary>Applies parameters to the genuine manipulation processor.</summary>
    /// <param name="processor">The processor receiving these parameters.</param>
    internal abstract void Set(ManipulationProcessor2D processor);
}
