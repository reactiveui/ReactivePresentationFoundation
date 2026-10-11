// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>The scroll commands a scroll viewer answers for the scroll bars of its template and for the elements in it.</content>
public partial class ScrollViewer
{
    /// <summary>Registers the class handlers of the scroll bar and component commands a scroll viewer answers.</summary>
    private static void InitializeCommands()
    {
        RoutedCommand[] commands =
        [
            ScrollBar.LineLeftCommand,
            ScrollBar.LineRightCommand,
            ScrollBar.PageLeftCommand,
            ScrollBar.PageRightCommand,
            ScrollBar.LineUpCommand,
            ScrollBar.LineDownCommand,
            ScrollBar.PageUpCommand,
            ScrollBar.PageDownCommand,
            ScrollBar.ScrollToLeftEndCommand,
            ScrollBar.ScrollToRightEndCommand,
            ScrollBar.ScrollToEndCommand,
            ScrollBar.ScrollToHomeCommand,
            ScrollBar.ScrollToTopCommand,
            ScrollBar.ScrollToBottomCommand,
            ScrollBar.ScrollToHorizontalOffsetCommand,
            ScrollBar.ScrollToVerticalOffsetCommand,
            ScrollBar.DeferScrollToHorizontalOffsetCommand,
            ScrollBar.DeferScrollToVerticalOffsetCommand,
            ComponentCommands.ScrollPageUp,
            ComponentCommands.ScrollPageDown,
        ];
        foreach (var command in commands)
        {
            CommandManager.RegisterClassCommandBinding(typeof(ScrollViewer), new(command, OnScrollCommand, OnQueryScrollCommand));
        }
    }

    /// <summary>Runs a scroll command on a scroll viewer.</summary>
    /// <param name="target">The scroll viewer.</param>
    /// <param name="args">The event data.</param>
    private static void OnScrollCommand(object target, ExecutedRoutedEventArgs args)
    {
        var scrollViewer = (ScrollViewer)target;
        var command = args.Command;
        if (!TryRunOffsetCommand(scrollViewer, command, args.Parameter) && !TryRunLineOrPageCommand(scrollViewer, command))
        {
            TryRunEdgeCommand(scrollViewer, command);
        }

        // A scroll command during the inertia of a pan completes the manipulation.
        scrollViewer._completeScrollManipulation = true;
    }

    /// <summary>
    /// Lets every scroll command run, except the component page commands when the templated parent handles scrolling itself, and the
    /// deferred scroll commands while deferred scrolling is off.
    /// </summary>
    /// <param name="target">The scroll viewer.</param>
    /// <param name="args">The event data.</param>
    private static void OnQueryScrollCommand(object target, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = true;
        var scrollViewer = target as ScrollViewer;
        if (args.Command == ComponentCommands.ScrollPageUp || args.Command == ComponentCommands.ScrollPageDown)
        {
            if (scrollViewer?.TemplatedParent is Control { HandlesScrolling: true })
            {
                args.CanExecute = false;
                args.ContinueRouting = true;
                args.Handled = true;
            }

            return;
        }

        if ((args.Command != ScrollBar.DeferScrollToHorizontalOffsetCommand && args.Command != ScrollBar.DeferScrollToVerticalOffsetCommand) ||
            scrollViewer is not { IsDeferredScrollingEnabled: false })
        {
            return;
        }

        args.CanExecute = false;
        args.Handled = true;
    }

    /// <summary>Runs a command that scrolls to the offset in its parameter, when the parameter is a number.</summary>
    /// <param name="scrollViewer">The scroll viewer.</param>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The parameter.</param>
    /// <returns>Whether the command is an offset command.</returns>
    private static bool TryRunOffsetCommand(ScrollViewer scrollViewer, ICommand command, object? parameter)
    {
        Action<ScrollViewer, double>? scroll = command switch
        {
            _ when command == ScrollBar.DeferScrollToHorizontalOffsetCommand => static (viewer, offset) => viewer.DeferScrollToHorizontalOffset(offset),
            _ when command == ScrollBar.DeferScrollToVerticalOffsetCommand => static (viewer, offset) => viewer.DeferScrollToVerticalOffset(offset),
            _ when command == ScrollBar.ScrollToHorizontalOffsetCommand => static (viewer, offset) => viewer.ScrollToHorizontalOffset(offset),
            _ when command == ScrollBar.ScrollToVerticalOffsetCommand => static (viewer, offset) => viewer.ScrollToVerticalOffset(offset),
            _ => null,
        };
        if (scroll is null)
        {
            return false;
        }

        if (parameter is double offset)
        {
            scroll(scrollViewer, offset);
        }

        return true;
    }

    /// <summary>Runs a line or page command.</summary>
    /// <param name="scrollViewer">The scroll viewer.</param>
    /// <param name="command">The command.</param>
    /// <returns>Whether the command is a line or page command.</returns>
    private static bool TryRunLineOrPageCommand(ScrollViewer scrollViewer, ICommand command)
    {
        Action? scroll = command switch
        {
            _ when command == ScrollBar.LineLeftCommand => scrollViewer.LineLeft,
            _ when command == ScrollBar.LineRightCommand => scrollViewer.LineRight,
            _ when command == ScrollBar.PageLeftCommand => scrollViewer.PageLeft,
            _ when command == ScrollBar.PageRightCommand => scrollViewer.PageRight,
            _ when command == ScrollBar.LineUpCommand => scrollViewer.LineUp,
            _ when command == ScrollBar.LineDownCommand => scrollViewer.LineDown,
            _ when command == ScrollBar.PageUpCommand || command == ComponentCommands.ScrollPageUp => scrollViewer.PageUp,
            _ when command == ScrollBar.PageDownCommand || command == ComponentCommands.ScrollPageDown => scrollViewer.PageDown,
            _ => null,
        };
        scroll?.Invoke();
        return scroll is not null;
    }

    /// <summary>Runs a command that scrolls to an edge of the content.</summary>
    /// <param name="scrollViewer">The scroll viewer.</param>
    /// <param name="command">The command.</param>
    private static void TryRunEdgeCommand(ScrollViewer scrollViewer, ICommand command)
    {
        Action? scroll = command switch
        {
            _ when command == ScrollBar.ScrollToEndCommand => scrollViewer.ScrollToEnd,
            _ when command == ScrollBar.ScrollToHomeCommand => scrollViewer.ScrollToHome,
            _ when command == ScrollBar.ScrollToLeftEndCommand => scrollViewer.ScrollToLeftEnd,
            _ when command == ScrollBar.ScrollToRightEndCommand => scrollViewer.ScrollToRightEnd,
            _ when command == ScrollBar.ScrollToTopCommand => scrollViewer.ScrollToTop,
            _ when command == ScrollBar.ScrollToBottomCommand => scrollViewer.ScrollToBottom,
            _ => null,
        };
        scroll?.Invoke();
    }
}
