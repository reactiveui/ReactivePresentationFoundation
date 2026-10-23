// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Xaml;

/// <summary>Retains the context-wide start-object location used by initialization callbacks.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The line of the latest non-deferred StartObject node, retained through Clear.</summary>
    private int _startObjectLineNumber;

    /// <summary>The column of the latest non-deferred StartObject node, retained through Clear.</summary>
    private int _startObjectLinePosition;
}
