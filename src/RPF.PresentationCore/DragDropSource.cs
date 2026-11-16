// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DragDrop.cs.
namespace System.Windows;

/// <summary>Raises the query-continue and give-feedback events on the element a drag started from and applies their default behavior.</summary>
/// <param name="dragSource">The element the drag started from.</param>
internal sealed class DragDropSource(DependencyObject dragSource)
{
    /// <summary>The number of held buttons from which the drag is cancelled.</summary>
    private const int CancelButtonCount = 2;

    /// <summary>Asks the drag source whether the drag goes on, ends with a drop or is cancelled.</summary>
    /// <param name="escapePressed">Whether the Escape key is held down.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <returns>The action the drag source chose.</returns>
    internal DragAction QueryContinueDrag(bool escapePressed, DragDropKeyStates keyStates)
    {
        var args = new QueryContinueDragEventArgs(escapePressed, keyStates)
        {
            RoutedEvent = DragDrop.PreviewQueryContinueDragEvent,
        };
        DragDrop.RaiseOn(dragSource, args);
        args.RoutedEvent = DragDrop.QueryContinueDragEvent;
        if (!args.Handled)
        {
            DragDrop.RaiseOn(dragSource, args);
        }

        if (!args.Handled)
        {
            OnDefaultQueryContinueDrag(args);
        }

        return args.Action;
    }

    /// <summary>Lets the drag source show feedback for the effect of the drag.</summary>
    /// <param name="effects">The effect the target applies.</param>
    /// <returns><see langword="true"/> when the standard drag cursors should be shown.</returns>
    internal bool GiveFeedback(DragDropEffects effects)
    {
        var args = new GiveFeedbackEventArgs(effects, useDefaultCursors: false)
        {
            RoutedEvent = DragDrop.PreviewGiveFeedbackEvent,
        };
        DragDrop.RaiseOn(dragSource, args);
        args.RoutedEvent = DragDrop.GiveFeedbackEvent;
        if (!args.Handled)
        {
            DragDrop.RaiseOn(dragSource, args);
        }

        if (!args.Handled)
        {
            args.UseDefaultCursors = true;
        }

        return args.UseDefaultCursors;
    }

    /// <summary>Applies the default answer: cancel on Escape or a second button, drop when no button is held, continue otherwise.</summary>
    /// <param name="e">The event data whose action is set.</param>
    private static void OnDefaultQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        var buttonsDown = 0;
        if ((e.KeyStates & DragDropKeyStates.LeftMouseButton) != 0)
        {
            buttonsDown++;
        }

        if ((e.KeyStates & DragDropKeyStates.MiddleMouseButton) != 0)
        {
            buttonsDown++;
        }

        if ((e.KeyStates & DragDropKeyStates.RightMouseButton) != 0)
        {
            buttonsDown++;
        }

        e.Action = DragAction.Continue;
        if (e.EscapePressed || buttonsDown >= CancelButtonCount)
        {
            e.Action = DragAction.Cancel;
        }
        else if (buttonsDown == 0)
        {
            e.Action = DragAction.Drop;
        }
    }
}
