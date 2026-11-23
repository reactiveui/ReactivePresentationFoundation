// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/SynchronizedInputHelper.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace MS.Internal;

/// <summary>Tells how far the input that an element listens for has come while the input manager is in synchronized input mode.</summary>
internal enum SynchronizedInputStates
{
    /// <summary>No element of the route has had the opportunity to handle the input yet.</summary>
    NoOpportunity,

    /// <summary>The listening element has had the opportunity to handle the input.</summary>
    HadOpportunity,

    /// <summary>The listening element handled the input.</summary>
    Handled,

    /// <summary>The input was discarded because it was not the input that was listened for.</summary>
    Discarded,
}
