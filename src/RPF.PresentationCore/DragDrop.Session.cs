// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DragDrop.cs.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Holds the validation, event raising and drag loop entry points that the drag sources and drop targets share.</summary>
public static partial class DragDrop
{
    /// <summary>The bits of the drag effects that are defined.</summary>
    internal const int AllEffects = (int)(DragDropEffects.All | DragDropEffects.Link);

    /// <summary>The bits of the key states that are defined.</summary>
    internal const int AllKeyStates = (int)(DragDropKeyStates.LeftMouseButton | DragDropKeyStates.RightMouseButton | DragDropKeyStates.ShiftKey |
        DragDropKeyStates.ControlKey | DragDropKeyStates.MiddleMouseButton | DragDropKeyStates.AltKey);

    /// <summary>Identifies the internal event that is raised on the drag source when a drag starts.</summary>
    internal static readonly RoutedEvent DragDropStartedEvent =
        EventManager.RegisterRoutedEvent("DragDropStarted", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DragDrop));

    /// <summary>Identifies the internal event that is raised on the drag source when a drag ends.</summary>
    internal static readonly RoutedEvent DragDropCompletedEvent =
        EventManager.RegisterRoutedEvent("DragDropCompleted", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DragDrop));

    /// <summary>Gets the message of the exception that rejects an undefined drag effect.</summary>
    internal static string EffectsInvalidMessage => "'value' DragDropEffects is not valid.";

    /// <summary>Gets the message of the exception that rejects a scope that cannot raise routed events.</summary>
    internal static string ScopeMessage => "The scope must be a UIElement, ContentElement or UIElement3D.";

    /// <summary>Checks that only defined drag effects are set.</summary>
    /// <param name="dragDropEffects">The effects to check.</param>
    /// <returns><see langword="true"/> when every set bit is a defined effect.</returns>
    internal static bool IsValidDragDropEffects(DragDropEffects dragDropEffects) => ((int)dragDropEffects & ~AllEffects) == 0;

    /// <summary>Checks that the drag action is one of the defined actions.</summary>
    /// <param name="dragAction">The action to check.</param>
    /// <returns><see langword="true"/> when the action is defined.</returns>
    internal static bool IsValidDragAction(DragAction dragAction) => dragAction is DragAction.Continue or DragAction.Drop or DragAction.Cancel;

    /// <summary>Checks that only defined key and button states are set.</summary>
    /// <param name="dragDropKeyStates">The states to check.</param>
    /// <returns><see langword="true"/> when every set bit is a defined state.</returns>
    internal static bool IsValidDragDropKeyStates(DragDropKeyStates dragDropKeyStates) => ((int)dragDropKeyStates & ~AllKeyStates) == 0;

    /// <summary>Raises a routed event on an element, a content element or a 3-D element.</summary>
    /// <param name="scope">The element that raises the event.</param>
    /// <param name="args">The event data.</param>
    /// <exception cref="ArgumentException">The scope cannot raise routed events.</exception>
    internal static void RaiseOn(DependencyObject scope, RoutedEventArgs args)
    {
        if (scope is UIElement element)
        {
            element.RaiseEvent(args);
        }
        else if (scope is ContentElement content)
        {
            content.RaiseEvent(args);
        }
        else if (scope is UIElement3D visual3D)
        {
            visual3D.RaiseEvent(args);
        }
        else
        {
            throw new ArgumentException(ScopeMessage, nameof(scope));
        }
    }

    /// <summary>Converts a point of one element to the coordinate space of another element, going through the screen when they are in different windows.</summary>
    /// <param name="point">The point in the coordinates of <paramref name="from"/>.</param>
    /// <param name="from">The element the point is relative to.</param>
    /// <param name="to">The element to convert the point for.</param>
    /// <returns>The point in the coordinates of <paramref name="to"/>, or the origin when the elements are not visuals.</returns>
    internal static Point TranslatePoint(Point point, DependencyObject from, IInputElement to)
    {
        return from is Visual fromVisual && to is Visual toVisual ? toVisual.PointFromScreen(fromVisual.PointToScreen(point)) : default;
    }

    /// <summary>Runs a drag operation and returns when it ends.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="data">The data to drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect that a target applied.</returns>
    private static DragDropEffects RunDragDrop(DependencyObject dragSource, IDataObject data, DragDropEffects allowedEffects)
    {
        var started = new RoutedEventArgs(DragDropStartedEvent, dragSource);
        RaiseOn(dragSource, started);
        var effect = DragDropSession.Run(dragSource, data, allowedEffects);
        var completed = new RoutedEventArgs(DragDropCompletedEvent, dragSource);
        RaiseOn(dragSource, completed);
        return effect;
    }
}
