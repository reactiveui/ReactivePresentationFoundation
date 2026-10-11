// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

#nullable disable annotations

namespace System.Windows.Markup;

/// <summary>Provides the legacy contract for receiving a markup extension.</summary>
[SuppressMessage("Style", "SST2310", Justification = "The obsolete interface remains part of the canonical WPF public contract.")]
[Obsolete("IReceiveMarkupExtension has been deprecated. This interface is no longer in use.")]
public interface IReceiveMarkupExtension
{
    /// <summary>Receives a markup extension for a property.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="markupExtension">The markup extension.</param>
    /// <param name="serviceProvider">The service provider.</param>
    [SuppressMessage("Naming", "CA1716", Justification = "The parameter name is required by the canonical WPF contract.")]
    void ReceiveMarkupExtension(string property, MarkupExtension markupExtension, IServiceProvider serviceProvider);
}

#nullable restore annotations
