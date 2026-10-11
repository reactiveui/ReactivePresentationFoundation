// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Style.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Retains inheritance continuations while definitions seal in source order.</summary>
internal sealed class StyleSealContext
{
    /// <summary>Seals supported style values and freezes freezable values when possible.</summary>
    /// <param name="value">The definition value.</param>
    internal static void SealValue(object? value)
    {
        if (value is Style style)
        {
            style.Seal();
        }
        else if (value is FrameworkTemplate template)
        {
            template.Seal();
        }
        else if (value is Freezable { IsFrozen: false } freezable && freezable.CanFreeze)
        {
            freezable.Freeze();
        }
    }

    /// <summary>Seals derived definitions first, then completes styles from base to derived.</summary>
    /// <param name="style">The root style.</param>
    internal void Seal(Style style)
    {
        var pending = new Stack<Style>();
        Style? current = style;
        while (current is not null)
        {
            current.VerifyAccess();
            if (current.IsSealed)
            {
                break;
            }

            current.SealDefinitions(this);
            CheckForCircularBasedOnReferences(current);
            pending.Push(current);
            current = current.BasedOn;
        }

        while (pending.TryPop(out var prepared))
        {
            prepared.CompleteSeal();
        }
    }

    /// <summary>Seals each actual definition occurrence in collection order.</summary>
    /// <param name="definition">The definition to seal.</param>
    internal void Visit(IStyleSealable definition) => definition.Seal(this);

    /// <summary>Checks source-compatible equality while optimizing ordinary style identities.</summary>
    /// <param name="style">The style whose inheritance will be followed.</param>
    private static void CheckForCircularBasedOnReferences(Style style)
    {
        HashSet<Style> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        var hierarchy = new Stack();
        var requiresObjectEquality = false;
        for (Style? current = style; current is not null; current = current.BasedOn)
        {
            requiresObjectEquality = requiresObjectEquality || current.GetType() != typeof(Style);
            var contains = requiresObjectEquality ? hierarchy.Contains(current) : !visited.Add(current);
            if (contains)
            {
                throw new InvalidOperationException("This Style's hierarchy of BasedOn references contains a loop.");
            }

            hierarchy.Push(current);
        }
    }
}
