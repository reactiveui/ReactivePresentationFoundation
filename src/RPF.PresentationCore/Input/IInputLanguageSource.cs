// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Exposes an input language source.</summary>
public interface IInputLanguageSource
{
    /// <summary>Initializes the input language source.</summary>
    void Initialize();

    /// <summary>Uninitializes the input language source.</summary>
    void Uninitialize();

    /// <summary>Gets or sets the current input language.</summary>
    [SuppressMessage("Style", "SST1201", Justification = "The member order follows the canonical WPF interface declaration.")]
    CultureInfo CurrentInputLanguage { get; set; }

    /// <summary>Gets the available input languages.</summary>
    IEnumerable InputLanguageList { get; }
}
