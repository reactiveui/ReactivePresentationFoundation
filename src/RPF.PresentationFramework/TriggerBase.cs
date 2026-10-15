// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines setters applied while a trigger is active.</summary>
public class TriggerBase : IStyleSealable
{
    /// <summary>Rejects edits after the owning style has been sealed.</summary>
    private bool _sealed;

    /// <summary>Rejects edits while validators inspect the graph.</summary>
    private bool _sealing;

    /// <summary>Gets the setters applied when the conditions match.</summary>
    public SetterBaseCollection Setters { get; } = [];

    /// <inheritdoc/>
    bool IStyleSealable.IsSealed => _sealed;

    /// <summary>Rejects structural changes during or after sealing.</summary>
    internal void CheckMutable()
    {
        if (!_sealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed trigger cannot be changed.");
    }

    /// <summary>Visits definitions specific to a supported trigger type.</summary>
    /// <param name="context">The graph being sealed.</param>
    internal virtual void PrepareChildren(StyleSealContext context)
    {
    }

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
        context.Visit(Setters);
        PrepareChildren(context);
    }

    /// <inheritdoc/>
    void IStyleSealable.ValidateSeal()
    {
    }

    /// <inheritdoc/>
    void IStyleSealable.FinishSeal(bool success)
    {
        _sealed = success;
        _sealing = false;
    }
}
