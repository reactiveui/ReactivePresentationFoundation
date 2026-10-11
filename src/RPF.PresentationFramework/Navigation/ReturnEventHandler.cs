// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PageFunction.cs:221.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Handles a typed structured-navigation return value.</summary>
/// <typeparam name="T">The type of the returned value.</typeparam>
/// <param name="sender">The event sender.</param>
/// <param name="e">The returned value.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void ReturnEventHandler<T>(object sender, ReturnEventArgs<T> e);

#nullable restore annotations
