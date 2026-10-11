// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>Represents a component that receives stylus input before the element it is attached to.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "WPF declares StylusPlugIn abstract with only virtual members; plug-ins must be derived.")]
public abstract class StylusPlugIn
{
    /// <summary>Stores whether the plug-in is enabled.</summary>
    private bool _enabled = true;

    /// <summary>Stores whether the plug-in currently receives input.</summary>
    private bool _activeForInput;

    /// <summary>Stores the collection that owns the plug-in.</summary>
    private StylusPlugInCollection _owner;

    /// <summary>Initializes a new instance of the <see cref="StylusPlugIn"/> class.</summary>
    protected StylusPlugIn()
    {
    }

    /// <summary>Gets the element the plug-in is attached to.</summary>
    public UIElement Element => _owner?.Element;

    /// <summary>Gets the bounds of the element the plug-in is attached to.</summary>
    public Rect ElementBounds => _owner?.Element is { } element ? new Rect(default, element.RenderSize) : default;

    /// <summary>Gets or sets whether the plug-in is enabled.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _owner?.Element.VerifyAccess();
            if (value == _enabled)
            {
                return;
            }

            _enabled = value;
            if (value)
            {
                OnEnabledChanged();
                InvalidateIsActiveForInput();
            }
            else
            {
                InvalidateIsActiveForInput();
                OnEnabledChanged();
            }
        }
    }

    /// <summary>Gets whether the plug-in currently receives stylus input.</summary>
    public bool IsActiveForInput => _activeForInput;

    /// <summary>Attaches the plug-in to a collection.</summary>
    /// <param name="owner">The owning collection.</param>
    internal void Added(StylusPlugInCollection owner)
    {
        _owner = owner;
        InvalidateIsActiveForInput();
        OnAdded();
    }

    /// <summary>Detaches the plug-in from its collection.</summary>
    internal void Removed()
    {
        InvalidateIsActiveForInput();
        OnRemoved();
        _owner = null;
    }

    /// <summary>Invokes the callback of the plug-in for one kind of stylus input.</summary>
    /// <param name="kind">The kind of input.</param>
    /// <param name="rawStylusInput">The raw input.</param>
    /// <param name="confirmed">Whether an enter or leave is confirmed.</param>
    internal void Dispatch(StylusPlugInEvent kind, RawStylusInput rawStylusInput, bool confirmed)
    {
        if (kind == StylusPlugInEvent.Enter)
        {
            OnStylusEnter(rawStylusInput, confirmed);
        }
        else if (kind == StylusPlugInEvent.Leave)
        {
            OnStylusLeave(rawStylusInput, confirmed);
        }
        else if (kind == StylusPlugInEvent.Down)
        {
            OnStylusDown(rawStylusInput);
        }
        else if (kind == StylusPlugInEvent.Move)
        {
            OnStylusMove(rawStylusInput);
        }
        else
        {
            OnStylusUp(rawStylusInput);
        }
    }

    /// <summary>Invokes the processed callback of the plug-in on the application thread.</summary>
    /// <param name="kind">The kind of input that was processed.</param>
    /// <param name="callbackData">The data supplied to NotifyWhenProcessed.</param>
    /// <param name="targetVerified">Whether the target element was verified.</param>
    internal void DispatchProcessed(StylusPlugInEvent kind, object callbackData, bool targetVerified)
    {
        if (kind == StylusPlugInEvent.Down)
        {
            OnStylusDownProcessed(callbackData, targetVerified);
        }
        else if (kind == StylusPlugInEvent.Move)
        {
            OnStylusMoveProcessed(callbackData, targetVerified);
        }
        else if (kind == StylusPlugInEvent.Up)
        {
            OnStylusUpProcessed(callbackData, targetVerified);
        }
    }

    /// <summary>Recomputes whether the plug-in is active and raises the change notification.</summary>
    internal void InvalidateIsActiveForInput()
    {
        var active = _owner is not null && _enabled && StylusPlugInCollection.IsActiveForInput;
        if (active == _activeForInput)
        {
            return;
        }

        _activeForInput = active;
        OnIsActiveForInputChanged();
    }

    /// <summary>Called after the plug-in is added to a collection.</summary>
    protected virtual void OnAdded()
    {
    }

    /// <summary>Called after the plug-in is removed from a collection.</summary>
    protected virtual void OnRemoved()
    {
    }

    /// <summary>Called when the stylus enters the element.</summary>
    /// <param name="rawStylusInput">The raw input.</param>
    /// <param name="confirmed">Whether the entry is confirmed.</param>
    protected virtual void OnStylusEnter(RawStylusInput rawStylusInput, bool confirmed)
    {
    }

    /// <summary>Called when the stylus leaves the element.</summary>
    /// <param name="rawStylusInput">The raw input.</param>
    /// <param name="confirmed">Whether the exit is confirmed.</param>
    protected virtual void OnStylusLeave(RawStylusInput rawStylusInput, bool confirmed)
    {
    }

    /// <summary>Called when the stylus touches the tablet.</summary>
    /// <param name="rawStylusInput">The raw input.</param>
    protected virtual void OnStylusDown(RawStylusInput rawStylusInput)
    {
    }

    /// <summary>Called when the stylus moves.</summary>
    /// <param name="rawStylusInput">The raw input.</param>
    protected virtual void OnStylusMove(RawStylusInput rawStylusInput)
    {
    }

    /// <summary>Called when the stylus lifts from the tablet.</summary>
    /// <param name="rawStylusInput">The raw input.</param>
    protected virtual void OnStylusUp(RawStylusInput rawStylusInput)
    {
    }

    /// <summary>Called on the application thread after a down was processed.</summary>
    /// <param name="callbackData">The data supplied to NotifyWhenProcessed.</param>
    /// <param name="targetVerified">Whether the target element was verified.</param>
    protected virtual void OnStylusDownProcessed(object callbackData, bool targetVerified)
    {
    }

    /// <summary>Called on the application thread after a move was processed.</summary>
    /// <param name="callbackData">The data supplied to NotifyWhenProcessed.</param>
    /// <param name="targetVerified">Whether the target element was verified.</param>
    protected virtual void OnStylusMoveProcessed(object callbackData, bool targetVerified)
    {
    }

    /// <summary>Called on the application thread after an up was processed.</summary>
    /// <param name="callbackData">The data supplied to NotifyWhenProcessed.</param>
    /// <param name="targetVerified">Whether the target element was verified.</param>
    protected virtual void OnStylusUpProcessed(object callbackData, bool targetVerified)
    {
    }

    /// <summary>Called when <see cref="Enabled"/> changes.</summary>
    protected virtual void OnEnabledChanged()
    {
    }

    /// <summary>Called when <see cref="IsActiveForInput"/> changes.</summary>
    protected virtual void OnIsActiveForInputChanged()
    {
    }
}

#nullable restore annotations
