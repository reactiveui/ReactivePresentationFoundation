// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;

namespace RPF.Presentation.Input;

/// <summary>The delivery of stylus input to the plug-ins of the elements under the stylus, before the routed events.</summary>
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

    /// <summary>Finds the elements that hold stylus plug-ins and that the stylus is over, deepest first.</summary>
    /// <param name="chain">The elements the stylus is over, deepest first.</param>
    /// <returns>The elements that hold plug-ins.</returns>
    private static List<UIElement> FindPlugInElements(IReadOnlyList<DependencyObject> chain)
    {
        var result = new List<UIElement>();
        for (var index = 0; index < chain.Count; index++)
        {
            if (chain[index] is UIElement { ExistingStylusPlugIns.Count: > 0 } element)
            {
                result.Add(element);
            }
        }

        return result;
    }

    /// <summary>Delivers an enter or leave to the plug-ins of one element.</summary>
    /// <param name="stylus">The stylus device.</param>
    /// <param name="element">The element that was entered or left.</param>
    /// <param name="kind">Enter or leave.</param>
    /// <param name="timestamp">The time of the change.</param>
    private static void NotifyEnterLeave(StylusDevice stylus, UIElement element, StylusPlugInEvent kind, int timestamp)
    {
        var collection = element.ExistingStylusPlugIns;
        if (collection is null)
        {
            return;
        }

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

    /// <summary>Delivers a stylus down, move or up to the plug-ins of the elements under the stylus, which may change the points.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="kind">The kind of input.</param>
    /// <param name="timestamp">The time of the input.</param>
    private static void InvokePlugIns(PointerContact contact, StylusPlugInEvent kind, int timestamp)
    {
        var stylus = contact.Stylus;
        var elements = FindPlugInElements(stylus.Captured is null ? stylus.OverChain : MouseGeometry.HoverChain(stylus.Captured));
        for (var elementIndex = 0; elementIndex < elements.Count; elementIndex++)
        {
            var element = elements[elementIndex];
            var collection = element.ExistingStylusPlugIns!;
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

    /// <summary>Tells the plug-ins of the elements the stylus entered or left about it.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The time of the change.</param>
    private static void UpdatePlugInEnterLeave(PointerContact contact, int timestamp)
    {
        var stylus = contact.Stylus;
        if (stylus.RootPoints is null)
        {
            return;
        }

        var current = FindPlugInElements(stylus.OverChain);
        var previous = contact.PlugInElements;
        for (var index = 0; index < previous.Count; index++)
        {
            if (!current.Contains(previous[index]))
            {
                NotifyEnterLeave(stylus, previous[index], StylusPlugInEvent.Leave, timestamp);
            }
        }

        for (var index = 0; index < current.Count; index++)
        {
            if (!previous.Contains(current[index]))
            {
                NotifyEnterLeave(stylus, current[index], StylusPlugInEvent.Enter, timestamp);
            }
        }

        previous.Clear();
        previous.AddRange(current);
    }
}
