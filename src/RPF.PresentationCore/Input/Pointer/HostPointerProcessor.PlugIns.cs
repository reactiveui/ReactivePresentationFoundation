// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;

namespace RPF.Presentation.Input;

/// <summary>
/// The delivery of stylus input to the plug-ins before the routed events. As in WPF, the plug-ins that get the input are those of one collection:
/// the one of the captured element, or the one whose element has bounds that contain the stylus, which is not the element that a hit test reaches.
/// </summary>
public sealed partial class HostPointerProcessor
{
    /// <summary>Converts stylus points between the root element and an element.</summary>
    /// <param name="points">The points to convert.</param>
    /// <param name="element">The element.</param>
    /// <param name="toElement">Whether to convert from the root element to the element; otherwise the points are converted back.</param>
    /// <returns>The converted points.</returns>
    private static StylusPointCollection Convert(StylusPointCollection points, UIElement element, bool toElement)
    {
        var result = points.Clone();
        for (var index = 0; index < result.Count; index++)
        {
            var point = result[index];
            var location = new Point(point.X, point.Y);
            var converted = toElement ? PointerGeometry.FromRoot(location, element) : PointerGeometry.ToRoot(element, location);
            point.X = converted.X;
            point.Y = converted.Y;
            result[index] = point;
        }

        return result;
    }

    /// <summary>Finds the collection of plug-ins that the input of a stylus goes to.</summary>
    /// <param name="stylus">The stylus device.</param>
    /// <param name="root">The root element that the stylus reports positions in.</param>
    /// <param name="collection">The collection, which is that of the captured element or of an ancestor of it, otherwise the one whose element contains the position.</param>
    /// <returns>Whether a collection was found.</returns>
    private static bool TryFindPlugInCollection(StylusDevice stylus, UIElement root, [NotNullWhen(true)] out StylusPlugInCollection? collection)
    {
        if (stylus.Captured is not { } captured)
        {
            collection = StylusPlugInRegistry.HitTest(root, stylus.RootPosition);
            return collection is not null;
        }

        return StylusPlugInRegistry.TryFindForElement(captured, out collection);
    }

    /// <summary>Delivers an enter or leave to the plug-ins of one element.</summary>
    /// <param name="stylus">The stylus device.</param>
    /// <param name="collection">The plug-ins of the element that was entered or left.</param>
    /// <param name="kind">Enter or leave.</param>
    /// <param name="timestamp">The time of the change.</param>
    private static void NotifyEnterLeave(StylusDevice stylus, StylusPlugInCollection collection, StylusPlugInEvent kind, int timestamp)
    {
        var element = collection.Element;
        for (var index = 0; index < collection.Count; index++)
        {
            var plugIn = collection[index];
            plugIn.InvalidateIsActiveForInput();
            if (plugIn.IsActiveForInput)
            {
                plugIn.Dispatch(kind, new(stylus.Id, stylus.TabletDevice.Id, timestamp, Convert(stylus.RootPoints, element, true), collection), true);
            }
        }
    }

    /// <summary>Delivers a stylus down, move or up to the plug-ins that the stylus is over, which may change the points.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="kind">The kind of input.</param>
    /// <param name="timestamp">The time of the input.</param>
    private static void InvokePlugIns(PointerContact contact, StylusPlugInEvent kind, int timestamp)
    {
        var collection = contact.GetPlugInTarget();
        if (collection is null)
        {
            return;
        }

        var stylus = contact.Stylus;
        var element = collection.Element;
        for (var index = 0; index < collection.Count; index++)
        {
            var plugIn = collection[index];
            plugIn.InvalidateIsActiveForInput();
            if (!plugIn.IsActiveForInput)
            {
                continue;
            }

            var raw = new RawStylusInput(stylus.Id, stylus.TabletDevice.Id, timestamp, Convert(stylus.RootPoints, element, true), collection)
            {
                CurrentNotifyPlugIn = plugIn,
            };
            plugIn.Dispatch(kind, raw, true);
            raw.CurrentNotifyPlugIn = null;
            contact.PendingProcessed.AddRange(raw.CustomData);
            if (raw.StylusPointsModified)
            {
                stylus.ReplacePoints(Convert(raw.GetStylusPoints(), element, false));
            }
        }
    }

    /// <summary>Tells the plug-ins that asked for it that the input they saw was processed.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="kind">The kind of input that was processed.</param>
    private static void FlushProcessed(PointerContact contact, StylusPlugInEvent kind)
    {
        if (contact.PendingProcessed.Count == 0)
        {
            return;
        }

        var pending = new List<(StylusPlugIn PlugIn, object Data)>(contact.PendingProcessed);
        contact.PendingProcessed.Clear();
        for (var index = 0; index < pending.Count; index++)
        {
            pending[index].PlugIn.DispatchProcessed(kind, pending[index].Data, true);
        }
    }

    /// <summary>Tells the plug-ins of the element that the stylus left, and of the one it entered, about it, when the stylus crossed bounds.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The time of the change.</param>
    /// <param name="root">The root element that the stylus reports positions in, or null when the stylus left the range of the tablet and is over no element.</param>
    private static void UpdatePlugInEnterLeave(PointerContact contact, int timestamp, UIElement? root)
    {
        var stylus = contact.Stylus;
        if (stylus.RootPoints is null)
        {
            return;
        }

        StylusPlugInCollection? current = null;
        _ = root is not null && TryFindPlugInCollection(stylus, root, out current);
        var previous = contact.GetPlugInTarget();
        if (ReferenceEquals(previous, current))
        {
            return;
        }

        if (previous is not null)
        {
            NotifyEnterLeave(stylus, previous, StylusPlugInEvent.Leave, timestamp);
        }

        contact.SetPlugInTarget(current);
        if (current is not null)
        {
            NotifyEnterLeave(stylus, current, StylusPlugInEvent.Enter, timestamp);
        }
    }
}
