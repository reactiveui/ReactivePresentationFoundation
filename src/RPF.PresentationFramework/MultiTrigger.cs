// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf MultiTrigger.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Applies setters when all dependency property conditions match.</summary>
public sealed class MultiTrigger : TriggerBase
{
    /// <summary>Gets the conditions that must all match.</summary>
    public Collection<Condition> Conditions { get; } = new StyleMutationCollection<Condition>();

    /// <inheritdoc/>
    internal override void PrepareChildren(StyleSealContext context)
    {
        if (Conditions.Count == 0)
        {
            return;
        }

        context.Visit((IStyleSealable)Conditions);
    }
}
