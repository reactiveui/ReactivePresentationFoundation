// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/AutomationInteropProvider.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>The events that the bridge raises into the UI Automation core, and the conversion of window coordinates.</summary>
internal sealed unsafe partial class UiaBridge
{
    /// <inheritdoc/>
    public void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e)
    {
        if (BelongsToOtherThread(out var view))
        {
            view.RaiseAutomationEvent(eventId, provider, e);
            return;
        }

        var pointer = Pointer(provider, UiaElementVtables.SimpleIid);
        if (pointer == 0)
        {
            return;
        }

        try
        {
            if (e is AsyncContentLoadedEventArgs loaded)
            {
                _ = Services.RaiseAsyncContentLoadedEvent(pointer, (int)loaded.AsyncContentLoadedState, loaded.PercentComplete);
            }
            else if (e is NotificationEventArgs notification)
            {
                RaiseNotification(pointer, notification);
            }
            else if (e is ActiveTextPositionChangedEventArgs textPosition)
            {
                RaiseActiveTextPosition(pointer, textPosition);
            }
            else
            {
                _ = Services.RaiseAutomationEvent(pointer, eventId.Id);
            }
        }
        finally
        {
            _ = ComClient.Release(pointer);
        }
    }

    /// <inheritdoc/>
    public void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e)
    {
        if (BelongsToOtherThread(out var view))
        {
            view.RaiseAutomationPropertyChangedEvent(element, e);
            return;
        }

        var pointer = Pointer(element, UiaElementVtables.SimpleIid);
        if (pointer == 0)
        {
            return;
        }

        UiaVariant oldValue = default;
        UiaVariant newValue = default;
        try
        {
            UiaValueConverter.Write(this, ToScreenValue(element, e.Property.Id, e.OldValue), &oldValue);
            UiaValueConverter.Write(this, ToScreenValue(element, e.Property.Id, e.NewValue), &newValue);
            _ = Services.RaisePropertyChangedEvent(pointer, e.Property.Id, oldValue, newValue);
        }
        finally
        {
            Services.ClearVariant(&oldValue);
            Services.ClearVariant(&newValue);
            _ = ComClient.Release(pointer);
        }
    }

    /// <inheritdoc/>
    public void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e)
    {
        if (BelongsToOtherThread(out var view))
        {
            view.RaiseStructureChangedEvent(provider, e);
            return;
        }

        var pointer = Pointer(provider, UiaElementVtables.SimpleIid);
        if (pointer == 0)
        {
            return;
        }

        try
        {
            _ = Services.RaiseStructureChangedEvent(pointer, (int)e.StructureChangeType, e.GetRuntimeId());
        }
        finally
        {
            _ = ComClient.Release(pointer);
        }
    }

    /// <inheritdoc/>
    public void RaiseTextEditTextChangedEvent(IRawElementProviderSimple provider, TextEditChangeType changeType, string[]? changedData)
    {
        if (BelongsToOtherThread(out var view))
        {
            view.RaiseTextEditTextChangedEvent(provider, changeType, changedData);
            return;
        }

        var pointer = Pointer(provider, UiaElementVtables.SimpleIid);
        if (pointer == 0)
        {
            return;
        }

        var array = StringArray(changedData);
        try
        {
            _ = Services.RaiseTextEditTextChangedEvent(pointer, (int)changeType, array);
        }
        finally
        {
            _ = ComClient.Release(pointer);
            DestroyStringArray(array);
        }
    }

    /// <summary>Creates a <c>SAFEARRAY</c> of <c>BSTR</c>.</summary>
    /// <param name="values">The strings, or null.</param>
    /// <returns>The array, which the caller destroys with <see cref="DestroyStringArray"/>, or zero for null.</returns>
    internal nint StringArray(string[]? values)
    {
        if (values is null)
        {
            return 0;
        }

        var array = Services.CreateVector(UiaConstants.VtString, values.Length);
        if (array == 0)
        {
            return 0;
        }

        var data = (nint*)Services.AccessVector(array);
        if (data is not null)
        {
            for (var index = 0; index < values.Length; index++)
            {
                data[index] = Services.AllocateString(values[index] ?? string.Empty);
            }

            Services.UnaccessVector(array);
        }

        return array;
    }

    /// <summary>Destroys an array that <see cref="StringArray"/> created, with its strings.</summary>
    /// <param name="array">The array, or zero.</param>
    internal void DestroyStringArray(nint array)
    {
        if (array == 0)
        {
            return;
        }

        UiaVariant variant = new() { Type = UiaConstants.VtString | UiaConstants.VtArray, Value = array };
        Services.ClearVariant(&variant);
    }

    /// <summary>Creates a <c>SAFEARRAY</c> of integers.</summary>
    /// <param name="values">The integers, or null.</param>
    /// <returns>The array, which the receiver frees, or zero for null.</returns>
    internal nint IntArray(int[]? values) => NumberArray(UiaConstants.VtInt, values);

    /// <summary>Creates a <c>SAFEARRAY</c> of numbers.</summary>
    /// <typeparam name="T">The type of the numbers.</typeparam>
    /// <param name="type">The <c>VT_</c> type of the numbers.</param>
    /// <param name="values">The numbers, or null.</param>
    /// <returns>The array, which the receiver frees, or zero for null.</returns>
    internal nint NumberArray<T>(ushort type, T[]? values)
        where T : unmanaged
    {
        if (values is null)
        {
            return 0;
        }

        var array = Services.CreateVector(type, values.Length);
        if (array == 0)
        {
            return 0;
        }

        var data = Services.AccessVector(array);
        if (data is not null)
        {
            values.AsSpan().CopyTo(new(data, values.Length));
            Services.UnaccessVector(array);
        }

        return array;
    }

    /// <summary>Converts a rectangle of the client area of the window of a provider to screen pixels.</summary>
    /// <param name="provider">The provider that the rectangle belongs to.</param>
    /// <param name="rectangle">The rectangle in device-independent units.</param>
    /// <returns>The rectangle in screen pixels.</returns>
    internal UiaRect ToScreen(IRawElementProviderSimple provider, Rect rectangle)
    {
        if (rectangle.IsEmpty)
        {
            return default;
        }

        GetOrigin(provider, out var x, out var y, out var scale);
        return new() { Left = x + (rectangle.X * scale), Top = y + (rectangle.Y * scale), Width = rectangle.Width * scale, Height = rectangle.Height * scale };
    }

    /// <summary>Converts a screen point to the client area of the window of a provider.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="x">The horizontal screen position in pixels.</param>
    /// <param name="y">The vertical screen position in pixels.</param>
    /// <returns>The point in device-independent units.</returns>
    internal Point FromScreen(IRawElementProviderSimple provider, double x, double y)
    {
        GetOrigin(provider, out var originX, out var originY, out var scale);
        return new((x - originX) / scale, (y - originY) / scale);
    }

    /// <summary>Converts the value of a geometric property to screen pixels; other values stay as they are.</summary>
    /// <param name="provider">The provider that the value belongs to.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The value.</param>
    /// <returns>The converted value.</returns>
    internal object? ToScreenValue(IRawElementProviderSimple provider, int propertyId, object? value)
    {
        if (propertyId == AutomationElementIdentifiers.BoundingRectangleProperty.Id && value is double[] { Length: UiaConstants.RectangleLength } bounds)
        {
            var screen = ToScreen(provider, new(bounds[0], bounds[1], bounds[2], bounds[3]));
            return new[] { screen.Left, screen.Top, screen.Width, screen.Height };
        }

        if (propertyId == AutomationElementIdentifiers.ClickablePointProperty.Id && value is double[] { Length: UiaConstants.PointLength } point)
        {
            GetOrigin(provider, out var x, out var y, out var scale);
            return new[] { x + (point[0] * scale), y + (point[1] * scale) };
        }

        return value;
    }

    /// <summary>Tells whether the caller works for a window on another thread than the thread of this bridge.</summary>
    /// <param name="view">Receives the bridge of the thread of the caller.</param>
    /// <returns><see langword="true"/> when the caller's bridge is not this one.</returns>
    private bool BelongsToOtherThread(out UiaBridge view)
    {
        view = ForCurrentThread();
        return !ReferenceEquals(view, this);
    }

    /// <summary>Raises the event that the active text position changed.</summary>
    /// <param name="pointer">The interface pointer of the provider.</param>
    /// <param name="args">The event data, whose range may be null for the whole text.</param>
    private void RaiseActiveTextPosition(nint pointer, ActiveTextPositionChangedEventArgs args)
    {
        var range = RangePointer(args.TextRange);
        try
        {
            _ = Services.RaiseActiveTextPositionChangedEvent(pointer, range);
        }
        finally
        {
            if (range != 0)
            {
                _ = ComClient.Release(range);
            }
        }
    }

    /// <summary>Raises a notification event.</summary>
    /// <param name="pointer">The interface pointer of the provider.</param>
    /// <param name="notification">The notification.</param>
    private void RaiseNotification(nint pointer, NotificationEventArgs notification)
    {
        var text = Services.AllocateString(notification.DisplayString ?? string.Empty);
        var activity = Services.AllocateString(notification.ActivityId ?? string.Empty);
        try
        {
            _ = Services.RaiseNotificationEvent(pointer, (int)notification.NotificationKind, (int)notification.NotificationProcessing, text, activity);
        }
        finally
        {
            Services.FreeString(text);
            Services.FreeString(activity);
        }
    }

    /// <summary>Gets where the client area of the window of a provider lies on the screen.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="x">Receives the screen position of the left edge.</param>
    /// <param name="y">Receives the screen position of the top edge.</param>
    /// <param name="scale">Receives the pixels per device-independent unit.</param>
    private void GetOrigin(IRawElementProviderSimple provider, out double x, out double y, out double scale)
    {
        IRawElementProviderSimple root = provider;
        if (provider is IRawElementProviderFragment { FragmentRoot: { } fragmentRoot })
        {
            root = fragmentRoot;
        }

        if (_roots.TryGetValue(root, out var window) && Services.TryGetClientOrigin(window.Handle, out x, out y, out scale))
        {
            return;
        }

        x = 0;
        y = 0;
        scale = 1;
    }
}
