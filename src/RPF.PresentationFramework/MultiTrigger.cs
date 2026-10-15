// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies setters when all dependency property conditions match.</summary>
public sealed class MultiTrigger : TriggerBase
{
    /// <summary>Gets the conditions that must all match.</summary>
    public Collection<Condition> Conditions { get; } = new StyleMutationCollection<Condition>();

    /// <inheritdoc/>
    internal override void PrepareChildren(StyleSealContext context) => context.Visit((IStyleSealable)Conditions);
}
